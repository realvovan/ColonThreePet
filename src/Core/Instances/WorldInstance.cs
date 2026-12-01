using ColonThreePet.Core.Math;
using ColonThreePet.Logging;

namespace ColonThreePet.Core.Instances;

public sealed class WorldInstance : Instance {
	// property field
	private Vector2d position = Vector2d.Zero;
	private Vector2d size = new Vector2d(100d, 100d);
	//

	private RenderState prevRenderState, currRenderState;

	/// <summary>
	/// Determines the position of an instance in the world
	/// </summary>
	public Vector2d Position {
		get => this.position;
		set => this.MoveTo(value, teleport: true);
	}
	/// <summary>
	/// Determines the dimetions of an instance (width, height)
	/// </summary>
	public Vector2d Size {
		get => this.size;
		set => this.ResizeTo(value, teleport: true);
	}

	public void MoveTo(Vector2d position, bool teleport = false) {
		if (!this.canUpdateVectorProperty(this.position, position)) return;
		this.position = position;
		this.snapshopRenderState(teleport);
		this.notifyPropertyChange(nameof(Position));
	}

	public void ResizeTo(Vector2d size, bool teleport = false) {
		var newValue = clampToMinVector(size);
		if (!this.canUpdateVectorProperty(this.size, newValue)) return;
		this.size = newValue;
		this.snapshopRenderState(teleport: true);
		this.notifyPropertyChange(nameof(Size));
	}

	public RenderState GetInterpolatedState(double alpha) => RenderState.Lerp(
		this.prevRenderState, this.currRenderState, alpha
	);

	private bool canUpdateVectorProperty(Vector2d oldValue, Vector2d newValue) {
		verifyThread();
		if (this.IsDestroyed()) {
			Logger.Warning($"{this} is destroyed and cannot be modified.");
			return false;
		}
		return !oldValue.ApproxEquals(newValue);
	}

	private void snapshopRenderState(bool teleport = false) {
		var now = new RenderState(this.position, this.size);

		this.prevRenderState = teleport ? now : this.currRenderState;
		this.currRenderState = now;
	}

	public WorldInstance() {
		this.ChildChanged += (_, args) => {
			if (args.Descendant is WorldInstanceComponentBase component) {
				if (args.TypeOfChange == Events.DescendantChangedArgs.ChangeType.Added) {
					foreach (var i in this.GetChildrenOfType<WorldInstanceComponentBase>()) {
						if (i != args.Descendant) i.onSiblingComponentAdded(component);
					}
				} else {
					foreach (var i in this.GetChildrenOfType<WorldInstanceComponentBase>()) {
						if (i != args.Descendant) i.onSiblingComponentRemoving(component);
					}
				}
			}
		};
	}

	private static Vector2d clampToMinVector(Vector2d x)
		=> new Vector2d(System.Math.Max(0.001, x.X), System.Math.Max(0.001, x.Y));
}