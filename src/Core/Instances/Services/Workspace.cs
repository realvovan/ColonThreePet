using ColonThreePet.Core.Events;
using ColonThreePet.Core.Math;
using ColonThreePet.Logging;
using System.Windows;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Holds all the objects that are meant to be rendered onto the screen.
/// Objects not descending from it will not be rendered or physically interect with the scene.
/// </summary>
public sealed class Workspace : ServiceInstance {
	// property fields
	private double gravity = 720d, airDrag = 0.15d, bounceThreshold = 5d;
	private Vector2d screenSize;
	//

	private bool isStarted = false;
	private readonly List<PhysicsComponent> physicsComponentsIndex = new();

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

	public Vector2d ScreenSize {
		get => this.screenSize;
		private set => this.setPropertyAndNotify(ref this.screenSize, value);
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
		Engine.RunService.Heartbeat.Subscribe(() => PhysicsComponent.stepWorld());

		if (!disableWpf) {
			Engine.RunService.invokeOnRender(rtc => rtc.Scene.Show());
		}
	}

	internal void stop() {
		this.WindowClose = null;
	}

	public void AddUIElement(UIElement element) {
		Engine.RunService.deferToRender(element, "DrawableAction", rtc => {
			if (rtc.Scene.MainCanvas.Children.Contains(element)) return;
			rtc.Scene.MainCanvas.Children.Add(element);
		});
	}

	public void RemoveUIElement(UIElement element) {
		Engine.RunService.deferToRender(element, "DrawableAction", rtc => {
			rtc.Scene.MainCanvas.Children.Remove(element);
		});
	}

	internal void addRenderComponent(RenderComponent component) {
		var group = getNearestWorldGroupAncestor(component);
		if (group is not null) {
			group.AddUIElement(component.Drawable);
			return;
		}
		this.AddUIElement(component.Drawable);
	}

	internal void removeRenderComponent(RenderComponent component) {
		var group = getNearestWorldGroupAncestor(component);
		if (group is not null) {
			group.RemoveUIElement(component.Drawable);
			return;
		}
		this.RemoveUIElement(component.Drawable);
	}

	private void onDescendantsChanged(object? sender, DescendantChangedArgs args) {
		if (args.Descendant is PhysicsComponent pc) {
			if (args.TypeOfChange == DescendantChangedArgs.ChangeType.Added)
				this.physicsComponentsIndex.Add(pc);
			else
				this.physicsComponentsIndex.Remove(pc);
		} else if (args.Descendant is WorldGroup wg) {
			if (args.TypeOfChange == DescendantChangedArgs.ChangeType.Added)
				this.AddUIElement(wg.canvas);
			else
				this.RemoveUIElement(wg.canvas);
		}
	}

	internal Workspace() : base() {
		this.DescendantsChanged += onDescendantsChanged;
		// must be subscribed from the render thread since it owns the scene
		Engine.GetService<RunService>().invokeOnRender(rtc => {
			rtc.Scene.Closed += (sender, args) => {
				// fire the event on the main thread
				Engine.RunService.MainThreadContext.InvokeAsync(() => {
					this.WindowClose?.Invoke();
				});
			};
			void onLoaded(object sender, EventArgs args) {
				Point p = rtc.Scene.PointToScreen(new Point(
					SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height
				));
				Engine.RunService.MainThreadContext.Defer(this, nameof(ScreenSize), () => {
					this.ScreenSize = new Vector2d(p.X, p.Y);
					Logger.Debug($"Screen size loaded: {this.ScreenSize}");
				});
				rtc.Scene.Loaded -= onLoaded;
			}
			rtc.Scene.Loaded += onLoaded;
		});
	}

	private static WorldGroup? getNearestWorldGroupAncestor(Instance instance) {
		var parent = instance.Parent;
		while (parent is not null) {
			if (parent is WorldGroup) return (WorldGroup)parent;
			parent = parent.Parent;
		}
		return null;
	}
}
