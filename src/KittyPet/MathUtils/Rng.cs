namespace ColonThreePet.KittyPet.MathUtils;

static class Rng {
	private static readonly Random rng = new();

	/// <inheritdoc cref="Random.Next"/>
	public static int Next() => rng.Next();

	/// <inheritdoc cref="Random.Next(int)"/>
	public static int Next(int maxValue) => rng.Next(maxValue);

	/// <inheritdoc cref="Random.Next(int, int)"/>
	public static int Next(int minValue, int maxValue) => rng.Next(minValue, maxValue);

	/// <inheritdoc cref="Random.NextDouble"/>
	public static double NextDouble() => rng.NextDouble();

	/// <summary>Returns a random floating-point number that is within a specified range.</summary>
	/// <param name="minValue">The inclusive lower bound of the random number returned.</param>
	/// <param name="maxValue">The exclusive upper bound of the random number returned. <paramref name="maxValue"/> must be greater than or equal to <paramref name="minValue"/>.</param>
	/// <returns>
	/// A double-percision floating point number greater than or equal to <paramref name="minValue"/> and less than <paramref name="maxValue"/>; that is, the range of return values includes <paramref name="minValue"/>
	/// but not <paramref name="maxValue"/>. If minValue equals <paramref name="maxValue"/>, <paramref name="minValue"/> is returned.
	/// </returns>
	public static double NextDouble(double minValue, double maxValue) {
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minValue, maxValue);

		return rng.NextDouble() * (maxValue - minValue) + minValue;
	}
}