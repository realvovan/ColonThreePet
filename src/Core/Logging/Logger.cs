using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Channels;

namespace ColonThreePet.Logging;

public enum LogLevel { Debug, Info, Warning, Error }

public static partial class Logger {
	private readonly record struct Entry(
		DateTime UtcTime,
		LogLevel Level,
		string Message
	);

	private const int FILE_BUFFER_BYTES = 64 * 1024;
	private const int QUEUE_CAPACITY = 4096;
	private const int FLUSH_INTERVALS_MS = 1000;

	private static readonly string[] levelNames = [
		"  DEBUG  ",
		"  INFO   ",
		" WARNING ",
		"  ERROR  "
	];
	private static readonly object initLog = new();

	private static Channel<Entry>? channel;
	private static Thread? thread;
	private static uint dropped;

	/// <summary>Path to the folder with the latest log file and crash files.</summary>
	public static string LogDirectory { get; private set; } = "";
	/// <summary>Logs with a level below this will not be shown or saved to a file.</summary>
	public static LogLevel MinimumLevel { get; set; } = LogLevel.Debug;
	/// <summary>
	/// Determines whether the logger will write to a file or only to the console.
	/// Crashes are always written to a file regardless of this property.
	/// </summary>
	public static bool WriteToFile { get; set; } = true;

	/// <summary>
	/// Begins listening to logs.
	/// </summary>
	/// <param name="directory">
	///		Path to where the logs are saved. If left empty,
	///		logs are saved to AppBaseDirectory/logs/
	/// </param>
	internal static void init(string? directory = null) {
		lock (initLog) {
			if (channel is not null) return;

			LogDirectory = directory ?? Path.Combine(AppContext.BaseDirectory, "logs");
			Directory.CreateDirectory(LogDirectory);

			var stream = new FileStream(
				Path.Combine(LogDirectory, "latest.log"),
				FileMode.Create, FileAccess.Write, FileShare.Read
			);
			var writer = new StreamWriter(stream, new UTF8Encoding(false), FILE_BUFFER_BYTES);

			channel = Channel.CreateBounded<Entry>(new BoundedChannelOptions(QUEUE_CAPACITY) {
				FullMode = BoundedChannelFullMode.DropWrite,
				SingleReader = true,
				SingleWriter = true
			}, _ => Interlocked.Increment(ref dropped));

			thread = new Thread(() => {
				writerLoop(
					channel.Reader,
					writer,
					new Timer(_ => flushFile(writer), null, FLUSH_INTERVALS_MS, FLUSH_INTERVALS_MS)
				);
			}) {
				IsBackground = true,
				Name = "Logger"
			};
			thread.Start();
		}

		AppDomain.CurrentDomain.ProcessExit += (_, _) => shutdown();
		Info("Logger initialized.");
	}

	/// <summary> Logs a <paramref name="message"/> at <see cref="LogLevel.Debug"/></summary>
	[Conditional("DEBUG")]
	public static void Debug(string message) => Log(LogLevel.Debug, message);
	/// <summary> Logs a <paramref name="message"/> at <see cref="LogLevel.Info"/></summary>
	public static void Info(string message) => Log(LogLevel.Info, message);
	/// <summary> Logs a <paramref name="message"/> at <see cref="LogLevel.Warning"/></summary>
	public static void Warning(string message) => Log(LogLevel.Warning, message);
	/// <summary> Logs a <paramref name="message"/> at <see cref="LogLevel.Error"/></summary>
	public static void Error(string message) => Log(LogLevel.Error, message);
	/// <summary> Logs a <paramref name="message"/> and an <see cref="Exception"/> at <see cref="LogLevel.Error"/></summary>
	public static void Error(string message, Exception ex) => Log(LogLevel.Error, message + Environment.NewLine + ex.ToString());
	/// <summary>Logs a <paramref name="message"/> at a provided <see cref="LogLevel"/></summary>
	public static void Log(LogLevel level, string message) {
		if (level < MinimumLevel) return;
		channel!.Writer.TryWrite(new Entry(DateTime.UtcNow, level, message));
	}

	/// <summary>
	/// Stops listening to new messages, attempts to flush the message buffer and joins the logging thread.
	/// </summary>
	internal static void shutdown() {
		Info("Logger closed.");
		channel?.Writer.TryComplete();
		thread?.Join(2000);
	}

	/// <summary>
	/// Continuously waits for the <paramref name="reader"/> to receive new logs
	/// which writes it to a <see cref="StreamWriter"/> buffer until <see cref="shutdown"/> is called.
	/// </summary>
	/// <param name="reader">Reader associated with a <see cref="Channel"/> that holds pending logs.</param>
	/// <param name="writer">
	///		Log buffer which, when flushed with <see cref="flushFile(StreamWriter)"/>, writes logs to an associated <see cref="FileStream"/>.
	///	</param>
	/// <param name="flushTimer">Timer which calls <see cref="flushFile(StreamWriter)"/> at a specified period.</param>
	private static void writerLoop(ChannelReader<Entry> reader, StreamWriter writer, Timer flushTimer) {
		try {
			while (reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult()) {
				while (reader.TryRead(out var entry)) {
					process(writer, entry);
				}
				uint droppedAmount = Interlocked.Exchange(ref dropped, 0);
				if (droppedAmount > 0)
					process(writer, new Entry(
						DateTime.UtcNow,
						LogLevel.Warning,
						$"Log queue full, {droppedAmount} message(s) dropped."
					));
			}
		} catch { } finally {
			flushTimer.Dispose();
			try { writer.Flush(); } catch { }
			try { writer.Dispose(); } catch { } // also closes the file stream
		}
	}

	/// <summary>
	/// Prints a provided <see cref="Entry"/> to the console if the build is in DEBUG
	/// and writes it to a provided <see cref="StreamWriter"/> buffer.
	/// </summary>
	private static void process(StreamWriter writer, Entry e) {
#if DEBUG
		writeToConsole(e.Level, e.Message);
#endif
		if (!WriteToFile) return;
		try { writer.WriteLine(
				$"[{e.UtcTime.ToLocalTime():yyyy-MM-dd HH:mm:ss.fff}] [{levelNames[(int)e.Level]}] {e.Message}"
			); } catch { }
	}

	private static void flushFile(StreamWriter writer) {
		try { writer.Flush(); } catch { }
	}

#if DEBUG
	private static void writeToConsole(LogLevel level, string message) {
		try {
			var previous = Console.ForegroundColor;
			Console.ForegroundColor = level switch {
				LogLevel.Debug => ConsoleColor.Magenta,
				LogLevel.Info => ConsoleColor.White,
				LogLevel.Warning => ConsoleColor.Yellow,
				LogLevel.Error => ConsoleColor.Red,
				_ => ConsoleColor.White
			};
			Console.WriteLine($"[{levelNames[(int)level]}] {message}");
			Console.ForegroundColor = previous;
		} catch { }
	}
#endif
}