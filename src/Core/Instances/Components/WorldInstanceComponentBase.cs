using ColonThreePet.Core.Events;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The base class of all components that can be parented to a <see cref="WorldInstance"/>.
/// Components provide additional functionality to their parent (eg. physics, rendering, or mouse detection).
/// Components are only active when their parent is a descendant of the <see cref="Workspace"/>.
/// </summary>
public abstract class WorldInstanceComponentBase : Instance {
	// property fields
	/// <summary>This field should only be used to read from, use <see cref="IsEnabled"/> to write the property.</summary>
	protected bool isEnabled = true;
	/// <summary>This field should only be used to read from, use <see cref="IsActive"/> to write the property.</summary>
	protected bool isActive = false;
	//

	/// <summary>
	/// The <see cref="WorldInstance"/> that <see cref="onActivated"/> was last called for,
	/// or null if no effects are currently applied. Used to undo effects after
	/// <see cref="Instance.Parent"/> has already changed.
	/// </summary>
	private WorldInstance? effectsTarget;

	/// <summary>Determines whether the component is enabled.</summary>
	public bool IsEnabled {
		get => this.isEnabled;
		set {
			this.setPropertyAndNotify(ref this.isEnabled, value);
			this.refreshActive();
		}
	}

	/// <summary>Determines whether the component is active in the world.</summary>
	public bool IsActive {
		get => this.isActive;
		protected set {
			this.setPropertyAndNotify(ref this.isActive, value);
			this.syncEffects();
		}
	}


	protected void refreshActive() {
		this.IsActive = this.shouldBeActive();
	}

	private void onAncestryChanged(object? sender, AncestryChangedArgs args) {
		if (args.Child == this) {
			this.releaseEffects();
			if (args.OldParent is WorldInstance oldParent) this.onDetached(oldParent);
			if (this.Parent is WorldInstance) this.onAttached();
		}
		this.refreshActive();
	}

	/// <summary>
	/// Brings applied effects in line with <see cref="IsActive"/> and the current parent.
	/// Undoes effects on the old target and applies them to the new one when they differ.
	/// </summary>
	/// <remarks>
	/// <see cref="effectsTarget"/> is assigned before <see cref="onActivated"/> runs, so the
	/// state stays consistent if the hook triggers another refresh.
	/// </remarks>
	private void syncEffects() {
		var desired = this.isActive ? this.Parent as WorldInstance : null;
		if (desired == this.effectsTarget) return;

		this.releaseEffects();
		if (desired is not null) {
			this.effectsTarget = desired;
			this.onActivated();
		}
	}

	/// <summary>
	/// Undoes effects on <see cref="effectsTarget"/> if any are applied. Does nothing otherwise,
	/// so <see cref="onDeactivated"/> is never called for effects that were never applied.
	/// </summary>
	private void releaseEffects() {
		if (this.effectsTarget is null) return;
		WorldInstance target = this.effectsTarget;
		this.effectsTarget = null;
		this.onDeactivated(target);
	}

	/// <summary>
	/// Computes whether this component should currently be active. This is the single place
	/// where the activation rules live.
	/// </summary>
	/// <returns>
	/// <see langword="true"/> if the component is enabled, its parent is a <see cref="WorldInstance"/>, and it is a
	/// descendant of the workspace.
	/// </returns>
	/// <remarks>
	/// Must be free of side effects, because it can be called at any time. Subclasses should
	/// extend the rules with <c>base.shouldBeActive() &amp;&amp; ...</c>, which guarantees
	/// <see cref="Instance.Parent"/> is a <see cref="WorldInstance"/> for the rest of the
	/// expression.
	/// </remarks>
	protected virtual bool shouldBeActive() {
		return this.isEnabled && this.Parent is WorldInstance && this.IsDescendantOf(Engine.Workspace);
	}

	/// <summary>
	/// Called when this component's parent becomes a <see cref="WorldInstance"/>, including a
	/// move from one world instance to another.
	/// </summary>
	/// <remarks>
	/// Use for membership concerns such as validation and notifying siblings. Do not apply
	/// visible effects here; that belongs in <see cref="onActivated"/>. Effects are not applied
	/// yet when this runs, and <see cref="IsActive"/> may be stale.
	/// </remarks>
	protected virtual void onAttached() { }
	/// <summary>
	/// Called when this component's parent stops being a <see cref="WorldInstance"/>, including a
	/// move to another world instance (in which case <see cref="onAttached"/> follows).
	/// </summary>
	/// <param name="oldParent">The world instance that was the parent before the change.</param>
	/// <remarks>
	/// Effects have already been undone when this runs. The component is no longer a child of
	/// <paramref name="oldParent"/>, so querying its children excludes this component.
	/// </remarks>
	protected virtual void onDetached(WorldInstance oldParent) { }

	/// <summary>
	/// Called when effects should be applied to <see cref="Instance.Parent"/>, which is
	/// guaranteed to be a <see cref="WorldInstance"/>.
	/// </summary>
	/// <remarks>
	/// Called again for the new parent after a move between world instances. Every call is
	/// eventually paired with exactly one <see cref="onDeactivated"/>.
	/// </remarks>
	protected virtual void onActivated() { }
	/// <summary>
	/// Called when effects previously applied by <see cref="onActivated"/> should be undone.
	/// </summary>
	/// <param name="target">The instance the effects were applied to. Use this instead of
	/// <see cref="Instance.Parent"/>, which may already point elsewhere.</param>
	protected virtual void onDeactivated(WorldInstance target) { }

	protected internal virtual void onSiblingComponentAdded(WorldInstanceComponentBase component) { }
	protected internal virtual void onSiblingComponentRemoving(WorldInstanceComponentBase component) { }

	protected WorldInstanceComponentBase() {
		this.AncestryChanged += onAncestryChanged;
	}
}
