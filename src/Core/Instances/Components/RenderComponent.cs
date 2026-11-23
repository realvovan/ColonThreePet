using ColonThreePet.Core.Events;
using System.Windows;
using System.Windows.Controls;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The superclass to all <c>RenderComponents</c>,
/// which, when parented to <see cref="WorldInstance"/>s, allows them to be rendered and visible in the world
/// </summary>
public abstract class RenderComponent : Instance {
	// property fields
	private bool isEnabled = true;
	private bool isActive = false;
	//

	protected static readonly RunService RunService = Engine.GetService<RunService>();

	/// <summary>Toggles whether or not the component is enabled.</summary>
	public bool IsEnabled {
		get => this.isEnabled;
		set {
			this.setPropertyAndNotify(ref this.isEnabled, value);
			this.updateIsActive();
		}
	}

	/// <summary>Indicated if the component is active in the world</summary>
	public bool IsActive {
		get => this.isActive;
		private set => this.setPropertyAndNotify(ref this.isActive, value);
	}

	/// <summary>
	/// Returns the WPF UI element that is put on the screen.
	/// </summary>
	public abstract FrameworkElement GetDrawable();
	
	/// <summary>
	/// Updates the position and size of the UI element on the screen.
	/// The method is called when the <c>Parent</c> property of the <see cref="RenderComponent"/> is changed
	/// </summary>
	protected virtual void updateDrawable() {
		if (this.Parent is not WorldInstance parent) return;
		var drawable = this.GetDrawable();
		drawable.Width = parent.Size.X;
		drawable.Height = parent.Size.Y;
		Canvas.SetLeft(drawable,parent.Position.X);
		Canvas.SetTop(drawable,parent.Position.Y);
	}

	/// <summary>
	/// This method is called when the position or size properties of the <c>Parent</c> property are changed.
	/// </summary>
	protected virtual void parentPropertyChangeSignal(object? sender,PropertyChangedEventArgs args) {
		switch (args.PropertyName) {
			case "Position":
				RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
					var position = ((WorldInstance)sender!).Position;
					Canvas.SetLeft(this.GetDrawable(),position.X);
					Canvas.SetTop(this.GetDrawable(),position.Y);
				});
				break;
			case "Size":
				RunService.RenderThreadContext.Defer(this, args.PropertyName, () => {
					var size = ((WorldInstance)sender!).Size;
					this.GetDrawable().Width = size.X;
					this.GetDrawable().Height = size.Y;
				});
				break;
		}
	}

	/// <summary>Sets the <c>IsActive</c> property depending on the <c>IsEnabled</c>,
	/// the <c>Parent</c> property, and its ancestry.
	/// </summary>
	private void updateIsActive() {
		this.IsActive = this.IsEnabled && this.Parent is WorldInstance && this.IsAncestorOf(Engine.Workspace);
	}

	protected override void onParentChange(Instance? oldParent) {
		RunService.RenderThreadContext.Defer(this, nameof(this.Parent), this.updateDrawable);
		if (oldParent is WorldInstance) oldParent.PropertyChanged -= parentPropertyChangeSignal;
		if (this.Parent is WorldInstance) this.Parent.PropertyChanged += parentPropertyChangeSignal;
	}

	protected RenderComponent() {
		this.AncestryChanged += (sender,args) => this.updateIsActive();
	}
}