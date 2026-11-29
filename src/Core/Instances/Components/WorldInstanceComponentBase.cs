namespace ColonThreePet.Core.Instances;

/// <summary>
/// The base class of all components that can be parented to a <see cref="WorldInstance"/>.
/// Components provide additional functionality to their parent (eg. physics, rendering, or mouse detection).
/// Components are only active when their parent is a descendant of the <see cref="Workspace"/>.
/// </summary>
public abstract class WorldInstanceComponentBase : Instance {
	// property fields
	protected bool isEnabled = true;
	protected bool isActive = false;
	//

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
		protected set => this.setPropertyAndNotify(ref this.isActive, value);
	}

	/// <summary>
	/// This method is automatically called when the <see cref="Instance.AncestryChanged"/> event is called
	/// or the <see cref="IsEnabled"/> property is changed. By default <see cref="WorldInstanceComponentBase"/>s
	/// are active when they are enabled, parented to a <see cref="WorldInstance"/> and are ancestors of <see cref="Workspace"/>,
	/// but this method may be overriden to implement your own logic.
	/// </summary>
	protected virtual void updateIsActive() {
		this.IsActive = this.isEnabled && this.Parent is WorldInstance && this.IsAncestorOf(Engine.Workspace);
	}

	/// <summary>
	/// This method is called when the <see cref="WorldInstanceComponentBase"/> is parented to a new <see cref="WorldInstance"/>.
	/// The parent is recorded in the <see cref="Instance.Parent"/> property.
	/// When re-parented to another <see cref="WorldInstanceComponentBase"/>, this method is called after <see cref="onDetached(WorldInstance?)"/>
	/// </summary>
	protected virtual void onAttached() { }
	/// <summary>
	/// This method is called when the <see cref="WorldInstanceComponentBase"/>
	/// is parented to a new <see cref="Instance"/> (of any type) and the previous parent was a <see cref="WorldInstance"/>.
	/// When re-parented to another <see cref="WorldInstanceComponentBase"/>, this method is called first then <see cref="onAttached"/>.
	/// </summary>
	/// <param name="oldParent"></param>
	protected virtual void onDetached(WorldInstance oldParent) { }

	/// <summary>
	/// This method is called when a new <see cref="WorldInstanceComponentBase"/> is attached to this instance's parent
	/// </summary>
	protected internal virtual void onSiblingComponentAdded(WorldInstanceComponentBase sibling) { }
	/// <summary>
	/// This method is called when a <see cref="WorldInstanceComponentBase"/> is about to be detached from this instance's parent
	/// </summary>
	protected internal virtual void onSiblingComponentRemoving(WorldInstanceComponentBase sibling) { }

	protected WorldInstanceComponentBase() {
		this.AncestryChanged += (sender, args) => {
			this.updateIsActive();

			if (args.Child == this) {
				if (args.OldParent is WorldInstance wi) this.onDetached(wi);
				if (this.Parent is WorldInstance) this.onAttached();
			}
		};
	}
}