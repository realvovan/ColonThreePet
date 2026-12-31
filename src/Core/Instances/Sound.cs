using ColonThreePet.Core.Events;
using ColonThreePet.Logging;
using NAudio.MediaFoundation;
using System.IO;

namespace ColonThreePet.Core.Instances;

/// <summary>An object that emits sound.</summary>
public sealed class Sound : Instance {
	private enum State { Stopped, Playing, Paused }

	private SoundService.SoundTrack? track;
	private string? path;
	private float volume = 0.5f;
	private State state = State.Stopped;

	public event EventHandler? Played;
	public event EventHandler? Paused;
	public event EventHandler<SoundStoppedEventArgs>? Stopped;

	/// <summary>Determines the volume of the sound. The value is clamped between 0 and 1.</summary>
	public float Volume {
		get => this.volume;
		set {
			verifyThread();
			if (this.volume == value) return;
			
			this.volume = System.Math.Clamp(value, 0f, 1f);
			
			if (this.track is not null) this.track.Volume = volume;

			this.notifyPropertyChange();
		}
	}

	/// <summary>Total length of the loaded sound, or TimeSpan.Zero if no Path is set.</summary>
	public TimeSpan SoundDuration => this.track?.Duration ?? TimeSpan.Zero;

	/// <summary>Current playback position, or TimeSpan.Zero if no Path is set.</summary>
	public TimeSpan Position {
		get => this.track?.Position ?? TimeSpan.Zero;
		set {
			verifyThread();
			if (this.track is null || this.Position == value) return;

			if (value < TimeSpan.Zero) value = TimeSpan.Zero;
			else if (value > this.track.Duration) value = this.track.Duration;

			this.track.Position = value;

			this.notifyPropertyChange();
		}
	}

	/// <summary>Determines whether the sound is currently playing</summary>
	public bool IsPlaying => this.state == State.Playing;

	/// <summary>
	/// Path of the audio file. Changing it stops playback (raising Stopped with reason Stopped if the
	/// sound was playing/paused) and resets <see cref="Position"/> to 0. Throws if the file could not be opened.
	/// </summary>
	public string? Path {
		get => this.path;
		set {
			verifyThread();
			if (string.Equals(this.path, value, StringComparison.Ordinal)) return;
			
			SoundService.SoundTrack? newTrack = null;
			try {
				newTrack = string.IsNullOrEmpty(value) ? null : Engine.GetService<SoundService>().Load(value);
			} catch (MediaFoundationException e) {
				newTrack = null;

				uint code = (uint)e.ErrorCode;
				if (code == 0xC00D36C4) {
					Logger.Error($"Couldn't open audio at path {value}. Invalid file format. Internal exception:", e);
				} else if (code == 0x80070002) {
					Logger.Error($"Couldn't open audio at path {value}. File does not exist.");
				} else {
					Logger.Error($"Couldn't open audio at path {value}. Unknown error. Internal exception:", e);
				}

			} catch (IOException e) when (e is FileNotFoundException or DirectoryNotFoundException) {
				Logger.Error($"Couldn't open audio at path {value}. File or directory does not exist.");
			} catch (Exception e) {
				Logger.Error($"Couldn't open audio at path {value}. Unknown error. Internal exception:", e);
			}

			this.Stop();
			this.releaseTrack();

			this.path = newTrack is null ? null : value;
			this.track = newTrack;
			if (newTrack is not null) {
				newTrack.Volume = this.volume;
				newTrack.Finished += onTrackFinished;
			}

			this.notifyPropertyChange();
		}
	}

	/// <summary>Plays from the current <see cref="Position"/>. Does nothing if already playing.</summary>
	public void Play() {
		verifyThread();
		if (!this.IsDescendantOf(Engine.Workspace) && !this.IsDescendantOf(Engine.GetService<SoundService>())) {
			Logger.Warning("Sounds can only play when they are descendants of the Workspace or SoundService");
			return;
		}

		if (this.track is null) {
			Logger.Warning("Cannot play a Sound without a Path");
			return;
		}

		if (this.state == State.Playing) return;

		this.state = State.Playing;
		Engine.GetService<SoundService>().Play(this.track);
		this.Played?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Halts playback and keeps <see cref="Position"/>. Does nothing unless playing.</summary>
	public void Pause() {
		verifyThread();
		if (this.state != State.Playing) return;

		this.state = State.Paused;
		Engine.GetService<SoundService>().Pause(this.track!);
		this.Paused?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>Halts playback and resets <see cref="Position"/> to 0. Does nothing if already stopped.</summary>
	public void Stop() {
		verifyThread();
		if (this.state == State.Stopped) return;

		this.state = State.Stopped;
		Engine.GetService<SoundService>().Stop(this.track!);
		Stopped?.Invoke(this, new SoundStoppedEventArgs(SoundStopReason.Stopped));
	}

	// Called by the service on the owner thread when the sound played to its end.
	// The track has already reset its own Position to 0.
	private void onTrackFinished(SoundService.SoundTrack track) {
		if (this.IsDestroyed() || track != this.track || this.state != State.Playing) return;

		this.state = State.Stopped;
		Stopped?.Invoke(this, new SoundStoppedEventArgs(SoundStopReason.Finished));
	}

	/// <summary>Disposes of the associated <see cref="SoundService.SoundTrack"/> object.</summary>
	private void releaseTrack() {
		if (this.track is null) return;
		this.track.Finished -= onTrackFinished;
		Engine.GetService<SoundService>().Release(this.track);
		this.track = null;
	}

	public override void Destroy() {
		base.Destroy();

		this.state = State.Stopped;
		this.releaseTrack();

		this.Played  = null;
		this.Paused  = null;
		this.Stopped = null;
	}

	public Sound() {
		this.AncestryChanged += (_, args) => {
			if (
				args.Child == this
				&& this.state == State.Playing
				&& !this.IsDescendantOf(Engine.Workspace)
				&& !this.IsDescendantOf(Engine.GetService<SoundService>())
			) {
				this.Stop();
			}
		};
	}
}