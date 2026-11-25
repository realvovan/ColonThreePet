using System.IO;

namespace ColonThreePet.Logging;

static class CrashHandler {
	private static byte handling;

	public static void Install() {
		AppDomain.CurrentDomain.UnhandledException += (_, args) => {
			Handle(args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString()),
				"AppDomain.UnhandledException");
		};

		TaskScheduler.UnobservedTaskException += (_, args) => {
			args.SetObserved();
			Handle(args.Exception, "TaskScheduler.UnobservedTaskException");
		};
	}

	public static void Handle(Exception e, string source) {
		if (Interlocked.Exchange(ref handling, 1) == 1) {
			// only handle the first crash, other threads wait until the process dies
			Thread.Sleep(Timeout.Infinite);
			return;
		}

		try { Logger.Error($"FATAL unhandled exception ({source})", e); } catch { }

		try {
			string dir = Path.Combine(
				string.IsNullOrEmpty(Logger.LogDirectory)
					? Path.Combine(AppContext.BaseDirectory, "logs")
					: Logger.LogDirectory,
				"crashes"
			);
			Directory.CreateDirectory(dir);

			string path = Path.Combine(dir, $"crash_{DateTime.Now:yyyyMMdd_HHmmss_fff}.log");
			File.WriteAllText(
				path,
				$"Time:   {DateTime.Now:O}{Environment.NewLine}" +
				$"Source: {source}{Environment.NewLine}" +
				$"OS:     {Environment.OSVersion}{Environment.NewLine}" +
				$"Runtime:{Environment.Version}{Environment.NewLine}{Environment.NewLine}" +
				e
			);
		} catch { /* bro your crash handler lwk crashed, nothing else to do bro */ }

		Logger.shutdown();
		Environment.Exit(1);
	}
}