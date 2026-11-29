using ColonThreePet.Core.Math;
using ColonThreePet.Logging;
using static System.Math;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// When parented to <see cref="WorldInstance"/>, allows its parent to be affected by gravity, experience collisions,
/// and other physical properties
/// </summary>
public sealed class PhysicsComponent : WorldInstanceComponentBase {
	// property fields
	private bool canCollide = true, isAnchored = false, affectedByGravity = true;
	private double bounciness = 0d, friction = 0.5, standingOverlap;
	private PhysicsComponent? standingOnFrontBuffer, standingOnBackBuffer;
	private double vx, vy;

	/// <summary>Determines whether this <see cref="PhysicsComponent"/> may collide with other <see cref="PhysicsComponent"/></summary>
	public bool CanCollide {
		get => this.canCollide;
		set => this.setPropertyAndNotify(ref this.canCollide, value);
	}

	/// <summary>Determines whether this <see cref="PhysicsComponent"/> is immovable by physics</summary>
	public bool IsAnchored {
		get => this.isAnchored;
		set => this.setPropertyAndNotify(ref this.isAnchored, value);
	}

	/// <summary>
	/// Determines whether this <see cref="PhysicsComponent"/> is pulled down by gravity.
	/// If set to <c>false</c>, it is still affected by the <see cref="Velocity"/> property and air drag.
	/// </summary>
	public bool IsAffectedByGravity {
		get => this.affectedByGravity;
		set => this.setPropertyAndNotify(ref this.affectedByGravity, value);
	}

	/// <summary>
	/// Determines how bouncy this <see cref="PhysicsComponent"/> is when it collides with anotehr one.
	/// The greater it is the more bouncy it is. 0 = min, 1 = max.
	/// </summary>
	public double Bounciness {
		get => this.bounciness;
		set => this.setPropertyAndNotify(ref this.bounciness, value);
	}

	/// <summary>
	/// Friction coefficient. 0 = no friction.
	/// </summary>
	public double Friction {
		get => this.friction;
		set => this.setPropertyAndNotify(ref this.friction, value);
	}

	/// <summary>
	/// The object this one is resting on top of (null when in the air).
	/// </summary>
	public PhysicsComponent? StandingOn {
		get => this.standingOnFrontBuffer;
		set => this.setPropertyAndNotify(ref this.standingOnFrontBuffer, value);
	}

	public Vector2d Velocity {
		get => new Vector2d(this.vx, this.vy);
		set {
			if (this.vx == value.X && this.vy == value.Y) return;
			this.vx = value.X;
			this.vy = value.Y;
			this.notifyPropertyChange();
		}
	}

	/// <summary>
	/// Updates the <see cref="WorldInstanceComponentBase.IsActive"/> property
	/// and sets it to <c>true</c> if this component is enabled, parented to a <see cref="WorldInstance"/>,
	/// is an ancestor to the <see cref="Workspace"/> and is the only <see cref="PhysicsComponent"/> among its siblings.
	/// </summary>
	protected override void updateIsActive() {
		this.IsActive =
			this.isEnabled
			&& this.Parent is WorldInstance
			&& this.IsAncestorOf(Engine.Workspace)
			&& this.Parent.GetChildrenOfType<PhysicsComponent>().Count == 1;
	}

	private void step(double h) {
		var parent = (WorldInstance)this.Parent;

		double oldVx = this.vx, oldVy = this.vy;
		if (this.affectedByGravity) this.vy += Engine.Workspace.Gravity * h;
		double damp = Exp(-Engine.Workspace.AirDrag * h);
		this.vx *= damp;
		this.vy *= damp;

		var position = new Vector2d(parent.Position.X + this.vx * h, parent.Position.Y);
		if (this.canCollide) this.resolve(ref position, horizontal: true, h);

		position = new Vector2d(position.X, position.Y + this.vy * h);
		if (this.canCollide) this.resolve(ref position, horizontal: false, h);

		//Logger.Debug($"{parent.Position} and {position} = {parent.Position == position}");
		parent.Position = position;

		if (this.vx != oldVx || this.vy != oldVy)
			this.notifyPropertyChange(nameof(this.Velocity));

		this.StandingOn = this.standingOnBackBuffer;
	}

