using ColonThreePet.Core;
using ColonThreePet.Core.Events;
using ColonThreePet.Core.Instances;
using ColonThreePet.Core.Math;
using ColonThreePet.KittyPet.MathUtils;
using ColonThreePet.KittyPet.R;
using ColonThreePet.Logging;

namespace ColonThreePet.KittyPet.Kitty;

public class KittyInstance : WorldInstance {
	public const double THROWING_FORCE = 46d;

	private static readonly MouseService MouseService = Engine.GetService<MouseService>();

	private InlineStopwatch sw = InlineStopwatch.StartNew();
	private InlineStopwatch outOfMapSw = InlineStopwatch.StartNew();

	// property fields
	private KittyStates kittyState = KittyStates.FreeFall;
	
	// walking data
	private double nextWalkTime = KittyConfig.WALK_COOLDOWN.GetRandomInInterval();
	private double walkToPosX;
	private int walkDirection = 1;

	private bool isPressed = false;

	// children
	public PhysicsComponent PhysicsComponent { get; private set; }
	public MouseDetectorComponent MouseDetectorComponent { get; set; }
	public ImageRenderComponent ImageRenderComponent { get; private set; }

	public KittyStates KittyState {
		get => this.kittyState;
		set => this.setPropertyAndNotify(ref this.kittyState, value);
	}

	private void setUpEventListeners() {
		this.MouseDetectorComponent.MouseDown += (_, args) => {
			if (args.Button != MouseButtons.Left) return;
			onClicked(args);
		};

		this.PhysicsComponent.PropertyChanged += (_, args) => {
			if (
				this.kittyState == KittyStates.Walking
				|| args.PropertyName != nameof(Core.Instances.PhysicsComponent.StandingOn)
			) return;
			if (this.PhysicsComponent.StandingOn is not null) {
				this.KittyState = KittyStates.Grounded;
				this.resetWalkTime();
			} else {
				this.KittyState = this.isPressed ? KittyStates.MouseDragging : KittyStates.FreeFall;
			}
		};

		Engine.RunService.Heartbeat.Subscribe(onHeartbeat);
	}

	private void onClicked(MouseButtonPressEventArgs pressArgs) {
		if (this.isPressed) return;
		this.isPressed = true;
		this.PhysicsComponent.IsEnabled = false ;
		this.IsFlippedX = false;
		this.KittyState = KittyStates.MouseDragging;
		this.ImageRenderComponent.SetImage(ImageResources.CatIdle);

		double thisClickedAt = this.sw.ElapsedMilliseconds;
		Vector2d prevKittyPosition = pressArgs.Position;
		Vector2d offset = MouseService.GetMousePosition() - this.Position;
		IDisposable clickConnection = null!;

		IDisposable renderConnection = Engine.RunService.Render.Subscribe(dt => {
			this.ImageRenderComponent.RotateTransform.Angle = 10 * Math.Sin(this.sw.ElapsedMilliseconds * 0.004);
		});

		clickConnection = Engine.RunService.Heartbeat.Subscribe(() => {
			if (MouseService.MouseButtonStates.LeftButton == ButtonStates.Released) {
				// mouse was released
				clickConnection.Dispose();
				renderConnection.Dispose();
				Engine.RunService.RenderThreadContext.InvokeAsync(() => this.ImageRenderComponent.RotateTransform.Angle = 0);

				this.PhysicsComponent.IsEnabled = true;
				if (this.sw.ElapsedMilliseconds - thisClickedAt < 100d) {
					Logger.Debug("Mouse released too quickly - retaining original velocity");
					this.isPressed = false;
					return;
				}

				this.PhysicsComponent.Velocity = (MouseService.GetMousePosition() - prevKittyPosition) * THROWING_FORCE;
				this.isPressed = false;
				this.KittyState = KittyStates.FreeFall;
				return;
			}

			Vector2d mousePos = MouseService.GetMousePosition();
			Vector2d offsetted = mousePos - offset;
			Vector2d size = this.Size;
			Vector2d screenSize = Engine.Workspace.ScreenSize;

			prevKittyPosition = mousePos;
			this.Position = this.Position.Lerp(new Vector2d(
				Math.Clamp(offsetted.X, 0d, screenSize.X - size.X),
				Math.Clamp(offsetted.Y, 0d, screenSize.Y - size.Y)
			), 0.25d);
		});
	}

