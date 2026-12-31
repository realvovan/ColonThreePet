using ColonThreePet.Core.Interfaces;
using ColonThreePet.Logging;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media.Animation;

namespace ColonThreePet.Core.RunServiceUtils;

/// <summary>
/// Represents the <see cref="Thread"/> that the UI is running and is being rendered on.
/// Any actions made to the UI must be invoked on this thread.
/// </summary>
sealed class RenderThreadContext : IThreadContext {
	private Thread staThread;

	// All the fields are owned by the STA thread

	private Application application = null!;
	private MainScene scene = null!;
	private ConcurrentDictionary<(object, string), Action> onRenderActionsQueue = null!;

	public Application Application => this.application;

	public MainScene Scene => this.scene;

	/// <summary>
	/// Gets the pending job count in the defer list. This exists for debugging purposes.
	/// </summary>
	internal int jobCount => this.onRenderActionsQueue?.Count ?? 0;

	public void Defer(object owner, string key, Action action) {
		this.onRenderActionsQueue[(owner, key)] = action;
	}

	public void Defer(string key, Action action) {
		this.onRenderActionsQueue[(this, key)] = action;
	}

	public void Invoke(
		Action action,
		[CallerFilePath] string? callerFilePath = null,
		[CallerLineNumber] int callerLineNumber = -1
	) {
		Logger.Info(
			$"[{Path.GetFileName(callerFilePath)}:{callerLineNumber}] is invoking action on render thread. Note this blocks the calling thread until render thread responds."
		);
		this.application.Dispatcher.Invoke(action);
	}

	public T Invoke<T>(
		Func<T> action,
		[CallerFilePath] string? callerFilePath = null,
		[CallerLineNumber] int callerLineNumber = -1
	) {
		Logger.Info(
			$"[{Path.GetFileName(callerFilePath)}:{callerLineNumber}] is invoking func on render thread. Note this blocks the calling thread until render thread responds."
		);
		return this.application.Dispatcher.Invoke(action);
	}

	public void InvokeAsync(Action action) {
		this.application.Dispatcher.InvokeAsync(() => {
			try {
				action();
			} catch (Exception e) {
				Logger.Error(e);
			}
		});
	}

	public Task<T> InvokeAsync<T>(Func<T> action) {
		return this.application.Dispatcher.InvokeAsync(() => {
			try {
				return action();
			} catch (Exception e) {
				Logger.Error(e);
				return default!;
			}
		}).Task;
	}

	/// <inheritdoc cref="Thread.Join"/>
	public void Join() {
		this.staThread.Join();
	}

	/// <summary>
	/// Invokes all the <see cref="Action"/>s inside the defer queue made by any of the <c>Defer()</c> methods and clears the queue
	/// </summary>
	public void FlushRenderActionsQueue() {
		foreach (var i in this.onRenderActionsQueue) {
			i.Value.Invoke();
		}
		this.onRenderActionsQueue.Clear();
	}

	public RenderThreadContext() {
		this.staThread = new Thread(() => {
			this.onRenderActionsQueue = new();
			this.scene = new MainScene();
			this.application = new Application();

			int refreshRate = DisplayInfo.PrimaryRefreshRate;
			Logger.Info($"Detected primary display refresh rate: {refreshRate}Hz");
			Timeline.DesiredFrameRateProperty.OverrideMetadata(
				typeof(Timeline),
				new FrameworkPropertyMetadata { DefaultValue = refreshRate }
			);
			var anim = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1)) {
				AutoReverse = true,
				RepeatBehavior = RepeatBehavior.Forever
			};
			anim.SetValue(Timeline.DesiredFrameRateProperty, refreshRate);
			this.scene.ThingThatKeepsTheFrameratesUpTypeShi.BeginAnimation(UIElement.OpacityProperty, anim);

			this.application.Run();
		});
		this.staThread.SetApartmentState(ApartmentState.STA);
		this.staThread.Start();
		while (
			this.application is null
			|| this.scene is null
			|| this.onRenderActionsQueue is null
		) {
			Thread.Sleep(25);
		}
	}
}