	private void resolve(ref Vector2d position, bool horizontal, double h) {
		var a = (WorldInstance)this.Parent;
		foreach (var other in Engine.Workspace.PhysicsComponentsIndex) {
			if (other == this || !other.isActive || !other.canCollide) continue;
			var b = (WorldInstance)other.Parent;
			double ax = position.X, ay = position.Y, aw = a.Size.X, ah = a.Size.Y;
			double bx = b.Position.X, by = b.Position.Y, bw = b.Size.X, bh = b.Size.Y;

			double overlapX = Min(ax + aw, bx + bw) - Max(ax, bx);
			double overlapY = Min(ay + ah, by + bh) - Max(ay, by);
			if (overlapX <= 0 || overlapY <= 0) continue; // touching is not colliding

			if (horizontal) {
				// normal points from the other object towards us
				double n = (ax + aw / 2) < (bx + bw / 2) ? -1 : 1;
				position = new Vector2d(ax + n * overlapX, ay);
				this.respond(other, n, horizontal, supportWidth: overlapY, h);
			} else {
				double n = (ay + ah / 2) < (by + bh / 2) ? -1 : 1; // -1 = we are above
				position = new Vector2d(ax, ay + n * overlapY);
				this.respond(other, n, horizontal, supportWidth: overlapX, h);
			}
		}
	}

	private void respond(PhysicsComponent other, double n, bool horizontal, double supportWidth, double h) {
		// Velocity components along (vn) and across (vt) the collision normal.
		double vn = horizontal ? this.vx : this.vy;
		double vt = horizontal ? this.vy : this.vx;
		double ovn = 0, ovt = 0;
		if (!other.isAnchored) {
			ovn = horizontal ? other.vx : other.vy;
			ovt = horizontal ? other.vy : other.vx;
		}

		// Closing speed (negative = approaching along the normal).
		double rel = (vn - ovn) * n;
		if (rel >= 0) return; // already separating

		// Inverse masses: all objects have equal mass, anchored ones are immovable.
		double invA = 1.0;
		double invB = other.isAnchored ? 0.0 : 1.0;

		// Bounce
		double e = Max(this.Bounciness, other.Bounciness);
		double gravityPerStep = horizontal ? 0 : Abs(Engine.Workspace.Gravity) * h;
		if (-rel < Engine.Workspace.BounceThreshold + gravityPerStep) e = 0;

		double j = -(1 + e) * rel / (invA + invB); // normal impulse magnitude
		vn += j * invA * n;
		ovn -= j * invB * n;

		// Friction (Coulomb): tangential impulse limited to mu * normal impulse
		double mu = Sqrt(Max(0, Friction) * Max(0, other.Friction));
		double relT = vt - ovt;
		if (relT != 0) {
			double jt = Min(Abs(relT) / (invA + invB), mu * j);
			double dir = Sign(relT);
			vt -= dir * jt * invA;
			ovt += dir * jt * invB;
		}

		// Write back
		if (horizontal) {
			this.vx = vn;
			this.vy = vt;
		} else {
			this.vy = vn;
			this.vx = vt;
		}

		if (!other.isAnchored) {
			other.Velocity = horizontal ? new Vector2d(ovn, ovt) : new Vector2d(ovt, ovn);
		}

		if (!horizontal && n < 0 && supportWidth > this.standingOverlap) {
			this.standingOnBackBuffer = other;
			this.standingOverlap = supportWidth;
		}
	}

	protected override void onAttached() {
		var siblings = this.Parent.GetChildrenOfType<PhysicsComponent>();
		if (siblings.Count > 1) {
			foreach (var sibling in siblings) {
				// just set it to false because there's more than one PhysicsComponent
				sibling.IsActive = false;
			}
		}
	}

	protected override void onDetached(WorldInstance oldParent) {
		var siblings = oldParent.GetChildrenOfType<PhysicsComponent>();
		if (siblings.Count == 1) {
			siblings[0].updateIsActive();
		}
	}

	internal static void stepWorld(double dt, double maxSubstep = 1d / 120d) {
		if (dt <= 0) return;
		var list = Engine.Workspace.PhysicsComponentsIndex;
		
		for (int i = 0; i < list.Count; i++) {
			list[i].standingOnBackBuffer = null;
			list[i].standingOverlap = 0d;
		}

		int steps = Max(1, (int)Ceiling(dt / maxSubstep));
		double h = dt / steps;

		for (int s = 0; s < steps; s++) {
			foreach (var pc in list) {
				if (pc.isActive && !pc.isAnchored)
					pc.step(h);
			}
		}
	}
}