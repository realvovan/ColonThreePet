namespace ColonThreePet.Core.RunServiceUtils;

public readonly record struct PendingJobsInfo(
	int PendingDeferQueueMainJobs,
	int PendingInvokationQueueMainJobs,
	int PendingDeferQueueRenderJobs
);