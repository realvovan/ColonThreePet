using ColonThreePet.Core.Events;
using ColonThreePet.Core.Interfaces;
using ColonThreePet.Core.RunServiceUtils;
using ColonThreePet.Logging;
using System.Diagnostics;
using System.Windows.Media;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Service responsible for runtime activies
/// </summary>
public sealed class RunService : ServiceInstance {
	public const double PHYSICS_STEP = 1d / 60d;

	// event fields
	private readonly SafeEvent heartbeat = new();
	private readonly SafeEvent<double> render = new();
	//

	private double simTime;
	private TimeSpan lastRenderTime;
	private CancellationTokenSource? physicsCts;
	internal readonly RenderThreadContext renderThreadContext = new();
	private readonly MainThreadContext mainThreadContext = new();
	private readonly Stopwatch sw = Stopwatch.StartNew();

	public double FrameAlpha;

	/// <summary>
	/// Fires after every physics simulation step
	/// </summary>
	public ISafeEvent<Action> Heartbeat => this.heartbeat;
	/// <summary>
	/// Fires just before objects are rendered. Note: connected callbacks execute on the rendering thread.
	/// </summary>
	public ISafeEvent<Action<double>> Render => this.render;

	/// <inheritdoc cref="RunServiceUtils.RenderThreadContext"/>
	public IThreadContext RenderThreadContext => this.renderThreadContext;
	/// <inheritdoc cref="RunServiceUtils.MainThreadContext"/>
	public IThreadContext MainThreadContext => this.mainThreadContext;

	/// <summary>Gets information about pending jobs in the main and render thread contexts.</summary>
	public PendingJobsInfo PendingJobs => new PendingJobsInfo {
		PendingDeferQueueMainJobs = this.mainThreadContext.jobCounts.deferCount,
		PendingInvokationQueueMainJobs = this.mainThreadContext.jobCounts.invokationQueueCount,
		PendingDeferQueueRenderJobs = this.renderThreadContext.jobCount
	};

	public double SimulationTime => this.simTime;

	internal void deferToRender(object owner, string key, Action<RenderThreadContext> action) {
		this.renderThreadContext.Defer(owner, key, () => action(this.renderThreadContext));
	}

	internal void invokeOnRender(Action<RenderThreadContext> action) {
		this.renderThreadContext.Invoke(() => action(this.renderThreadContext));
	}

	internal void start() {
		if (this.physicsCts is not null) {
			Logger.Warning("RunService.start() failed because the service is already started.");
			return;
		}
		this.renderThreadContext.Invoke(() => CompositionTarget.Rendering += onRender);

		this.physicsCts = new CancellationTokenSource();
		this.runPhysics(this.physicsCts.Token);
	}
	internal void stop() {
		if (this.physicsCts is null) {
			Logger.Warning("RunService.stop() failed because the service is already stopped.");
			return;
		}

		void safeInvoke(Action action) {
			if (
				this.renderThreadContext.Application.Dispatcher.HasShutdownStarted
				|| this.renderThreadContext.Application.Dispatcher.HasShutdownFinished
			) return;

			// added a try/catch because sometimes it throws, even though i check if the dispatcher is available.
			try {
				this.renderThreadContext.Application.Dispatcher.Invoke(action);
			} catch (TaskCanceledException e) {
				Logger.Info("Encountered an exception while stopping RunService. "
					+ "Some work may on the rendering thread may have been dropped. Exception:\n"
					+ e.ToString()
				);
			}
		}

		safeInvoke(() => CompositionTarget.Rendering -= onRender);

		this.physicsCts!.Cancel();
		this.physicsCts.Dispose();
		this.physicsCts = null;

		safeInvoke(this.renderThreadContext.Application.Shutdown);
		this.renderThreadContext.Join();

		this.heartbeat.UnsubscribeAll();
		this.render.UnsubscribeAll();
	}

	private void onRender(object? sender, EventArgs args) {
		var e = (RenderingEventArgs)args;

		// skips duplicate events
		//if (e.RenderingTime == lastRenderTime) return;
		// test if this makes a difference and then decide whether to keep this in the code

		this.FrameAlpha = System.Math.Clamp(
			(this.sw.Elapsed.TotalSeconds - Volatile.Read(ref this.simTime)) / PHYSICS_STEP,
			0d, 1d
		);

		double dt = (e.RenderingTime - lastRenderTime).TotalSeconds;
		lastRenderTime = e.RenderingTime;

		this.render.Invoke(dt);

		this.renderThreadContext.FlushRenderActionsQueue();
	}

	private void runPhysics(CancellationToken ct) {
		using var timer = new HighResTimer();
		double last = this.sw.Elapsed.TotalSeconds;;
		double accumulator = 0d;

		double loop() {
			this.mainThreadContext.FlushRenderActionsQueue();
			this.mainThreadContext.ProcessInvokationQueue();

			double now = this.sw.Elapsed.TotalSeconds;
			accumulator += System.Math.Min(now - last, 0.25);
			last = now;

			while (accumulator >= PHYSICS_STEP) {
				this.heartbeat.Invoke();
				accumulator -= PHYSICS_STEP;
			}

			Volatile.Write(ref this.simTime, now - accumulator);

			return PHYSICS_STEP - accumulator;
		}

		if (timer.IsAvailable) {
			while (!ct.IsCancellationRequested) {
				double waitingTime = loop();
				timer.Wait(waitingTime);
			}
		} else {
			Logger.Warning("Could not create a High resolution timer. Falling back to Thread.Sleep");
			while (!ct.IsCancellationRequested) {
				double waitingTime = loop();
				if (waitingTime != -1d) Thread.Sleep((int)(waitingTime * 1000));
			}
		}
	}
}