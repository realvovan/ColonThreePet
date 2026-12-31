using System.Runtime.CompilerServices;
using System.Windows;

namespace ColonThreePet.Core.Math;

public readonly struct Vector2d(double x, double y) {
	public static readonly Vector2d Zero = new(0, 0);

	public readonly double X = x;
	public readonly double Y = y;

	public override int GetHashCode() => HashCode.Combine(this.X, this.Y);
	public override bool Equals(object? obj) => obj is Vector2d other && this.X == other.X && this.Y == other.Y;
	public override string ToString() => $"[{this.X}, {this.Y}]";

	public bool ApproxEquals(Vector2d other, double eps = 1e-6) {
		return System.Math.Abs(this.X - other.X) < eps
			&& System.Math.Abs(this.Y - other.Y) < eps;
	}

	public Vector2d Lerp(Vector2d other, double alpha) {
		return new Vector2d(
			this.X + alpha * (other.X - this.X),
			this.Y + alpha * (other.Y - this.Y)
		);
	}

	internal Point toPoint() => new Point(this.X, this.Y);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2d operator +(Vector2d a, Vector2d b) => new(a.X + b.X, a.Y + b.Y);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2d operator -(Vector2d a, Vector2d b) => new(a.X - b.X, a.Y - b.Y);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2d operator *(Vector2d vec, double scalar) => new(vec.X * scalar, vec.Y * scalar);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Vector2d operator *(double scalar, Vector2d vec) => new(vec.X * scalar, vec.Y * scalar);
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Vector2d a, Vector2d b) => a.X == b.X && a.Y == b.Y;
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Vector2d a, Vector2d b) => !(a == b);
}