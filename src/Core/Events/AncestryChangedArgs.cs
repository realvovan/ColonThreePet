using ColonThreePet.Core.Instances;

namespace ColonThreePet.Core.Events;

public class AncestryChangedArgs(Instance child, Instance? oldParent) : EventArgs {
	public Instance Child { get; } = child;
	public Instance? OldParent { get; } = oldParent;
}