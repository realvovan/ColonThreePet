using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// When parented to <see cref="WorldInstance">, renders its parent as an image on the screen.
/// </summary>
public class ImageRenderComponent : RenderComponent {
	private readonly Image image;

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
		RunService.RenderThreadContext.Defer(this, nameof(this.ImageSource), () => {
			this.ImageSource = new BitmapImage(new Uri(path));
		});
	}
	/// <summary>
	/// Sets the <see cref="ImageRenderComponent.ImageSource"/> to a provided image.
	/// The image object must be created on the rendering thread. (See <seealso cref="RunService.RenderThreadContext"/>)
	/// </summary>
	public void SetImage(ImageSource image) {
		RunService.RenderThreadContext.Defer(this, nameof(this.ImageSource), () => {
			this.ImageSource = image;
		});
	}

	public override FrameworkElement GetDrawable() => this.image;

	public ImageRenderComponent() : base() {
		this.image = RunService.RenderThreadContext.Invoke(() => new Image {
			Stretch = Stretch.Fill,
		});
	}
}