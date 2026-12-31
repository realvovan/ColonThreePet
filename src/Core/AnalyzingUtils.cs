using ColonThreePet.Core.Events;
using ColonThreePet.Core.Instances;
using ColonThreePet.Core.Interfaces;
using ColonThreePet.Logging;
using System.Text;

namespace ColonThreePet.Core;

public static class AnalyzingUtils {
	public static void PrintAncestryTree(Instance root) {
		StringBuilder sb = new StringBuilder($"{root}:\n");

		void processChildren(Instance root, int indentLevel = 0) {
			root.ForEachChild(c => {
				sb.AppendLine($"{new string(' ', indentLevel * 4)}{c}");
				processChildren(c, indentLevel + 1);
			});
		}

		processChildren(root);

		Logger.Debug(sb.ToString());
	}

	public static void PrintPendingJobs(LogLevel logLevel = LogLevel.Info) {
		var jobsInfo = Engine.GetService<RunService>().PendingJobs;
		Logger.Log(logLevel,
			$"Main thread:      pending {jobsInfo.PendingDeferQueueMainJobs} on the defer queue, {jobsInfo.PendingInvokationQueueMainJobs} on the invokation queue.");
		Logger.Log(logLevel, $"Rendering thread: pending {jobsInfo.PendingDeferQueueRenderJobs} on the defer queue.");
	}

	public static void PrintCallbackCount<TDelegate>(ISafeEvent<TDelegate> @event, LogLevel logLevel = LogLevel.Info)
		where TDelegate : Delegate
	{
		var safeEvent = (SafeEventBase<TDelegate>)@event;
		Logger.Log(logLevel, safeEvent.callbackCount.ToString());
	}
}