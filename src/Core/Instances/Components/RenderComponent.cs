using ColonThreePet.Core.Events;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The superclass to all <c>RenderComponents</c>,
/// which, when parented to <see cref="WorldInstance"/>s, allows them to be rendered and visible in the world
/// </summary>
public abstract class RenderComponent : WorldInstanceComponentBase {
	protected static readonly Func<Point, Point> pointFromScreen
		= Engine.RunService.renderThreadContext.Scene.PointFromScreen;

	/// <summary>
	/// Gets the WPF UI element that is put on the screen.
	/// </summary>
	public abstract FrameworkElement Drawable { get; }

	/// <summary>
	/// Exposes the <see cref="System.Windows.Media.ScaleTransform"/> applied to the <see cref="Drawable"/>.
	/// </summary>
	public abstract ScaleTransform ScaleTransform { get; }
	/// <summary>
	/// Exposes the <see cref="System.Windows.Media.RotateTransform"/> applied to the <see cref="Drawable"/>.
	/// </summary>
	public abstract RotateTransform RotateTransform { get; }

	/// <summary>
	/// This method is called on the render thread when this <see cref="RenderComponent"/>
	/// becomes active in the world. The method is intended to be used to update the <see cref="Drawable"/>'s
	/// properties when the RenderComponent becomes active
	/// </summary>
	protected virtual void updateDrawable() {
		if (this.Parent is not WorldInstance parent) return;

		// size
		Point actualSize = pointFromScreen(parent.Size.toPoint());
		this.Drawable.Width = actualSize.X;
		this.Drawable.Height = actualSize.Y;

		// position
		Point actualPosition = pointFromScreen(parent.Position.toPoint());
		Canvas.SetLeft(this.Drawable, actualPosition.X);
		Canvas.SetTop(this.Drawable, actualPosition.Y);

		// flipping
		this.ScaleTransform.ScaleX = parent.layoutScaleX;
		this.ScaleTransform.ScaleY = parent.layoutScaleY;
	}

	/// <summary>
	/// This method is called when the position or size properties of the <c>Parent</c> property are changed.
	/// </summary>
	protected virtual void parentPropertyChangeSignal(object? sender,PropertyChangedEventArgs args) {
		if (args.PropertyName == "Position")
			Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
				Point position = pointFromScreen(((WorldInstance)this.Parent).Position.toPoint());
				Canvas.SetLeft(this.Drawable, position.X);
				Canvas.SetTop(this.Drawable, position.Y);
			});
		else if (args.PropertyName == "Size")
			Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
				Point size = pointFromScreen(((WorldInstance)this.Parent).Size.toPoint());
				this.Drawable.Width = size.X;
				this.Drawable.Height = size.Y;
			});
		else if (args.PropertyName == "IsFlippedX" || args.PropertyName == "IsFlippedX")
			Engine.RunService.RenderThreadContext.Defer(this, "IsFlipped", () => {
				var parent = (WorldInstance)this.Parent;
				this.ScaleTransform.ScaleX = parent.layoutScaleX;
				this.ScaleTransform.ScaleY = parent.layoutScaleY;
			});
	}

	protected override void onActivated() {
		Engine.Workspace.AddDrawable(this.Drawable);
		Engine.RunService.RenderThreadContext.Defer(this, nameof(onActivated), this.updateDrawable);
		this.Parent.PropertyChanged += parentPropertyChangeSignal;
	}

	protected override void onDeactivated(WorldInstance target) {
		Engine.Workspace.RemoveDrawable(this.Drawable);
		target.PropertyChanged -= parentPropertyChangeSignal;
	}
}
