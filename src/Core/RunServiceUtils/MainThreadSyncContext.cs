namespace ColonThreePet.Core.RunServiceUtils;

sealed class MainThreadSyncContext : SynchronizationContext {
	public override void Post(SendOrPostCallback d, object? state) {
		Engine.RunService.MainThreadContext.InvokeAsync(() => d(state));
	}

	public override void Send(SendOrPostCallback d, object? state) {
		if (Current == this) d(state);
		else Engine.RunService.MainThreadContext.Invoke(() => d(state));
	}

	public override SynchronizationContext CreateCopy() => new MainThreadSyncContext();
}