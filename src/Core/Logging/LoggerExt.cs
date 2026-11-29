using System.Text;

namespace ColonThreePet.Logging;

public static partial class Logger {
	// debug
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(byte message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(short message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(int message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(float message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(double message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(decimal message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(long message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(bool message) => Debug(message.ToString());
	/// <inheritdoc cref="Debug(string)"/>
	public static void Debug(object? message) => Debug(message?.ToString() ?? "NULL");
	/// <summary>Logs every provided argument at <see cref="LogLevel.Debug"/>.</summary>
	public static void Debug(params object[] args) {
		var sb = new StringBuilder();
		foreach (var i in args) {
			sb.Append($"{i} ");
		}
		Debug(sb.ToString());
	}

	// info
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(byte message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(short message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(int message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(float message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(double message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(decimal message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(long message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(bool message) => Info(message.ToString());
	/// <inheritdoc cref="Info(string)"/>
	public static void Info(object? message) => Info(message?.ToString() ?? "NULL");
	/// <summary>Logs every provided argument at <see cref="LogLevel.Info"/>.</summary>
	public static void Info(params object[] args) {
		var sb = new StringBuilder();
		foreach (var i in args) {
			sb.Append($"{i} ");
		}
		Info(sb.ToString());
	}

	// warning
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(byte message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(short message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(int message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(float message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(double message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(decimal message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(long message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(bool message) => Warning(message.ToString());
	/// <inheritdoc cref="Warning(string)"/>
	public static void Warning(object? message) => Warning(message?.ToString() ?? "NULL");
	/// <summary>Logs every provided argument at <see cref="LogLevel.Warning"/>.</summary>
	public static void Warning(params object[] args) {
		var sb = new StringBuilder();
		foreach (var i in args) {
			sb.Append($"{i} ");
		}
		Warning(sb.ToString());
	}

	// error
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(byte message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(short message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(int message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(float message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(double message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(decimal message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(long message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(bool message) => Error(message.ToString());
	/// <inheritdoc cref="Error(string)"/>
	public static void Error(object? message) => Error(message?.ToString() ?? "NULL");
	/// <summary>Logs every provided argument at <see cref="LogLevel.Error"/>.</summary>
	public static void Error(params object[] args) {
		var sb = new StringBuilder();
		foreach (var i in args) {
			sb.Append($"{i} ");
		}
		Error(sb.ToString());
	}
}