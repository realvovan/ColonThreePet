using ColonThreePet.Core.Interfaces;
using ColonThreePet.Core.Events;
using System.Runtime.CompilerServices;
using ColonThreePet.Core.Exceptions;
using ColonThreePet.Logging;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The base class for all classes in the parent-child hiararchy.
/// </summary>
public abstract class Instance {
	// property fields
	private Instance? parent;
	private string name;
	//

	private bool isDestroyed = false;
	/// key: Instance.Name, value: bucket of instances
	private Dictionary<string,List<Instance>> children = new();

	/// <summary>
	/// Fires whenever any property gets assigned a new value.
	/// The name of the changed property is provided in <see cref="PropertyChangedEventArgs.PropertyName"/>
	/// </summary>
	public event EventHandler<PropertyChangedEventArgs>? PropertyChanged;
	/// <summary>
	/// Fires after a descendant is either added or is about to be removed.
	/// </summary>
	public event EventHandler<DescendantChangedArgs>? DescendantsChanged;
	/// <summary>
	/// Fires when the <see cref="Instance.Parent"/> property of this object or any of its ancestors is changed.
	/// </summary>
	public event EventHandler<AncestryChangedArgs> AncestryChanged = static (sender,args) => {
		//recursively propagate the event to all descendants
		if (sender is Instance instance) {
			instance.ForEachChild(c => {
				c.AncestryChanged.Invoke(c, args);
			});
		}
	};
/// <summary>
/// Fires after a direct child is either added or is about to be removed.
/// </summary>
public event EventHandler<DescendantChangedArgs>? ChildChanged;

	public Instance this[string name] {
		get {
			if (this.children.TryGetValue(name, out var bucket) && bucket.Count != 0) {
				return bucket[0];
			}
			throw new KeyNotFoundException($"No child instance with name '{name}' found.");
		}
	}

	/// <summary>
	/// Determines the hierarchical parent of the <see cref="Instance"/>.
	/// </summary>
	public Instance Parent {
		get => this.parent!;
		set {
			if (this.isDestroyed) {
				Logger.Warning($"{this} is destroyed and cannot be parented.");
				return;
			}
			if (this.isParentLocked) {
				Logger.Warning($"Cannot change parent of {this} because it is locked. Current parent is {this.parent}");
				return;
			}
			if (parent is EngineInstance) {
				Logger.Warning($"Parent cannot be the engine instance. Current parent is {this.parent}");
				return;
			}
			if (value is not null && this is IValidatesParent validator && !validator.isValidParent(value)) {
				// this still throws
				throw new InvalidOperationException($"{this.GetType().Name} cannot be parents to {value.GetType().Name}");
			}
			this.forceSetParent(value);
		}
	}
	/// <summary>
	/// A non-unique identifier of the <see cref="Instance"/>
	/// </summary>
	public string Name {
		get => this.name;
		set => this.setPropertyAndNotify(ref this.name, value);
	}
	protected virtual bool isParentLocked => false;

	/// <summary>
	/// Sets the <see cref="Instance.Parent"/> property to <c>null</c>, locks the <see cref="Instance.Parent"/> property,
	/// disconnects all events, and calls <c>Destroy()</c> on all children.
	/// </summary>
	public virtual void Destroy() {
		if (this.isDestroyed) {
			Logger.Warning($"Attempt to call Destroy() on an already destroyed instance {this}");
			return;
		}
		this.forceSetParent(null!); // call this first which calls verifyThread() so that it throws before any changes could be made
		this.isDestroyed = true;

		foreach (var child in this.GetChildren()) {
			child.Destroy();
		}

		this.PropertyChanged = null;
		this.ChildChanged = null;
		this.DescendantsChanged = null!;
		this.AncestryChanged = null!;

		this.children.Clear();
	}

	/// <summary>
	/// Returns the first child of the <see cref="Instance"/> with a given name, or null if no instance is found.
	/// </summary>
	/// <param name="name"><see cref="Instance.Name"/> to be searched for</param>
	public Instance? FindFirstChild(string name) {
		if (this.children.TryGetValue(name, out var bucket) && bucket.Count != 0) {
			return bucket[0];
		}
		return null;
	}

