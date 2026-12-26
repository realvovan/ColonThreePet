using ColonThreePet.Core.Events;
using ColonThreePet.Core.Math;
using ColonThreePet.Core.TextUtils;
using ColonThreePet.Logging;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// When parented to a <see cref="WorldInstanceComponentBase"/>, renders it as text on the screen.
/// </summary>
public sealed class TextRenderComponent : RenderComponent {
	// property fields
	private ColorSource textColor = Color3.FromRGB(255, 255, 255);
	private ColorSource backgroundColor = Color3.FromRGB(0, 0, 0);
	private float textOpacity = 1f;
	private float backgroundOpacity = 0f;
	private float fontSize = 12f;
	private string text = null!;
	private string fontFamily = "Times New Roman";
	private TextAlignment textAlignment = TextAlignment.Left;
	private bool textScaled = false;
	private TextUtils.FontStyle fontStyle;
	//

	private TextBlock textBlock = null!;
	private ScaleTransform scaleTransform = null!;
	private RotateTransform rotateTransform = null!;

	public override FrameworkElement Drawable => this.textBlock;
	public override ScaleTransform ScaleTransform => this.scaleTransform;
	public override RotateTransform RotateTransform => this.rotateTransform;

	/// <summary>Determines the color of rendered text.</summary>
	public ColorSource TextColor {
		get => this.textColor;
		set {
			bool updated = this.setPropertyAndNotify(ref this.textColor, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(TextColor), () => {
				var brush = this.textColor.ToBrush();
				brush.Opacity = this.textOpacity;
				this.textBlock.Foreground = brush;
			});
		}
	}

	/// <summary>Determines the color of the background of rendered text.</summary>
	public ColorSource BackgroundColor {
		get => this.backgroundColor;
		set {
			bool updated = this.setPropertyAndNotify(ref this.backgroundColor, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(BackgroundColor), () => {
				var brush = this.backgroundColor.ToBrush();
				brush.Opacity = this.backgroundOpacity;
				this.textBlock.Background = brush;
			});
		}
	}

	/// <summary>Determines the opacity of rendered text.</summary>
	public float TextOpacity {
		get => this.textOpacity;
		set {
			bool updated = this.setPropertyAndNotify(ref this.textOpacity, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(TextOpacity), () => this.textBlock.Foreground.Opacity = this.textOpacity);
		}
	}

	/// <summary>Determines the opacity of the background of rendered text.</summary>
	public float BackgroundOpacity {
		get => this.textOpacity;
		set {
			bool updated = this.setPropertyAndNotify(ref this.backgroundOpacity, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(BackgroundOpacity), () => this.textBlock.Background.Opacity = this.backgroundOpacity);
		}
	}

	/// <summary>Determines the font size of rendered text.</summary>
	public float FontSize {
		get => this.fontSize;
		set {
			if (this.textScaled) {
				Logger.Warning($"Cannot change font size of {this} because TextScaled property is set to true");
				return;
			}

			bool updated = this.setPropertyAndNotify(ref this.fontSize, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(FontSize), () => this.textBlock.FontSize = this.fontSize);
		}
	}

	/// <summary>Determines the text rendered on the screen.</summary>
	public string Text {
		get => this.text;
		set {
			bool updated = this.setPropertyAndNotify(ref this.text, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(Text), () => this.textBlock.Text = this.text);
		}
	}

	/// <summary>Determines the font family of rendered text.</summary>
	public string FontFamily {
		get => this.fontFamily;
		set {
			bool updated = this.setPropertyAndNotify(ref this.fontFamily, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(FontFamily), ()
				=> this.textBlock.FontFamily = new FontFamily(this.fontFamily));
		}
	}

	/// <summary>Determines text alignment of rendered text.</summary>
	public TextAlignment TextAlignment {
		get => this.textAlignment;
		set {
			bool updated = this.setPropertyAndNotify(ref this.textAlignment, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(TextAlignment), () => this.textBlock.TextAlignment = this.textAlignment);
		}
	}

