using ColonThreePet.Core.Math;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace ColonThreePet.Core.TextUtils;

static class FontScaleCalc {
	/// <summary>
	/// Returns the maximum font size that can be applied to text with provided parameters.
	/// </summary>
	public static double GetScaledFontSize(
		string text,
		Vector2d size,
		FontFamily fontFamily,
		System.Windows.FontStyle fontStyle,
		FontWeight fontWeight,
		FontStretch fontStretch,
		double pixelsPerDip
	) {
		var typeface = new Typeface(
			fontFamily,
			fontStyle,
			fontWeight,
			fontStretch
		);
		bool fits(double emSize) {
			var ft = new FormattedText(
				text,
				CultureInfo.CurrentUICulture,
				FlowDirection.LeftToRight,
				typeface,
				emSize,
				Brushes.Black,
				null,
				TextFormattingMode.Ideal,
				pixelsPerDip
			) {
				MaxTextWidth = size.X
			};
			return ft.MinWidth <= size.X && ft.Height <= size.Y;
		}

		double low = 0d, high = 500d;
		while (high - low > 0.01) {
			double mid = (low + high) / 2;
			if (fits(mid)) low = mid;
			else high = mid;
		}

		return low;
	}
}