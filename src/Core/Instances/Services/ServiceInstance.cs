using ColonThreePet.Core.Interfaces;
using ColonThreePet.Logging;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// The superclass to all Services that are direct children of <see cref="EngineInstance"/>.
/// </summary>
public abstract class ServiceInstance : Instance, IValidatesParent {
	protected override bool isParentLocked => true;

	public sealed override void Destroy() {
		Logger.Warning($"{this} cannot be destroyed because it is a service instance.");
	}

	public bool isValidParent(Instance parent) {
		return parent is EngineInstance;
	}
}
