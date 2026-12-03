using ColonThreePet.Core.Instances;
using ColonThreePet.Logging;

namespace ColonThreePet.Core;

/// <summary>
/// Provides access to a singleton <see cref="EngineInstance"/> instnace
/// </summary>
public static class Engine {
	/// <inheritdoc cref="EngineInstance"/>
	public readonly static EngineInstance Instance;
	/// <inheritdoc cref="Instances.Workspace"/>
	public readonly static Workspace Workspace;
	/// <inheritdoc cref="Instances.RunService"/>
	public readonly static RunService RunService; // exposing it through here because it's used often lol

	/// <inheritdoc cref="EngineInstance.GetService{T}"/>
	public static T GetService<T>() where T : ServiceInstance {
		return Instance.GetService<T>();
	}

	static Engine() {
		Logger.init();
		CrashHandler.Install();
		Instance = new EngineInstance();
		Instance.registerServices();
		RunService = GetService<RunService>();
		Workspace = GetService<Workspace>();
	}
}