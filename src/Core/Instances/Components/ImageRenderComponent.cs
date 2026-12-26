using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ColonThreePet.Core.Instances;

/// <summary>
///When parented to a <see cref="WorldInstanceComponentBase"/>, renders it as an image on the screen.
/// </summary>
public sealed class ImageRenderComponent : RenderComponent {
	private Image image = null!;
	private ScaleTransform scaleTransform = null!;
	private RotateTransform rotateTransform = null!;

	public override FrameworkElement Drawable => this.image;
	public override ScaleTransform ScaleTransform => this.scaleTransform;
	public override RotateTransform RotateTransform => this.rotateTransform;

	/// <summary>
	/// Determines the image that will be shown on the screen.
	/// </summary>
	public ImageSource ImageSource {
		get => this.image.Source;
		private set {
			// expects that the image is owned by the Rendering thread
			if (Object.Equals(this.image.Source, value)) return;
			this.image.Source = value;
			this.notifyPropertyChange();
		}
	}

	/// <summary>
	/// Sets the <see cref="ImageRenderComponent.ImageSource"/> property to a <see cref="BitmapImage"/> at a provided path
	/// </summary>
	public void SetImage(string path) {
		Engine.GetService<RunService>().RenderThreadContext.Defer(this, nameof(this.ImageSource), () => {
			this.ImageSource = new BitmapImage(new Uri(path));
		});
	}
	/// <summary>
	/// Sets the <see cref="ImageRenderComponent.ImageSource"/> to a provided image.
	/// The image object must be created on the rendering thread. (See <seealso cref="RunService.RenderThreadContext"/>)
	/// </summary>
	public void SetImage(ImageSource image) {
		Engine.GetService<RunService>().RenderThreadContext.Defer(this, nameof(this.ImageSource), () => {
			this.ImageSource = image;
		});
	}

	public ImageRenderComponent() {
		Engine.RunService.RenderThreadContext.Invoke(() => {
			this.image = new Image {
				Stretch = Stretch.Fill
			};

			this.scaleTransform = new ScaleTransform();
			this.rotateTransform = new RotateTransform();
			this.image.LayoutTransform = new TransformGroup {
				Children = [this.scaleTransform, this.rotateTransform]
			};
		});
	}
}