using ColonThreePet.Core.Events;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Class that should be used for raising <see cref="Instance.DescendantsChanged"/> event.
/// </summary>
/// <remarks>
/// The dispatcher builds an ancestry chain before invoking events so reparenting inside a listener
/// doesn't leave old ancestors unnotified.
/// </remarks>
static class InstanceDescendatnsChangedDispatcher {
	private static readonly Queue<(Instance, DescendantChangedArgs)> pending = new();
	private static bool isDispatching = false;

	/// <summary>
	/// Enqueues all of the <paramref name="descendant"/>'s ancestors
	/// to be notified via <see cref="Instance.DescendantsChanged"/> event.
	/// </summary>
	/// <param name="descendant">Instance whose ancestors should be notified about a descendant being changed</param>
	/// <param name="changeType">Type of change that happened to <paramref name="descendant"/></param>
	public static void Enqueue(Instance descendant, DescendantChangedArgs.ChangeType changeType) {
		var args = new DescendantChangedArgs(descendant, changeType);
		for (Instance parent = descendant.Parent; parent is not null; parent = parent.Parent) {
			pending.Enqueue((parent, args));
		}
	}

	/// <summary>
	/// Raises <see cref="Instance.DescendantsChanged"/> event on all enqueued instances (ancestors).
	/// </summary>
	public static void Dispatch() {
		if (isDispatching) return;
		isDispatching = true;

		try {
			while (pending.Count > 0) {
				var (target, args) = pending.Dequeue();
				target.raiseDescendantChanged(target, args);
			}
		} finally {
			isDispatching = false;
		}
	}

	/// <summary>
	/// Enqueues all instances in the <paramref name="subtree"/> with a provided type of change
	/// and dispatches the event.
	/// </summary>
	/// <param name="subtree">
	/// The list of all descendants of an <see cref="Instance"/> (including that instance)
	/// whose ancestors are to be notified.
	/// </param>
	/// <param name="changeType">Type of changed that happened to the <paramref name="subtree"/></param>
	public static void DispatchBatch(IList<Instance> subtree, DescendantChangedArgs.ChangeType changeType) {
		foreach (var descendant in subtree)
			Enqueue(descendant, changeType);

		Dispatch();
	}
}