	public override void Destroy() {
		base.Destroy();

		this.PhysicsComponent = null!;
		this.ImageRenderComponent = null!;
		this.ImageRenderComponent = null!;
	}

	private void onHeartbeat() {
		if (this.sw.ElapsedSeconds > this.nextWalkTime && this.kittyState == KittyStates.Grounded) {
			this.selectRandomWalkPos();
		}

		if (this.kittyState == KittyStates.Walking) {
			this.stepToRandomPos();
		}

		// idk test if this is actually necessary, like whats the change he falls off the map lol
		if (this.outOfMapSw.ElapsedMilliseconds > 10000) {
			this.outOfMapSw.Reset();
			double y = this.Position.Y;
			if (y < 0 || y > Engine.Workspace.ScreenSize.Y) {
				this.Position = new Vector2d(20, KittyConfig.SPAWN_POSITION_Y.GetRandomInInterval());
				this.PhysicsComponent.Velocity = new Vector2d(KittyConfig.SPAWN_VELOCITY_X.GetRandomInInterval(), -KittyConfig.SPAWN_VELOCITY_Y.GetRandomInInterval());
			}
		}
	}

	private void stepToRandomPos() {
		this.PhysicsComponent.Velocity = new Vector2d(KittyConfig.WALK_SPEED * this.walkDirection, 0d);
		if (Math.Abs(this.walkToPosX - this.Position.X) < 1d) {
			this.IsFlippedX = false;
			this.PhysicsComponent.Velocity = Vector2d.Zero;
			this.ImageRenderComponent.SetImage(ImageResources.CatIdle);
			this.KittyState = KittyStates.Grounded;
			this.resetWalkTime();
		}
	}

	private void selectRandomWalkPos() {
		this.KittyState = KittyStates.Walking;
		this.ImageRenderComponent.SetImage(ImageResources.CatSnail);
		this.walkToPosX = Rng.NextDouble(0, Engine.Workspace.ScreenSize.X - this.Size.X);
		// -1 if it's walking to the left
		//  1 if walking to the right
		//  0 if already there
		this.walkDirection = Math.Sign(this.walkToPosX - this.Position.X);
		this.IsFlippedX = this.walkDirection == 1;
	}

	private void resetWalkTime() => this.nextWalkTime = this.sw.ElapsedSeconds + KittyConfig.WALK_COOLDOWN.GetRandomInInterval();

	public KittyInstance() {
		this.Name = "Kitty";
		this.Position = new Vector2d(20d, KittyConfig.SPAWN_POSITION_Y.GetRandomInInterval());
		this.Size = new Vector2d(90d, 90d);

		this.ImageRenderComponent = new ImageRenderComponent {
			Parent = this,
		};
		this.PhysicsComponent = new PhysicsComponent {
			Parent = this,
			Bounciness = 0.7d,
			Friction = 0.2d,
			Velocity = new Vector2d(KittyConfig.SPAWN_VELOCITY_X.GetRandomInInterval(), -KittyConfig.SPAWN_VELOCITY_Y.GetRandomInInterval())
		};
		this.MouseDetectorComponent = new MouseDetectorComponent {
			Parent = this,
			CursorIcon = CursorIcons.Hand,
		};

		this.ImageRenderComponent.SetImage(ImageResources.CatIdle);

		void onAncestryChanged(object? sender, AncestryChangedArgs args) {
			if (!this.IsDescendantOf(Engine.Workspace)) return;
			
			var startupSound = new Sound {
				Parent = this,
				Name = "StartupSound",
				Path = Path.Combine(AppContext.BaseDirectory, "assets", "Sounds", "Startup.wav")
			};
			startupSound.Stopped += (sender, args) => ((Sound)sender!).Destroy();
			startupSound.Play();

			this.AncestryChanged -= onAncestryChanged;
		}
		this.AncestryChanged += onAncestryChanged;

		this.setUpEventListeners();
	}
}