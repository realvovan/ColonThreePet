using ColonThreePet.Core.Events;
using ColonThreePet.Logging;
using System.Windows.Input;

namespace ColonThreePet.Core.Instances;

public enum CursorIcons {
	None, No, Arrow, Hand, ArrowWait, Cross, Help,
	IBeam, Pen, ScrollAll, ScrollE, ScrollN, ScrollNE,
	ScrollNS, ScrollNW, ScrollS, ScrollSE, ScrollSW, ScrollW,
	ScrollWE, SizeAll, SizeNESW, SizeNS, SizeNWSE, SizeWE, UpArrow, Wait, Unspecified
}

/// <summary>
/// Component that provides mouse related actions to its parent
/// </summary>
public sealed class MouseDetectorComponent : WorldInstanceComponentBase {
	// propery fields
	private CursorIcons cursorIcon = CursorIcons.Unspecified;
	//

	private bool isAttached = false;

	/// <summary>Determins the mouse pointer icon when it hovers over the parent of this instance.</summary>
	public CursorIcons CursorIcon {
		get => this.cursorIcon;
		set {
			this.setPropertyAndNotify(ref this.cursorIcon, value);
			if (this.isActive) this.setCursorForRenderComponents(this.Parent?.GetChildrenOfType<RenderComponent>(), value);
		}
	}

	/// <summary>
	/// Fires when the parent <see cref="WorldInstance"/> is either clicked on or the click is released.
	/// The click state is passed in the <see cref="MouseButtonPressEventArgs"/>.
	/// </summary>
	public event EventHandler<MouseButtonPressEventArgs>? MouseEvent;

	protected override void updateIsActive() {
		bool old = this.isActive;

		this.IsActive =
			this.isEnabled
			&& this.Parent is WorldInstance
			&& this.IsAncestorOf(Engine.Workspace)
			&& this.Parent.GetChildrenOfType<MouseDetectorComponent>().Count == 1;

		if (this.isActive == old) return;
		var list = this.Parent?.GetChildrenOfType<RenderComponent>();
		this.setCursorForRenderComponents(list, this.isActive ? this.cursorIcon : null);
		this.setUpEventListenersForComponents(list, unsub: !this.isActive);
		this.isAttached = this.isActive;
	}

	protected override void onAttached() {
		if (this.isAttached) return;
		this.isAttached = true;
		var siblings = this.Parent.GetChildrenOfType<MouseDetectorComponent>();
		if (siblings.Count > 1) {
			// if this is attached and theres more than 1 sibling mouse components,
			// they are all disabled and mouse events are unsubbed from the render components
			var list = this.Parent.GetChildrenOfType<RenderComponent>();
			this.setCursorForRenderComponents(list, null);
			this.setUpEventListenersForComponents(list, unsub: true);
			foreach (var sibling in siblings) {
				// just set it to false because there's more than one MouseDetectorComponent
				sibling.IsActive = false;
			}
		} else if (this.isActive) {
			// if this is attached and it's the only sibling mouse component
			// and it's active, then set up events and mouse cursor for the render components
			var list = this.Parent.GetChildrenOfType<RenderComponent>();
			this.setCursorForRenderComponents(list, this.cursorIcon);
			this.setUpEventListenersForComponents(list);
		}
	}

	protected override void onDetached(WorldInstance oldParent) {
		this.isAttached = false;
		var oldSiblings = oldParent.GetChildrenOfType<MouseDetectorComponent>();
		if (oldSiblings.Count == 1) {
			// if this is detached and there's one mouse component left in the old parent,
			// then try enabling it (which also sets events)
			oldSiblings[0].updateIsActive();
		} else if (oldSiblings.Count == 0) {
			// if this is detached and there's no mouse components left in the old parent,
			// then unsubscribe events
			var renderComponents = oldParent.GetChildrenOfType<RenderComponent>();
			this.setCursorForRenderComponents(renderComponents, null);
			this.setUpEventListenersForComponents(renderComponents, unsub: true);
		}
	}

