using ColonThreePet.Core.Events;
using ColonThreePet.Logging;
using System.Windows;
using System.Windows.Controls;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Holds all the objects that are meant to be rendered onto the screen.
/// Objects not descending from it will not be rendered or physically interect with the scene.
/// </summary>
public sealed class Workspace : ServiceInstance {
	// property fields
	private double gravity = 720d, airDrag = 0.15d, bounceThreshold = 5d;
	//

	private bool isStarted = false;
	private readonly List<PhysicsComponent> physicsComponentsIndex = new();
	private readonly RunService RunService;

	/// <inheritdoc cref="Application.Exit"/>
	public event Action? WindowClose;

	/// <summary>
	/// Determines the acceleration due to gravity applied to <see cref="PhysicsComponent"/>
	/// with the <see cref="PhysicsComponent.IsAffectedByGravity"/> property set to <c>true</c>
	/// </summary>
	public double Gravity {
		get => this.gravity;
		set => this.setPropertyAndNotify(ref this.gravity, value);
	}

	/// <summary>Determines by how much velocity of <see cref="PhysicsComponent"/> decays.</summary>
	public double AirDrag {
		get => this.airDrag;
		set => this.setPropertyAndNotify(ref this.airDrag, value);
	}

	/// <summary>Impact speeds below this never bounce./// </summary>
	public double BounceThreshold {
		get => this.bounceThreshold;
		set => this.setPropertyAndNotify(ref this.bounceThreshold, value);
	}

	// technically isnt safe since you can cast it to a list
	// but i dont want to reallocate it on every read
	/// <summary>A list of all <see cref="PhysicsComponent"/> instances present in the world</summary>
	internal IReadOnlyList<PhysicsComponent> PhysicsComponentsIndex => this.physicsComponentsIndex;

	internal void start(bool disableWpf) {
		if (this.isStarted) {
			Logger.Warning("Workspace.start() failed because the service is already started.");
			return;
		}
		this.isStarted = true;
		Engine.GetService<RunService>().Heartbeat.Subscribe(dt => PhysicsComponent.stepWorld(dt));

		if (!disableWpf) {
			RunService.invokeOnRender(rtc => rtc.Scene.Show());
		}
	}

	internal void stop() {
		this.WindowClose = null;
	}

	private void onDescendantsChanged(object? sender, DescendantChangedArgs args) {
		if (args.Descendant is RenderComponent renderable) {
			if (args.TypeOfChange == DescendantChangedArgs.ChangeType.Added) {
				renderable.PropertyChanged += this.onRenderablePropertyChanged;
				if (renderable.IsActive) RunService.deferToRender(
					renderable,
					nameof(renderable.IsActive),
					rtc => this.safeAddDrawable(rtc.Scene.MainCanvas.Children, renderable.GetDrawable())
				);
			} else {
				renderable.PropertyChanged -= this.onRenderablePropertyChanged;
				RunService.deferToRender(renderable, nameof(renderable.IsActive), rtc => rtc.Scene.MainCanvas.Children.Remove(renderable.GetDrawable()));
			}
		} else if (args.Descendant is PhysicsComponent pc) {
			if (args.TypeOfChange == DescendantChangedArgs.ChangeType.Added) {
				this.physicsComponentsIndex.Add(pc);
			} else {
				this.physicsComponentsIndex.Remove(pc);
			}
		}
	}

	private void safeAddDrawable(UIElementCollection uis, UIElement drawable) {
		if (uis.Contains(drawable)) return;
		uis.Add(drawable);
	}

	private void onRenderablePropertyChanged(object? sender, PropertyChangedEventArgs args) {
		if (args.PropertyName != "IsActive") return;
		var renderable = (RenderComponent)sender!;
		if (renderable.IsActive) {
			RunService.deferToRender(renderable, args.PropertyName, rtc => this.safeAddDrawable(rtc.Scene.MainCanvas.Children, renderable.GetDrawable()));
		} else {
			RunService.deferToRender(renderable, args.PropertyName, rtc => rtc.Scene.MainCanvas.Children.Remove(renderable.GetDrawable()));
		}
	}

	internal Workspace() : base() {
		this.RunService = Engine.GetService<RunService>();
		this.DescendantsChanged += onDescendantsChanged;
		// must be subscribed from the render thread since it owns the scene
		this.RunService.invokeOnRender(rtc => {
			rtc.Scene.Closed += (sender, args) => {
				// fire the event on the main thread
				this.RunService.MainThreadContext.InvokeAsync(() => {
					this.WindowClose?.Invoke();
				});
			};
		});
	}
}
