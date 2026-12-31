using System.Diagnostics;

namespace ColonThreePet.KittyPet.MathUtils;

public struct InlineStopwatch {
	private long startTime;

	public readonly double ElapsedSeconds => Stopwatch.GetElapsedTime(this.startTime).TotalSeconds;

	public readonly double ElapsedMilliseconds => Stopwatch.GetElapsedTime(this.startTime).TotalMilliseconds;

	public readonly TimeSpan Elapsed => Stopwatch.GetElapsedTime(this.startTime);

	public void Reset() => this.startTime = Stopwatch.GetTimestamp();

	public static InlineStopwatch StartNew() {
		return new InlineStopwatch {
			startTime = Stopwatch.GetTimestamp()
		};
	}
}