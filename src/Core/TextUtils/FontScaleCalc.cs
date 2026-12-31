using ColonThreePet.Core.Math;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ColonThreePet.Core.TextUtils;

static class FontScaleCalc {

	public static double GetMaxFontSize(TextBlock block, Vector2d boxSize) {
		double width = boxSize.X - block.Padding.Left - block.Padding.Right;
		double height = boxSize.Y - block.Padding.Top - block.Padding.Bottom;
		if (width <= 0 || height <= 0) return 0;

		string text = string.IsNullOrEmpty(block.Text) ? "Ag" : block.Text;
		var typeface = new Typeface(
			block.FontFamily, block.FontStyle, block.FontWeight, block.FontStretch);
		var mode = TextOptions.GetTextFormattingMode(block);
		double pixelsPerDip = VisualTreeHelper.GetDpi(block).PixelsPerDip;
		bool wrap = block.TextWrapping != TextWrapping.NoWrap;
		bool fixedLineHeight = !double.IsNaN(block.LineHeight) && block.LineHeight > 0;

		FormattedText Measure(double size) {
			var ft = new FormattedText(
				text, CultureInfo.CurrentUICulture, block.FlowDirection,
				typeface, size, Brushes.Black, null, mode, pixelsPerDip);
			ft.SetTextDecorations(block.TextDecorations);
			if (fixedLineHeight) ft.LineHeight = block.LineHeight;
			if (wrap) ft.MaxTextWidth = width;
			return ft;
		}

		// Simple case: one measurement, then scale
		if (!wrap && !fixedLineHeight && mode == TextFormattingMode.Ideal) {
			var ft = Measure(100);
			return 100 * System.Math.Min(
				width / ft.WidthIncludingTrailingWhitespace,
				height / ft.Height);
		}

		// Otherwise search, using off-screen measurements only
		double low = 0, high = 1000;
		while (high - low > 0.1) {
			double mid = (low + high) / 2;
			var ft = Measure(mid);
			double needed = wrap ? ft.MinWidth : ft.WidthIncludingTrailingWhitespace;

			if (needed <= width && ft.Height <= height) low = mid;
			else high = mid;
		}
		return low;
	}
}
