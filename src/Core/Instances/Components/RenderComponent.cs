using ColonThreePet.Core.Events;
using ColonThreePet.Logging;
using System.Windows;
using System.Windows.Controls;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The superclass to all <c>RenderComponents</c>,
/// which, when parented to <see cref="WorldInstance"/>s, allows them to be rendered and visible in the world
/// </summary>
public abstract class RenderComponent : WorldInstanceComponentBase {
	protected static readonly Func<Point, Point> pointFromScreen
		= Engine.RunService.renderThreadContext.Scene.PointFromScreen;

	protected bool isAttached = false;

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
		if (args.PropertyName == "Position")
			Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
				Point position = pointFromScreen(((WorldInstance)sender!).Position.toPoint());
				Canvas.SetLeft(this.Drawable, position.X);
				Canvas.SetTop(this.Drawable, position.Y);
			});
		else if (args.PropertyName == "Size") {
			Engine.RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
				Point size = pointFromScreen(((WorldInstance)sender!).Size.toPoint());
				this.Drawable.Width = size.X;
				this.Drawable.Height = size.Y;
			});
		}
	}

	protected override void onAttached() {
		if (!this.isActive || this.isAttached) return;
		this.isAttached = true;
		Engine.Workspace.AddDrawable(this.Drawable);
		Engine.RunService.RenderThreadContext.Defer(this, nameof(onAttached), this.updateDrawable);
		this.Parent.PropertyChanged += parentPropertyChangeSignal;
	}

	protected override void onDetached(WorldInstance oldParent) {
		this.isAttached = false;
		Engine.Workspace.RemoveDrawable(this.Drawable);
		oldParent.PropertyChanged -= parentPropertyChangeSignal;
	}

	protected sealed override void updateIsActive() {
		// logic:
		// this method runs first then detach then attach
		//
		// so when active is toggled (if old == isActive return),
		//	and you enable it it adds attaches the parent (no check if parent is WorldInstance because isActive guarantees it)
		//	if you disable it and the current parent is a WorldInstance you hide it (basically this and the condition above
		//	checks if you toggle isEnabled property or move the parent in or out of the workspace)
		//
		// then onDetached may run if this was actually moved out of its parent, thus detaching it from the old parent
		// and if it was attached to a new parent, onAttach runs and does its job.
		//
		// If you re-attach it then (if old == isActive returns) because it'll be active but onDetached and onAttached run

		bool old = this.isActive;

		base.updateIsActive();
		if (old == this.isActive) return;

		if (this.isActive) this.onAttached();
		else if (this.Parent is WorldInstance wi) this.onDetached(wi);
	}
}