using ColonThreePet.Core.Math;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// When parented to <see cref="WorldInstance"/>, renders it as a rectangle on the screen.
/// </summary>
public sealed class RectangleRenderComponent : RenderComponent {
	// property fields
	private ColorSource backgroundColor = Color3.FromRGB(0,0,0);
	//

	private Rectangle rect = null!;
	private ScaleTransform scaleTransform = null!;
	private RotateTransform rotateTransform = null!;

	public override FrameworkElement Drawable => this.rect;
	public override ScaleTransform ScaleTransform => this.scaleTransform;
	public override RotateTransform RotateTransform => this.rotateTransform;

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

	public RectangleRenderComponent() {
		Engine.RunService.RenderThreadContext.Invoke(() => {
			this.rect = new Rectangle();

			this.scaleTransform = new ScaleTransform();
			this.rotateTransform = new RotateTransform();
			this.rect.LayoutTransform = new TransformGroup {
				Children = [this.scaleTransform, this.rotateTransform]
			};
		});
	}
}