	public T? FindFirstChildOfType<T>() where T : Instance {
		verifyThread();
		foreach (var bucket in this.children) {
			foreach (var child in bucket.Value) {
				if (child is T) return (T)child;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns <c>true</c> if the <see cref="Instance"/> is descendant to a given ancestor.
	/// </summary>
	public bool IsDescendantOf(Instance ancestor) {
		var parent = this.Parent;
		while (parent is not null) {
			if (parent == ancestor) return true;
			parent = parent.Parent;
		}
		return false;
	}

	/// <summary>
	/// Loops over all the children of the <see cref="Instance"/> and executes a provided <see cref="Action"/>.
	/// Note: this method will throw an exception if you try adding or removing children from this <see cref="Instance"/>.
	/// </summary>
	/// <exception cref="InvalidOperationException"></exception>
	public void ForEachChild(Action<Instance> action) {
		try {
			foreach (var bucket in this.children.Values) {
				foreach (var child in bucket) {
					action(child);
				}
			}
		} catch (InvalidOperationException e) {
			if (e.Message == "Collection was modified; enumeration operation may not execute.") {
				throw new InvalidOperationException("Cannot add or remove children from an inumerating instance.");
			}
			throw;
		} catch (Exception) {
			throw;
		}
	}

	/// <summary>
	/// Returns a list containing all of the instance's children
	/// </summary>
	public IList<Instance> GetChildren() {
		verifyThread();
		var children = new List<Instance>();
		foreach (var bucket in this.children) {
			foreach (var child in bucket.Value) {
				children.Add(child);
			}
		}
		return children;
	}

	/// <summary>
	/// Returns a list containing all of the instance's children matching a provided type
	/// </summary>
	/// <typeparam name="T">Type of children to return</typeparam>
	public IList<T> GetChildrenOfType<T>() where T : Instance {
		verifyThread();
		var children = new List<T>();
		foreach (var bucket in this.children) {
			foreach (var child in bucket.Value) {
				if (child is T) children.Add((T)child);
			}
		}
		return children;
	}

	/// <summary>
	/// Returns whether this <see cref="Instance"/> is destroyed. Destroyed instances cannot be modified.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool IsDestroyed() => this.isDestroyed;

	/// <summary>
	/// Sets the parent of the <see cref="Instance"/> bypassing all validations.
	/// It is preferable to directly set <see cref="Instance.Parent"/> over this method
	/// </summary>
	internal void forceSetParent(Instance? parent) {
		verifyThread();

		// If the parent is the same, do nothing
		if (this.parent == parent) return;

		// Circular relation cannot be forced
		for (Instance? instance = parent; instance is not null; instance = instance.parent) {
			if (instance == this)
				throw new InvalidOperationException($"Setting the parent of {this} to {parent} would result in a circular relation.");
		}

		// DescendantsChanged event on the old/new parents must be called for all descendants of @this and @this
		var subtree = this.getSubtree();

		// Remove from old parent
		if (this.parent is not null && this.parent.children.TryGetValue(this.Name, out var bucket)) {
			int index = bucket.IndexOf(this);
			if (index != -1) {
				// event called before the removing
				this.parent.ChildChanged?.Invoke(this.parent, new DescendantChangedArgs(this, DescendantChangedArgs.ChangeType.Removing));
				InstanceDescendatnsChangedDispatcher.DispatchBatch(subtree, DescendantChangedArgs.ChangeType.Removing);
				bucket.RemoveAt(index);
				if (bucket.Count == 0) this.parent.children.Remove(this.Name); // Remove the bucket if it's empty
			}
		}

		if (parent is not null) {
			if (parent.children.TryGetValue(this.Name,out bucket)) {
				bucket.Add(this);
			} else {
				bucket = [this];
				parent.children.Add(this.Name,bucket);
			}
		}

		var oldParent = this.parent;

		this.setPropertyAndNotify(ref this.parent, parent, nameof(Parent));
		this.AncestryChanged.Invoke(this, new AncestryChangedArgs(this, oldParent!));
		if (parent is not null) {
			parent.ChildChanged?.Invoke(parent, new DescendantChangedArgs(this, DescendantChangedArgs.ChangeType.Added));
			InstanceDescendatnsChangedDispatcher.DispatchBatch(subtree, DescendantChangedArgs.ChangeType.Added);
		}
	}

	internal void raiseDescendantChanged(object sender, DescendantChangedArgs args) => this.DescendantsChanged?.Invoke(sender, args);

	private IList<Instance> getSubtree() {
		var result = new List<Instance> { this };
		for (int i = 0; i < result.Count; i++) {
			result.AddRange(result[i].GetChildren());
		}
		return result;
	}

	public override string ToString() => $"[{this.GetType().Name}] {this.Name}";

	protected Instance() {
		verifyThread();
		this.name = this.GetType().Name;
	}

	/// <summary>
	/// This constructor should only be used for creating the <see cref="EngineInstance"/>
	/// as attempting to verify the thread will throw an exception.
	/// </summary>
	/// <param name="skipThreadVerification">If set to <c>false</c>, will perform identically to the parameterless constructor.</param>
	internal Instance(bool skipThreadVerification) {
		if (!skipThreadVerification) {
			verifyThread();
		}
		this.name = this.GetType().Name;
	}

	/// <summary>
	/// Updates a provided property and invokes <see cref="Instance.PropertyChanged"/> event
	/// if the old and new values differ
	/// </summary>
	/// <param name="property">Reference to the property to update</param>
	/// <param name="value">Value that will be set to the property</param>
	/// <param name="propertyName">Name of the property to be passed in <see cref="PropertyChangedEventArgs"/>.
	/// If not provided, the name of the called will be used
	/// </param>
	/// <returns>Returns <see langword="true"/> if the property was updated, <see langword="false"/> otherwise.</returns>
	protected bool setPropertyAndNotify<T>(ref T property, T value, [CallerMemberName] string? propertyName = null) {
		verifyThread();
		if (this.isDestroyed) {
			Logger.Warning($"{this} is destroyed and cannot be modified.");
			return false;
		}
		if (Object.Equals(property, value)) return false;
		property = value;
		this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName!));
		return true;
	}
	// this exists in case you cannot use setPropertyAndNotify<T>(...)
	/// <summary>
	/// Invokes <see cref="Instance.PropertyChanged"/>. Used when <see cref="Instance.setPropertyAndNotify{T}(ref T, T, string?)"/>
	/// cannot be applied
	/// </summary>
	/// <param name="propertyName">Name of the property to be passed in <see cref="PropertyChangedEventArgs"/>.</param>
	protected void notifyPropertyChange([CallerMemberName] string? propertyName = null) {
		this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName!));
	}

	/// <summary>
	/// Throws an exception if the method is not called from the main thread.
	/// </summary>
	/// <exception cref="InvalidThreadException"/>
	protected static void verifyThread() {
		if (!Engine.Instance.isMainThread(Environment.CurrentManagedThreadId)) {
			throw new InvalidThreadException();
		}
	}
}
