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

	public Vector2d ScreenSize {
		get => this.screenSize;
		set => this.setPropertyAndNotify(ref this.screenSize, value);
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

	public void AddDrawable(UIElement drawable) {
		RunService.deferToRender(drawable, "DrawableAction", rtc => {
			if (rtc.Scene.MainCanvas.Children.Contains(drawable)) return;
			rtc.Scene.MainCanvas.Children.Add(drawable);
		});
	}

	public void RemoveDrawable(UIElement drawable) {
		RunService.deferToRender(drawable, "DrawableAction", rtc => {
			rtc.Scene.MainCanvas.Children.Remove(drawable);
		});
	}

	private void onDescendantsChanged(object? sender, DescendantChangedArgs args) {
		if (args.Descendant is PhysicsComponent pc) {
			if (args.TypeOfChange == DescendantChangedArgs.ChangeType.Added) {
				this.physicsComponentsIndex.Add(pc);
			} else {
				this.physicsComponentsIndex.Remove(pc);
			}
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
			void onLoaded(object sender, EventArgs args) {
				Point p = rtc.Scene.PointToScreen(new Point(
					SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height
				));
				this.RunService.MainThreadContext.Defer(this, nameof(ScreenSize), () => {
					this.ScreenSize = new Vector2d(p.X, p.Y);
					Logger.Debug("Screen size loaded");
				});
				rtc.Scene.Loaded -= onLoaded;
			}
			rtc.Scene.Loaded += onLoaded;
		});
	}
}
