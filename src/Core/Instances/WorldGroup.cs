using ColonThreePet.Core.Events;
using System.Windows;
using System.Windows.Controls;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Class used for grouping <see cref="WorldInstance"/>s.
/// All descendand WorldInstances (not just direct children) will be positioned
/// relative to their nearest <see cref="WorldGroup"/> ancestor.
/// </summary>
public class WorldGroup : WorldInstance {
	/// <summary>
	/// Canvas that stores <see cref="UIElement"/> associated with the descendants of this <see cref="WorldGroup"/>
	/// </summary>
	internal readonly Canvas canvas = Engine.RunService.RenderThreadContext.Invoke(() => new Canvas());

	/// <summary>
	/// Adds a provided <see cref="UIElement"/> onto the <see cref="Canvas"/>
	/// associated with this <see cref="WorldGroup"/>.
	/// </summary>
	/// <remarks>
	/// This method should only be used for very specific needs,
	/// otherwise use <see cref="RenderComponent"/>s to render things on screen.
	/// </remarks>
	public void AddUIElement(UIElement drawable) {
		Engine.RunService.RenderThreadContext.Defer(drawable, "DrawableAction", () => {
			if (this.canvas.Children.Contains(drawable)) return;
			this.canvas.Children.Add(drawable);
		});
	}

	/// <summary>
	/// Removes a provided <see cref="UIElement"/> from the screen.
	/// </summary>
	/// This method should only be used for very specific needs,
	/// otherwise use <see cref="RenderComponent"/>s to render things on screen.
	/// </remarks>
	public void RemoveUIElement(UIElement drawable) {
		Engine.RunService.RenderThreadContext.Defer(drawable, "DrawableAction", () => this.canvas.Children.Remove(drawable));
	}

	private void onPropertyChanged(object? sender, PropertyChangedEventArgs args) {
		if (args.PropertyName != nameof(Position)) return;
		Engine.RunService.deferToRender(this, nameof(Position), rtc => {
			Point position = rtc.Scene.PointFromScreen(this.Position.toPoint());
			Canvas.SetLeft(this.canvas, position.X);
			Canvas.SetTop(this.canvas, position.Y);
		});
	}

	public WorldGroup() {
		this.PropertyChanged += onPropertyChanged;
	}
}