using ColonThreePet.Logging;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Service responsible for audio playback. Also can act as a container for <see cref="Sound"/> objects.
/// </summary>
public sealed class SoundService : ServiceInstance {
	/// <summary>
	/// One loaded sound file, exposed to the mixer as a sample provider in the mixer's format.
	/// Reads happen on the audio thread, everything else on the owner thread; a lock protects the decoder.
	/// </summary>
	public sealed class SoundTrack : ISampleProvider, IDisposable {
		private readonly Lock gate = new();

		private readonly AudioFileReader reader;
		private readonly WaveFormat mixerFormat;
		private ISampleProvider chain;
		private int session;
		private volatile bool disposed;

		public event Action<SoundTrack>? Finished;

		public SoundTrack(string path, WaveFormat mixerFormat) {
			this.mixerFormat = mixerFormat;
			this.reader = new AudioFileReader(path);
			try {
				this.chain = this.BuildChain();
				this.Duration = this.reader.TotalTime;
			} catch {
				this.reader.Dispose();
				throw;
			}
		}

		public WaveFormat WaveFormat => this.mixerFormat;
		public TimeSpan Duration { get; }
		public bool IsDisposed => this.disposed;

		/// <summary>Incremented on every play/pause/stop/complete; used to discard stale "ended" notifications.</summary>
		public int Session => Volatile.Read(ref this.session);
		public int NextSession() => Interlocked.Increment(ref this.session);

		public float Volume {
			get => this.reader.Volume;
			set => this.reader.Volume = System.Math.Clamp(value, 0f, 1f);
		}

		public TimeSpan Position {
			get { lock (this.gate) return this.reader.CurrentTime; }
			set {
				lock (this.gate) {
					if (this.disposed) return;

					// Seek on a whole-frame boundary so channels never get out of phase.
					long frame = (long)(value.TotalSeconds * this.reader.WaveFormat.SampleRate);
					long bytes = frame * this.reader.WaveFormat.BlockAlign;
					this.reader.Position = System.Math.Clamp(bytes, 0, this.reader.Length);

					// Resampler keeps internal buffered audio; rebuild it so no stale samples play after a seek.
					this.chain = this.BuildChain();
				}
			}
		}

		public int Read(Span<float> buffer) {
			lock (this.gate) {
				if (this.disposed) return 0;

				int total = 0;
				while (total < buffer.Length) {
					int n = this.chain.Read(buffer.Slice(total));
					if (n <= 0) break;
					total += n;
				}
				return total; // < buffer.Length tells the mixer we're finished
			}
		}

		/// <summary>Called on the owner thread when playback reached the end: rewinds and notifies.</summary>
		public void Complete() {
			this.NextSession();
			this.Position = TimeSpan.Zero;
			this.Finished?.Invoke(this);
		}

		public void Dispose() {
			lock (this.gate) {
				if (this.disposed) return;
				this.disposed = true;
				this.Finished = null;
				this.reader.Dispose();
			}
		}

		private ISampleProvider BuildChain() {
			ISampleProvider src = this.reader; // AudioFileReader already outputs 32-bit float and applies Volume

			int channels = src.WaveFormat.Channels;
			if (channels == 1) {
				src = new MonoToStereoSampleProvider(src);
			} else if (channels > 2) {
				// Keep the first two channels.
				var mux = new MultiplexingSampleProvider(new[] { src }, 2);
				mux.ConnectInputToOutput(0, 0);
				mux.ConnectInputToOutput(1, 1);
				src = mux;
			}

			if (src.WaveFormat.SampleRate != this.mixerFormat.SampleRate)
				src = new WdlResamplingSampleProvider(src, this.mixerFormat.SampleRate);

			return src;
		}
	}

	private const int SAMPLE_RATE = 44100;
	private const int CHANNELS = 2;

	// Everything is converted to this format so keep it static.
	private static readonly WaveFormat mixerFormat = WaveFormat.CreateIeeeFloatWaveFormat(SAMPLE_RATE, CHANNELS);

	private readonly SynchronizationContext context;
	private readonly MixingSampleProvider mixer;
	private WaveOut? output;

	public SoundService(SynchronizationContext? ownerContext = null) {
		this.context = ownerContext
			?? SynchronizationContext.Current
			?? throw new InvalidOperationException(
			"SoundService needs the owner thread's SynchronizationContext to report playback completion.");

		// ReadFully keeps the device fed with silence so inputs can be added at any time.
		this.mixer = new MixingSampleProvider(mixerFormat) {
			ReadFully = true
		};
	}

	internal void start() {
		if (this.output is not null) {
			Logger.Warning("SoundService.start() failed because the service is already started.");
			return;
		}

		this.output = new WaveOut {
			NumberOfBuffers = 3
		};
		this.output.Init(this.mixer);
		this.output.Play();

		this.mixer.MixerInputEnded += onMixerInputEnded;
	}

	internal void stop() {
		if (this.output is null) {
			Logger.Warning("SoundService.stop() failed because the service is already stopped.");
			return;
		}

		this.output.Dispose();
		this.output = null;

		this.mixer.MixerInputEnded -= onMixerInputEnded;
		this.mixer.RemoveAllMixerInputs();
	}

	/// <summary>Creates and returns a <see cref="SoundTrack"/> object from a file at a specifed path.</summary>
	public SoundTrack Load(string path) {
		return new SoundTrack(path, mixerFormat);
	}

	/// <summary>Plays the provided <see cref="SoundTrack"/></summary>
	public void Play(SoundTrack track) {
		track.NextSession(); // invalidates any stale "ended" notification
		this.mixer.AddMixerInput(track);
	}

	/// <summary>
	/// Halts the playback and keeps <see cref="SoundTrack.Position"/> of the provided <paramref name="track"/>.
	/// </summary>
	public void Pause(SoundTrack track) {
		track.NextSession();
		this.mixer.RemoveMixerInput(track);
	}

	/// <summary>
	/// Halts the playback and resets <see cref="SoundTrack.Position"/> to 0 of the provided <paramref name="track"/>.
	/// </summary>
	public void Stop(SoundTrack track) {
		this.Pause(track);
		track.Position = TimeSpan.Zero;
	}

	/// <summary>
	/// Pauses the provided <paramref name="track"/> and disposes of it.
	/// </summary>
	public void Release(SoundTrack track) {
		this.Pause(track);
		track.Dispose();
	}

	// Raised on the audio thread when a track returned less data than requested (= reached its end).
	private void onMixerInputEnded(object? sender, SampleProviderEventArgs e) {
		if (e.SampleProvider is not SoundTrack track)
			return;

		int session = track.Session;
		this.context.Post(_ => {
			// Ignore if the track was paused/stopped/restarted/disposed since the end was detected.
			if (!track.IsDisposed && track.Session == session)
				track.Complete();
		}, null);
	}
}