	protected internal override void onSiblingComponentAdded(WorldInstanceComponentBase sibling) {
		if (sibling is not RenderComponent rc || !this.isActive) return;
		// if a render component is added to the parent and this is active,
		// then set up the events and mouse cursor
		IList<RenderComponent> list = [rc];
		this.setCursorForRenderComponents(list, this.cursorIcon);
		this.setUpEventListenersForComponents(list);
	}

	protected internal override void onSiblingComponentRemoving(WorldInstanceComponentBase sibling) {
		if (sibling is not RenderComponent rc || !this.isActive) return;
		// if a render component is removed to the parent and this is active,
		// then un-set up the events and mouse cursor
		IList<RenderComponent> list = [rc];
		this.setCursorForRenderComponents(list, null);
		this.setUpEventListenersForComponents(list, unsub: true);
	}

	public override void Destroy() {
		base.Destroy();

		this.MouseEvent = null;
	}

	private void setCursorForRenderComponents(IList<RenderComponent>? components, CursorIcons? cursor) {
		if (components is null) return;
		Engine.GetService<RunService>().RenderThreadContext.InvokeAsync(() => {
			Cursor? toAssign = cursor is null ? null : getCursor(cursor.Value);
			foreach (var i in components) {
				i.Drawable.Cursor = toAssign;
			}
		});
	}

	private void setUpEventListenersForComponents(IList<RenderComponent>? components, bool unsub = false) {
		if (components is null) return;
		Engine.GetService<RunService>().RenderThreadContext.InvokeAsync(() => {
			foreach (var i in components) {
				if (unsub) {
					i.Drawable.MouseDown -= wpfMouseButtonEventHandler;
					i.Drawable.MouseUp -= wpfMouseButtonEventHandler;
				} else {
					i.Drawable.MouseUp += wpfMouseButtonEventHandler;
					i.Drawable.MouseDown += wpfMouseButtonEventHandler;
				}
			}
		});
	}

	/// <summary>
	/// The callback that gets binded to the wpf <see cref="System.Windows.UIElement.MouseDown"/>
	/// and <see cref="System.Windows.UIElement.MouseUp"/> events.
	/// </summary>
	private void wpfMouseButtonEventHandler(object sender, MouseButtonEventArgs args) {
		Engine.GetService<RunService>().MainThreadContext.InvokeAsync(()
			=> this.MouseEvent?.Invoke(this, MouseButtonPressEventArgs.fromWinMouseButtonArgs(args)));
	}

	private static Cursor? getCursor(CursorIcons icon) {
		return icon switch {
			CursorIcons.None => Cursors.None,
			CursorIcons.No => Cursors.No,
			CursorIcons.Arrow => Cursors.Arrow,
			CursorIcons.Hand => Cursors.Hand,
			CursorIcons.ArrowWait => Cursors.AppStarting,
			CursorIcons.Cross => Cursors.Cross,
			CursorIcons.Help => Cursors.Help,
			CursorIcons.IBeam => Cursors.IBeam,
			CursorIcons.Pen => Cursors.Pen,
			CursorIcons.ScrollAll => Cursors.ScrollAll,
			CursorIcons.ScrollE => Cursors.ScrollE,
			CursorIcons.ScrollN => Cursors.ScrollN,
			CursorIcons.ScrollNE => Cursors.ScrollNE,
			CursorIcons.ScrollNS => Cursors.ScrollNS,
			CursorIcons.ScrollNW => Cursors.ScrollNW,
			CursorIcons.ScrollS => Cursors.ScrollS,
			CursorIcons.ScrollSE => Cursors.ScrollSE,
			CursorIcons.ScrollSW => Cursors.ScrollSW,
			CursorIcons.ScrollW => Cursors.ScrollW,
			CursorIcons.ScrollWE => Cursors.ScrollWE,
			CursorIcons.SizeAll => Cursors.SizeAll,
			CursorIcons.SizeNESW => Cursors.SizeNESW,
			CursorIcons.SizeNS => Cursors.SizeNS,
			CursorIcons.SizeNWSE => Cursors.SizeNWSE,
			CursorIcons.SizeWE => Cursors.SizeWE,
			CursorIcons.UpArrow => Cursors.UpArrow,
			CursorIcons.Wait => Cursors.Wait,
			CursorIcons.Unspecified => null,

			_ => null
		};
	}
}