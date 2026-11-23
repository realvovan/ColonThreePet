namespace ColonThreePet.Core.Math;

public sealed class ColorGradientElement(Color3 color, double offset) {
	public readonly Color3 Color = color;
	public readonly double Offset = offset;

	public override int GetHashCode() => HashCode.Combine(this.Color.GetHashCode(), this.Offset);

	public override bool Equals(object? obj) => obj is ColorGradientElement element && this == element;

	public static bool operator ==(ColorGradientElement left, ColorGradientElement right)
		=> left.Color == right.Color && left.Offset == right.Offset;

	public static bool operator !=(ColorGradientElement left, ColorGradientElement right) => !(left == right);
}