using System.Windows.Media;

namespace ColonThreePet.Core.Math;

public abstract class ColorGradient : ColorSource {
	protected readonly IReadOnlyList<ColorGradientElement> gradientStops;

	public override int GetHashCode() {
		var hash = new HashCode();
		foreach (var i in this.gradientStops) hash.Add(i);
		return hash.ToHashCode();
	}

	public override bool Equals(object? obj) {
		if (obj is ColorGradient otherGradient) return this == otherGradient;
		else if (obj is Color3 otherColor) return this == otherColor;
		return false;
	}

	protected GradientStopCollection getGradientStops() {
		var stops = new GradientStopCollection(this.gradientStops.Count);
		for (int i = 0; i < this.gradientStops.Count; i++) {
			var element = this.gradientStops[i];
			stops.Add(new GradientStop(Color.FromRgb(element.Color.R, element.Color.G, element.Color.B), element.Offset));
		}
		return stops;
	}

	public ColorGradient(Color3 color) {
		this.gradientStops = new ColorGradientSequenceBuilder().AddColor(color, 0d).Build();
	}
	public ColorGradient(ColorGradientSequenceBuilder colorBuilder) {
		this.gradientStops = colorBuilder.Build();
	}

	public static bool operator ==(ColorGradient a, ColorGradient b) {
		if (a.gradientStops.Count != b.gradientStops.Count) return false;
		for (int i = 0; i < a.gradientStops.Count; i++) {
			var stopA = a.gradientStops[i];
			var stopB = b.gradientStops[i];
			if (stopA.Color != stopB.Color || stopA.Offset != stopB.Offset) return false;
		}
		return true;
	}
	public static bool operator !=(ColorGradient a, ColorGradient b) => !(a == b);

	public static bool operator ==(ColorGradient a, Color3 b) {
		if (a.gradientStops.Count != 1) return false;
		var color = a.gradientStops[0].Color;
		return b.R == color.R && b.G == color.G && b.B == color.B;
	}
	public static bool operator !=(ColorGradient a, Color3 b) => !(a == b);

	public static bool operator ==(Color3 a, ColorGradient b) => b == a;
	public static bool operator !=(Color3 a, ColorGradient b) => !(b == a);
}