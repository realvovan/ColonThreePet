using ColonThreePet.Core.Events;
using ColonThreePet.Logging;
using System.Windows.Input;
using System.Windows.Media;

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

	/// <summary>Determins the mouse pointer icon when it hovers over the parent of this instance.</summary>
	public CursorIcons CursorIcon {
		get => this.cursorIcon;
		set {
			this.setPropertyAndNotify(ref this.cursorIcon, value);
			if (this.isActive) this.setCursorForRenderComponents(this.Parent?.GetChildrenOfType<RenderComponent>(), value);
		}
	}

	/// <summary>Fires when any mouse button is pressed over the parent <see cref="WorldInstance"/>.</summary>
	public event EventHandler<MouseButtonPressEventArgs>? MouseDown;
	/// <summary>Fires when any mouse button is released over the parent <see cref="WorldInstance"/>.</summary>
	public event EventHandler<MouseButtonPressEventArgs>? MouseUp;

	protected override bool shouldBeActive() {
		return this.isEnabled
			&& this.Parent is WorldInstance
			&& this.IsDescendantOf(Engine.Workspace)
			&& this.Parent.GetChildrenOfType<MouseDetectorComponent>().Count == 1;
	}

	protected override void onActivated() {
		var renderComponents = this.Parent.GetChildrenOfType<RenderComponent>();

		this.setCursorForRenderComponents(renderComponents, this.cursorIcon);
		this.setUpEventListenersForComponents(renderComponents);
	}

	protected override void onDeactivated(WorldInstance target) {
		var renderComponents = target.GetChildrenOfType<RenderComponent>();

		this.setCursorForRenderComponents(renderComponents, null);
		this.setUpEventListenersForComponents(renderComponents, unsub: true);
	}

	protected override void onAttached() {
		var siblings = this.Parent.GetChildrenOfType<MouseDetectorComponent>();
		if (siblings.Count > 1) {
			foreach (var sibling in siblings) {
				// just set it to false because there's more than one MouseDetectorComponent
				sibling.IsActive = false;
			}
		}
	}

	protected override void onDetached(WorldInstance oldParent) {
		var siblings = oldParent.GetChildrenOfType<MouseDetectorComponent>();
		if (siblings.Count == 1) {
			siblings[0].refreshActive();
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

		this.MouseDown = null;
		this.MouseUp = null;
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
					i.Drawable.MouseDown -= wpfMouseDownHandler;
					i.Drawable.MouseUp -= wpfMouseUpHandler;
				} else {
					i.Drawable.MouseDown += wpfMouseDownHandler;
					i.Drawable.MouseUp += wpfMouseUpHandler;
				}
			}
		});
	}

	/// <summary>
	/// The callback that gets bound to the wpf <see cref="System.Windows.UIElement.MouseDown"/> events.
	/// </summary>
	private void wpfMouseDownHandler(object sender, MouseButtonEventArgs args) {
		Engine.RunService.MainThreadContext.InvokeAsync(()
			=> this.MouseDown?.Invoke(this, MouseButtonPressEventArgs.fromWinMouseButtonArgs(args)));
	}

	/// <summary>
	/// The callback that gets bound to the wpf <see cref="System.Windows.UIElement.MouseUp"/> events.
	/// </summary>
	private void wpfMouseUpHandler(object sender, MouseButtonEventArgs args) {
		Engine.RunService.MainThreadContext.InvokeAsync(()
			=> this.MouseUp?.Invoke(this, MouseButtonPressEventArgs.fromWinMouseButtonArgs(args)));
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
