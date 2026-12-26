using System.Runtime.CompilerServices;

namespace ColonThreePet.Core.Interfaces;

/// <summary>
/// Represents a thread that you may invoke actions on.
/// </summary>
public interface IThreadContext {
	/// <summary>
	/// Defers the execution of an <see cref="Action"/> to the next tick of the <see cref="Thread"/>, represented by this object.
	/// When a new call with the same <paramref name="owner"/> and <paramref name="key"/> within the same tick is made,
	/// any older calls with the same parameters are ignored.
	/// </summary>
	/// <param name="owner">
	///		Owner of the defer request. Different owners may have requests with the same <paramref name="key"/>.
	///		If this parameter is omitted, the owner is set to the <see cref="Thread"/> represented by this context object.
	/// </param>
	/// <param name="key">String key of the defer request</param>
	/// <param name="action">The action to be executed next tick</param>
	void Defer(object owner, string key, Action action);
	/// <inheritdoc cref="IThreadContext.Defer(object, string, Action)"/>
	void Defer(string key, Action action);
	/// <summary>
	/// Executes the specifed <see cref="Action"/> synchronously on the <see cref="Thread"/>, represented by this context object.
	/// </summary>
	/// <param name="action">Action to be invoked on the thread.</param>
	/// <param name="callerFilePath">Path to the file that called this method. This parameter is needed for logging and is passed automatically.</param>
	/// <param name="callerLineNumber">Line number that called this method. This parameter is needed for logging and is passed automatically.</param>
	void Invoke(
		Action action,
		[CallerFilePath] string? callerFilePath = null,
		[CallerLineNumber] int callerLineNumber = -1
	);
	/// <summary>
	/// Executes the specifed <see cref="Func{TResult}"/> synchronously on the <see cref="Thread"/>, represented by this context object.
	/// </summary>
	/// <returns>The value returned by <paramref name="action"/></returns>
	/// <param name="action">Func to be invoked on the thread.</param>
	/// <param name="callerFilePath">Path to the file that called this method. This parameter is needed for logging and is passed automatically.</param>
	/// <param name="callerLineNumber">Line number that called this method. This parameter is needed for logging and is passed automatically.</param>
	T Invoke<T>(
		Func<T> action,
		[CallerFilePath] string? callerFilePath = null,
		[CallerLineNumber] int callerLineNumber = -1);
	/// <summary>
	/// Executes the specifed <see cref="Action"/> asynchronously on the <see cref="Thread"/>, represented by this context object.
	/// </summary>
	void InvokeAsync(Action action);
	/// <summary>
	/// Executes the specified <see cref="Func{TResult}"/> asynchronously on the <see cref="Thread"/>, represented by this context object
	/// and returns a <see cref="Task{TResult}"/> which can be awaited.
	/// </summary>
	Task<T> InvokeAsync<T>(Func<T> action);
}