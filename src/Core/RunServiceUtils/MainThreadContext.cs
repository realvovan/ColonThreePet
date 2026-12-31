using System.Collections.Concurrent;
using ColonThreePet.Core.Interfaces;
using ColonThreePet.Core.Instances;
using ColonThreePet.Logging;
using System.Runtime.CompilerServices;
using System.IO;

namespace ColonThreePet.Core.RunServiceUtils;

/// <summary>
/// Represents the main <see cref="Thread"/> of the application.
/// This thread owns all the <see cref="Instance"/>s inside the parent-child model
/// and runs the physics loop.
/// Any changes to the Instances must be invoked on this thread.
/// </summary>
sealed class MainThreadContext : IThreadContext {
	private readonly ConcurrentDictionary<(object, string), Action> onPhysicsActionsQueue = new();
	private readonly ConcurrentQueue<Action> invokationQueue = new();

	/// <summary>
	/// Gets the number of pending jobs in the defer and invokation queues. This exists for debugging purposes.
	/// </summary>
	internal (int deferCount, int invokationQueueCount) jobCounts => (this.onPhysicsActionsQueue.Count, this.invokationQueue.Count);

	public void Defer(object owner, string key, Action action) {
		this.onPhysicsActionsQueue[(owner, key)] = action;
	}

	public void Defer(string key, Action action) {
		this.onPhysicsActionsQueue[(this, key)] = action;
	}

	public void Invoke(
		Action action,
		[CallerFilePath] string? callerFilePath = null,
		[CallerLineNumber] int callerLineNumber = -1
	) {
		if (isMainThread()) {
			action();
			return;
		}

		Logger.Info(
			$"[{Path.GetFileName(callerFilePath)}:{callerLineNumber}] is invoking action on main thread. Note this blocks the calling thread until main thread responds."
		);
		var tcs = new TaskCompletionSource();
		this.invokationQueue.Enqueue(() => {
			try {
				action();
				tcs.SetResult();
			} catch (Exception ex) {
				tcs.SetException(ex);
			}
		});
		tcs.Task.GetAwaiter().GetResult();
	}

	public T Invoke<T>(
		Func<T> action,
		[CallerFilePath] string? callerFilePath = null,
		[CallerLineNumber] int callerLineNumber = -1
	) {
		if (isMainThread()) return action();

		Logger.Info(
			$"[{Path.GetFileName(callerFilePath)}:{callerLineNumber}] is invoking action on main thread. Note this blocks the calling thread until main thread responds."
		);
		var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		this.invokationQueue.Enqueue(() => {
			try {
				tcs.SetResult(action());
			} catch (Exception ex) {
				tcs.SetException(ex);
			}
		});
		return tcs.Task.GetAwaiter().GetResult();
	}

	public void InvokeAsync(Action action) {
		this.invokationQueue.Enqueue(action);
	}

	public Task<T> InvokeAsync<T>(Func<T> action) {
		if (isMainThread()) {
			try {
				return Task.FromResult(action());
			} catch (Exception e) {
				return Task.FromException<T>(e);
			}
		}

		var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		this.invokationQueue.Enqueue(() => {
			try {
				tcs.SetResult(action());
			} catch (Exception e) {
				tcs.SetException(e);
			}
		});
		return tcs.Task;
	}

	/// <summary>
	/// Invokes all the <see cref="Action"/>s inside the defer queue made by any of the <c>Defer()</c> methods and clears the queue
	/// </summary>
	public void FlushRenderActionsQueue() {
		foreach (var i in this.onPhysicsActionsQueue) {
			i.Value.Invoke();
		}
		this.onPhysicsActionsQueue.Clear();
	}

	/// <summary>
	/// Invokes all the <see cref="Action"/>s in the invokation list made by any of the <c>Invoke()</c> methods and clears the list.
	/// </summary>
	public void ProcessInvokationQueue() {
		while (this.invokationQueue.TryDequeue(out var action)) {
			action();
		}
	}

	private static bool isMainThread() => Engine.Instance.isMainThread(Environment.CurrentManagedThreadId);
}
