using ColonThreePet.Core;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ColonThreePet.KittyPet.R;

static class ImageResources {
	public static readonly ImageSource CatIdle = createImage("CatIdle.png");
	public static readonly ImageSource CatIdle2 = createImage("CatIdle2.png");
	public static readonly ImageSource CatSnail = createImage("CatMoving.png");

	private static string imageDir => Path.Combine(AppContext.BaseDirectory, "assets", "Images");

	private static ImageSource createImage(string name) {
		return Engine.RunService.RenderThreadContext.Invoke(() => {
			return new BitmapImage(new Uri(Path.Combine(imageDir, name), UriKind.RelativeOrAbsolute));
		});
	}
}