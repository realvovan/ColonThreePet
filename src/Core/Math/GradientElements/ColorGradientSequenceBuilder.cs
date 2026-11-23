namespace ColonThreePet.Core.Math;

public sealed class ColorGradientSequenceBuilder {
	private readonly List<ColorGradientElement> elements = new();

	public bool Built { get; private set; } = false;

	public ColorGradientSequenceBuilder AddColor(Color3 color, double offset) {
		if (this.Built) throw new InvalidOperationException("Cannot add color to a built GradientStopCollectionBuilder");
		this.elements.Add(new ColorGradientElement(color, offset));
		return this;
	}

	public IReadOnlyList<ColorGradientElement> Build() {
		this.Built = true;
		if (this.elements.Count == 0)
			this.elements.Add(new ColorGradientElement(Color3.FromRGB(255, 255, 255), 0d));
		return this.elements;
	}
}
