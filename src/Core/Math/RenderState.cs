namespace ColonThreePet.Core.Math;

public readonly record struct RenderState(Vector2d Position, Vector2d Size) {
	public static RenderState Lerp(in RenderState a, in RenderState b, double alpha) {
		return new RenderState {
			Position = a.Position.Lerp(b.Position, alpha),
			Size = a.Size.Lerp(b.Size, alpha)
		};
	}
}