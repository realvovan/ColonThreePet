using ColonThreePet.Core.Math;
using ColonThreePet.Logging;
using System.Windows;
using System.Windows.Media;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The class for in-world objects.
/// </summary>
public sealed class WorldInstance : Instance {
	// property field
	private Vector2d position = Vector2d.Zero;
	private Vector2d size = new Vector2d(100d, 100d);
	/// <summary>
	/// Determines the <see cref="ScaleTransform.ScaleX"/>
	/// property for <see cref="FrameworkElement.LayoutTransform"/>
	/// for all attached <see cref="RenderComponent"/>s.
	/// </summary>
	internal int layoutScaleX = 1;
	/// <summary>
	/// Determines the <see cref="ScaleTransform.ScaleY"/>
	/// property for <see cref="FrameworkElement.LayoutTransform"/>
	/// for all attached <see cref="RenderComponent"/>s.
	/// </summary>
	internal int layoutScaleY = 1;
	//

	/// <summary>
	/// Determines the position of an instance in the world
	/// </summary>
	public Vector2d Position {
		get => this.position;
		set {
			if (!this.canUpdateVectorProperty(this.position, value)) return;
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
			var newValue = clampToMinVector(value);
			if (!this.canUpdateVectorProperty(this.size, newValue)) return;
			this.size = newValue;
			this.notifyPropertyChange();
		}
	}

	/// <summary>Determines whether all attached <see cref="RenderComponent"/>s are mirrored on the X-axis</summary>
	public bool IsFlippedX {
		get => this.layoutScaleX == -1;
		set {
			verifyThread();
			int flip = value ? -1 : 1;
			if (this.layoutScaleX == flip) return;
			this.layoutScaleX = flip;
			this.notifyPropertyChange();
		}
	}

	/// <summary>Determines whether all attached <see cref="RenderComponent"/>s are mirrored on the Y-axis</summary>
	public bool IsFlippedY {
		get => this.layoutScaleY == -1;
		set {
			verifyThread();
			int flip = value ? -1 : 1;
			if (this.layoutScaleY == flip) return;
			this.layoutScaleY = flip;
			this.notifyPropertyChange();
		}
	}

	/// <summary>Mirrors all attached <see cref="RenderComponent"/>s on the provided axis</summary>
	public void Flip(Axes axis) {
		if (axis == Axes.XAxis) {
			this.layoutScaleX *= -1;
		} else {
			this.layoutScaleY *= -1;
		}
	}

	private bool canUpdateVectorProperty(Vector2d oldValue, Vector2d newValue) {
		verifyThread();
		if (this.IsDestroyed()) {
			Logger.Warning($"{this} is destroyed and cannot be modified.");
			return false;
		}
		return !oldValue.ApproxEquals(newValue);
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