using ColonThreePet.Core.Events;
using System.Windows;
using System.Windows.Controls;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The superclass to all <c>RenderComponents</c>,
/// which, when parented to <see cref="WorldInstance"/>s, allows them to be rendered and visible in the world
/// </summary>
public abstract class RenderComponent : WorldInstanceComponentBase {
	protected static readonly RunService RunService = Engine.GetService<RunService>();
	protected static readonly Func<Point, Point> pointFromScreen
		= RunService.renderThreadContext.Scene.PointFromScreen;

	/// <summary>
	/// Gets the WPF UI element that is put on the screen.
	/// </summary>
	public abstract FrameworkElement Drawable { get; }
	
	/// <summary>
	/// Updates the position and size of the UI element on the screen.
	/// The method is called when the <c>Parent</c> property of the <see cref="RenderComponent"/> is changed
	/// </summary>
	protected virtual void updateDrawable() {
		if (this.Parent is not WorldInstance parent) return;
		var drawable = this.Drawable;
		Point actualSize = pointFromScreen(parent.Size.toPoint());
		drawable.Width = actualSize.X;
		drawable.Height = actualSize.Y;
		Point actualPosition = pointFromScreen(parent.Position.toPoint());
		Canvas.SetLeft(drawable, actualPosition.X);
		Canvas.SetTop(drawable, actualPosition.Y);
	}

	/// <summary>
	/// This method is called when the position or size properties of the <c>Parent</c> property are changed.
	/// </summary>
	protected virtual void parentPropertyChangeSignal(object? sender,PropertyChangedEventArgs args) {
		switch (args.PropertyName) {
			case "Position":
				RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
					Point position = pointFromScreen(((WorldInstance)sender!).Position.toPoint());
					Canvas.SetLeft(this.Drawable,position.X);
					Canvas.SetTop(this.Drawable,position.Y);
				});
				break;
			case "Size":
				RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
					Point size = pointFromScreen(((WorldInstance)sender!).Size.toPoint());
					this.Drawable.Width = size.X;
					this.Drawable.Height = size.Y;
				});
				break;
		}
	}

	protected override void onAttached() {
		Engine.Workspace.AddDrawable(this.Drawable);
		RunService.RenderThreadContext.Defer(this, nameof(onAttached), this.updateDrawable);
		this.Parent.PropertyChanged += parentPropertyChangeSignal;
	}

	protected override void onDetached(WorldInstance oldParent) {
		Engine.Workspace.RemoveDrawable(this.Drawable);
		oldParent.PropertyChanged -= parentPropertyChangeSignal;
	}

	protected sealed override void updateIsActive() {
		base.updateIsActive();

		if (this.isActive) {
			Engine.Workspace.AddDrawable(this.Drawable);
		} else {
			Engine.Workspace.RemoveDrawable(this.Drawable);
		}
	}
}