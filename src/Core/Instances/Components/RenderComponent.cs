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
		Point actualPosition = this.getDesiredDrawablePosition();
		Canvas.SetLeft(this.Drawable, actualPosition.X);
		Canvas.SetTop(this.Drawable, actualPosition.Y);

		// flipping
		this.ScaleTransform.ScaleX = parent.layoutScaleX;
		this.ScaleTransform.ScaleY = parent.layoutScaleY;

		// z index
		// if the parent is a world group, treat it as a canvas - like a background
		// will add a ZIndex property later.
		Canvas.SetZIndex(this.Drawable, this.Parent is WorldGroup ? 0 : 1);
	}

	/// <summary>
	/// This method is called when the position or size properties of the <c>Parent</c> property are changed.
	/// </summary>
	protected virtual void parentPropertyChangeSignal(object? sender,PropertyChangedEventArgs args) {
		if (args.PropertyName == "Position") {
			if (this.Parent is WorldGroup) return;
			Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
				Point position = this.getDesiredDrawablePosition();
				Canvas.SetLeft(this.Drawable, position.X);
				Canvas.SetTop(this.Drawable, position.Y);
			});
		} else if (args.PropertyName == "Size")
			Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
				if (this.Parent is not WorldInstance wi) return;
				Point size = pointFromScreen(wi.Size.toPoint());
				this.Drawable.Width = size.X;
				this.Drawable.Height = size.Y;
			});
		else if (args.PropertyName == "IsFlippedX" || args.PropertyName == "IsFlippedX")
			Engine.RunService.RenderThreadContext.Defer(this, "IsFlipped", () => {
				if (this.Parent is not WorldInstance wi) return;
				this.ScaleTransform.ScaleX = wi.layoutScaleX;
				this.ScaleTransform.ScaleY = wi.layoutScaleY;
			});
	}

	protected override void onActivated() {
		Engine.Workspace.addRenderComponent(this);
		Engine.RunService.RenderThreadContext.Defer(this, nameof(onActivated), this.updateDrawable);
		this.Parent.PropertyChanged += parentPropertyChangeSignal;
	}

	protected override void onDeactivated(WorldInstance target) {
		Engine.Workspace.removeRenderComponent(this);
		target.PropertyChanged -= parentPropertyChangeSignal;
	}

	/// <summary>
	/// Returns the position that needs to be applied to <see cref="Drawable"/>,
	/// which is the value of <see cref="WorldInstance.Position"/> if the Parent property is a <see cref="WorldInstance"/>.
	/// If <c>Parent</c> is a <see cref="WorldGroup"/>, the method returns a <see cref="Point"/> with both axes set to <c>0</c>.
	/// If <c>Parent</c> is neither, the method returns a <see cref="Point"/> with both axes set to <c>-1</c>.
	/// </summary>
	private Point getDesiredDrawablePosition() {
		// returns (0, 0) because WorldGroup is essentially a wapper over a Canvas
		// so ui elements need to appear at the origin of that canvas.
		if (this.Parent is WorldGroup) return new Point(0d, 0d);

		if (this.Parent is WorldInstance wi) return pointFromScreen(wi.Position.toPoint());

		return new Point(-1d, -1d);
	}
}
