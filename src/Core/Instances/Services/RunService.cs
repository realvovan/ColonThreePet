using ColonThreePet.Core.Events;
using ColonThreePet.Core.RunServiceUtils;
using System.Diagnostics;
using System.Windows.Media;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Service responsible for runtime activies
/// </summary>
public sealed class RunService : ServiceInstance {
	private TimeSpan lastRenderTime;
	private Thread? physicsThread;
	private CancellationTokenSource? physicsCts;

	/// <summary>
	/// Fires after every physics simulation step
	/// </summary>
	public SafeEvent<double> Heartbeat { get; } = new();
	/// <summary>
	/// Fires just before objects are rendered
	/// </summary>
	public SafeEvent<double> Render { get; } = new();

	internal void start() {
		if (this.physicsThread is not null) return;
		CompositionTarget.Rendering += onRender;

		this.physicsCts = new CancellationTokenSource();
		this.physicsThread = new Thread(() => this.runPhysics(this.physicsCts.Token)) {
			Name = "Physics",
			IsBackground = true,
			Priority = ThreadPriority.AboveNormal
		};
		this.physicsThread.Start();
	}
	internal void stop() {
		if (this.physicsThread is null) return;
		CompositionTarget.Rendering -= onRender;

		this.physicsCts!.Cancel();
		this.physicsThread.Join();
		this.physicsCts.Dispose();
		this.physicsThread = null;
		this.physicsCts = null;

		this.Heartbeat.UnsubscribeAll();
		this.Render.UnsubscribeAll();
	}

	private void onRender(object? sender, EventArgs args) {
		var e = (RenderingEventArgs)args;

		// skips duplicate events
		//if (e.RenderingTime == lastRenderTime) return;
		// test if this makes a difference and then decide whether to keep this in the code

		double dt = (e.RenderingTime - lastRenderTime).TotalSeconds;
		lastRenderTime = e.RenderingTime;

		this.Render.Invoke(dt);
	}

	private void runPhysics(CancellationToken ct) {
		using var timer = new HighResTimer();
		var sw = Stopwatch.StartNew();
		double last = sw.Elapsed.TotalSeconds;;
		double accumulator = 0d;

		double loop() {
			const double STEP = 1d / 60d;
			double now = sw.Elapsed.TotalSeconds;
			accumulator += System.Math.Min(now - last, 0.25);
			last = now;

			while (accumulator >= STEP) {
				this.Heartbeat.Invoke(STEP);
				accumulator -= STEP;
			}
			
			return STEP - accumulator;
		}

		if (timer.IsAvailable) {
			while (!ct.IsCancellationRequested) {
				double waitingTime = loop();
				timer.Wait(waitingTime);
			}
		} else {
			Console.WriteLine("Could not create a High resolution timer. Falling back to Thread.Sleep");
			while (!ct.IsCancellationRequested) {
				double waitingTime = loop();
				if (waitingTime != -1d) Thread.Sleep((int)(waitingTime * 1000));
			}
		}
	}
}