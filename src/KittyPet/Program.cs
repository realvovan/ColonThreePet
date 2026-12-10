using ColonThreePet.Core;
using ColonThreePet.Core.Instances;
using ColonThreePet.Core.Math;
using ColonThreePet.Logging;
using ColonThreePet.KittyPet.Kitty;

namespace ColonThreePet.KittyPet;

static class Program {
	static void createRect(string name, Vector2d position, Vector2d size, bool visible) {
		var rect = new WorldInstance {
			Name = name,
			Size = size,
			Position = position,
			Parent = Engine.Workspace
		};
		_ = new PhysicsComponent {
			Name = $"{name}PhysicsComponent",
			IsAnchored = true,
			CanCollide = true,
			Friction = 0.1d,
			Parent = rect
		};
		if (visible)
			_ = new RectangleRenderComponent {
				Parent = rect,
				BackgroundColor = new LinearGraidnetColor(new ColorGradientSequenceBuilder()
					.AddColor(Color3.FromRGB(255, 15, 0), 0)
					.AddColor(Color3.FromRGB(55, 0, 255), 0.6)
					.AddColor(Color3.FromRGB(150, 150, 20), 1)
				)
			};
	}
	static void initWorkspace(bool visibleWalls = false) {
		var screenSize = Engine.Workspace.ScreenSize;
		const double WALL_THICKNESS = 100d;
		createRect("Floor", new Vector2d(0, screenSize.Y + 2), new Vector2d(screenSize.X, WALL_THICKNESS), visibleWalls);
		createRect("Roof", new Vector2d(0, -WALL_THICKNESS), new Vector2d(screenSize.X, WALL_THICKNESS), visibleWalls);
		createRect("LeftWall", new Vector2d(-WALL_THICKNESS, 0), new Vector2d(WALL_THICKNESS, screenSize.Y), visibleWalls);
		createRect("RightWall", new Vector2d(screenSize.X, 0), new Vector2d(WALL_THICKNESS, screenSize.Y), visibleWalls);
	}
	static void createKitty() {
		_ = new KittyInstance {
			Parent = Engine.Workspace
		};
	}

	static void Main() {
		Logger.WriteToFile = false; // change this if you want logging

		Engine.Workspace.PropertyChanged += (_, args) => {
			if (args.PropertyName == nameof(Engine.Workspace.ScreenSize)) {
				initWorkspace();
			}
		};

		createKitty();

		Engine.Instance.Start();
	}
}
