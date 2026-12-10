using ColonThreePet.Core.Instances;
using ColonThreePet.KittyPet.MathUtils;
using ColonThreePet.Logging;

namespace ColonThreePet.KittyPet.Kitty;

public readonly record struct Interval(double Min, double Max) {
	public double GetRandomInInterval() => Rng.NextDouble(this.Min, this.Max);
}

public static class KittyConfig {
	public readonly static Interval WALK_COOLDOWN = new(5, 9);
	public readonly static Interval SPAWN_POSITION_Y = new(250, 300);
	public readonly static Interval SPAWN_VELOCITY_X = new(350, 900);
	public readonly static Interval SPAWN_VELOCITY_Y = new(500, 900);

	public const double WALK_SPEED = 4500 * RunService.PHYSICS_STEP;
}