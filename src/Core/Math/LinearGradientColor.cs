using System.Windows.Media;

namespace ColonThreePet.Core.Math;

public enum LinearGradientDirection {
	LeftRight,
	RightLeft,
	TopBottom,
	BottomTop,
	Custom
}

public class LinearGraidnetColor : ColorGradient {
	public Vector2d StartPoint { get; init; }
	public Vector2d EndPoint { get; init; }
	protected internal override Brush ToBrush() => new LinearGradientBrush {
		GradientStops = this.getGradientStops(),
		StartPoint = this.StartPoint.toPoint(),
		EndPoint = this.EndPoint.toPoint()
	};

	public LinearGraidnetColor(Color3 color) : base(color) { }
	public LinearGraidnetColor(ColorGradientSequenceBuilder colorBuilder, LinearGradientDirection direction = LinearGradientDirection.TopBottom)
		: base(colorBuilder)
	{
		(this.StartPoint, this.EndPoint) = parseRotation(direction);
	}

	private static (Vector2d start, Vector2d end) parseRotation(LinearGradientDirection direction) {
		return direction switch {
			LinearGradientDirection.LeftRight => (new Vector2d(0d, 0.5), new Vector2d(1d, 0.5)),
			LinearGradientDirection.RightLeft => (new Vector2d(1d, 0.5), new Vector2d(0d, 0.5)),
			LinearGradientDirection.TopBottom => (new Vector2d(0.5, 0d), new Vector2d(0.5, 1d)),
			LinearGradientDirection.BottomTop => (new Vector2d(0.5, 1d), new Vector2d(0.5, 0d)),
			LinearGradientDirection.Custom => (Vector2d.Zero, Vector2d.Zero),
			_ => throw new ArgumentException("Invalid rotation enum value", nameof(direction)),
		};
	}
}