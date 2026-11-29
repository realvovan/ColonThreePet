using ColonThreePet.Core.Math;
using System.Windows;
using System.Windows.Shapes;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// When parented to <see cref="WorldInstance"/>, renders it as a rectangle on the screen.
/// </summary>
public sealed class RectangleRenderComponent : RenderComponent {
	// property fields
	private ColorSource backgroundColor = Color3.FromRGB(0,0,0);
	//

	private readonly Rectangle rect = Engine.GetService<RunService>().RenderThreadContext.Invoke(() => new Rectangle());

	public override FrameworkElement Drawable => this.rect;

	public ColorSource BackgroundColor {
		get => this.backgroundColor;
		set {
			this.setPropertyAndNotify(ref this.backgroundColor, value);
			Engine.GetService<RunService>().RenderThreadContext.Defer(this, nameof(this.BackgroundColor), () => this.rect.Fill = value.ToBrush());
		}
	}

	protected override void updateDrawable() {
		base.updateDrawable();
		this.rect.Fill = this.backgroundColor.ToBrush();
	}
}