namespace ColonThreePet.Core.Events;

public enum SoundStopReason {
	/// <summary>Stop() was called (this includes a Path change while the sound was playing or paused).</summary>
	Stopped,
	/// <summary>Playback reached the end of the sound.</summary>
	Finished
}

public sealed class SoundStoppedEventArgs(SoundStopReason reason) : EventArgs {
	public SoundStopReason Reason { get; } = reason;
}