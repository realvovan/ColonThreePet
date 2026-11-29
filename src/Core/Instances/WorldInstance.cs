using ColonThreePet.Core.Math;
using ColonThreePet.Logging;

namespace ColonThreePet.Core.Instances;

public sealed class WorldInstance : Instance {
	// property field
	private Vector2d position = Vector2d.Zero;
	private Vector2d size = new Vector2d(100d, 100d);
	//

	/// <summary>
	/// Determines the position of an instance in the world
	/// </summary>
	public Vector2d Position {
		get => this.position;
		set {
			verifyThread();
			if (this.IsDestroyed()) {
				Logger.Warning($"{this} is destroyed and cannot be modified.");
				return;
			}
			if (this.position.ApproxEquals(value)) return;
			this.position = value;
			this.notifyPropertyChange();
		}
	}
	/// <summary>
	/// Determines the dimetions of an instance (width, height)
	/// </summary>
	public Vector2d Size {
		get => this.size;
		set {
			verifyThread();
			if (this.IsDestroyed()) {
				Logger.Warning($"{this} is destroyed and cannot be modified.");
				return;
			}
			var newValue = clampToMinVector(value);
			if (this.size.ApproxEquals(newValue)) return;
			this.size = newValue;
			this.notifyPropertyChange();
		}
	}

	public WorldInstance() {
		this.ChildChanged += (_, args) => {
			if (args.Descendant is WorldInstanceComponentBase component) {
				if (args.TypeOfChange == Events.DescendantChangedArgs.ChangeType.Added) {
					foreach (var i in this.GetChildrenOfType<WorldInstanceComponentBase>()) {
						if (i != args.Descendant) component.onSiblingComponentAdded(component);
					}
				} else {
					foreach (var i in this.GetChildrenOfType<WorldInstanceComponentBase>()) {
						if (i != args.Descendant) component.onSiblingComponentRemoving(component);
					}
				}
			}
		};
	}

	private static Vector2d clampToMinVector(Vector2d x)
		=> new Vector2d(System.Math.Max(0.001, x.X), System.Math.Max(0.001, x.Y));
}