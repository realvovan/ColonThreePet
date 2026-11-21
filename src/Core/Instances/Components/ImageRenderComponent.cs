using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// When parented to <see cref="WorldInstance">, renders its parent as an image on the screen.
/// </summary>
public class ImageRenderComponent : RenderComponent {
	private readonly Image image = new() {
		Stretch = Stretch.Fill
	};

	/// <summary>
	/// Determines the image that will be shown on the screen. May be set to <see cref="BitmapImage"/>.
	/// </summary>
	public ImageSource ImageSource {
		get => this.image.Source;
		set => Engine.Workspace.DeferToRender(this, nameof(this.ImageSource), () => {
			if (Object.Equals(this.image.Source,value)) return;
			this.image.Source = value;
			this.notifyPropertyChange();
		});
	}

	/// <summary>
	/// Sets the <see cref="ImageRenderComponent.ImageSource"/> property to a <see cref="BitmapImage"/> at a provided path
	/// </summary>
	public void SetImage(string path) => this.ImageSource = new BitmapImage(new Uri(path));

	public override FrameworkElement GetDrawable() => this.image;
}