	/// <summary>Determines whether font size is automatically scaled to the parent <see cref="WorldInstance"/>.</summary>
	public bool TextScaled {
		get => this.textScaled;
		set {
			bool updated = this.setPropertyAndNotify(ref this.textScaled, value);
			if (!updated || !value || !this.isActive) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(fitText), this.fitText);
		}
	}

	/// <summary>Determines the font style applied to rendered text.</summary>
	public TextUtils.FontStyle FontStyle {
		get => this.fontStyle;
		set {
			bool updated = this.setPropertyAndNotify(ref this.fontStyle, value);
			if (!updated) return;
			Engine.RunService.RenderThreadContext.Defer(this, nameof(FontStyle), () => {
				TextDecorationCollection? decorations = null;
				if (this.fontStyle.IsUnderline) {
					decorations ??= new TextDecorationCollection();
					decorations.Add(TextDecorations.Underline);
				}
				if (this.fontStyle.IsBaseline) {
					decorations ??= new TextDecorationCollection();
					decorations.Add(TextDecorations.Baseline);
				}
				if (this.fontStyle.IsStriketrough) {
					decorations ??= new TextDecorationCollection();
					decorations.Add(TextDecorations.Strikethrough);
				}
				if (this.fontStyle.IsOverline) {
					decorations ??= new TextDecorationCollection();
					decorations.Add(TextDecorations.OverLine);
				}
				this.textBlock.TextDecorations = decorations;

				this.textBlock.FontWeight = this.fontStyle.IsBold ? FontWeights.Bold : FontWeights.Normal;
				this.textBlock.FontStyle = this.fontStyle.IsItalic ? FontStyles.Italic : FontStyles.Normal;
			});
		}
	}

	/// <summary>
	/// Scales the font size to the parent <see cref="WorldInstance"/>
	/// and updates <see cref="FontSize"/> property.
	/// </summary>
	private void fitText() {
		if (this.Parent is not WorldInstance parent) return;

		double fontSize = FontScaleCalc.GetScaledFontSize(
			this.text,
			parent.Size,
			this.textBlock.FontFamily,
			this.textBlock.FontStyle,
			this.textBlock.FontWeight,
			this.textBlock.FontStretch,
			VisualTreeHelper.GetDpi(this.textBlock).PixelsPerDip
		);

		// updates the font size on ui
		// (remember this method must be called on the ui thread since it reads ui properties)
		this.textBlock.FontSize = fontSize;

		// tells the main thread to update Instance property
		Engine.RunService.MainThreadContext.Defer(this, nameof(FontSize), ()
			=> this.setPropertyAndNotify(ref this.fontSize, (float)fontSize, nameof(FontSize)));
	}

	/// <summary>
	/// Initializes certain properties of <see cref="TextBlock"/>
	/// upon the creation of this <see cref="TextRenderComponent"/>.
	/// </summary>
	private void setUpProperties() {
		var foregroundBrush = this.textColor.ToBrush();
		foregroundBrush.Opacity = this.textOpacity;
		var backgroundBrush = this.backgroundColor.ToBrush();
		backgroundBrush.Opacity = this.backgroundOpacity;

		this.textBlock.Foreground = foregroundBrush;
		this.textBlock.Background = backgroundBrush;

		this.textBlock.FontSize = this.fontSize;
		this.textBlock.FontFamily = new FontFamily(this.fontFamily);

		this.text = this.Name;
		this.textBlock.Text = this.text;
	}

	protected override void updateDrawable() {
		base.updateDrawable();

		if (this.textScaled) this.fitText(); // update font size when the parent is changed
	}

	protected override void parentPropertyChangeSignal(object? sender, PropertyChangedEventArgs args) {
		if (args.PropertyName != "Size") {
			base.parentPropertyChangeSignal(sender, args);
			return;
		}
		Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
			Point size = pointFromScreen(((WorldInstance)this.Parent).Size.toPoint());
			this.Drawable.Width = size.X;
			this.Drawable.Height = size.Y;

			if (this.textScaled && this.isActive) this.fitText(); // update font size when the size of the parent changes
		});
	}

	public TextRenderComponent() {
		Engine.RunService.RenderThreadContext.Invoke(() => {
			this.textBlock = new TextBlock {
				TextWrapping = TextWrapping.Wrap
			};
			this.scaleTransform = new ScaleTransform();
			this.rotateTransform = new RotateTransform();
			this.textBlock.LayoutTransform = new TransformGroup {
				Children = [this.scaleTransform, this.rotateTransform]
			};

			this.setUpProperties();
		});
	}
}