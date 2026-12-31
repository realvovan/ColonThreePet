using ColonThreePet.Core.Exceptions;
using ColonThreePet.Core.Instances;
using ColonThreePet.Logging;

namespace ColonThreePet.Core;

/// <summary>
/// The root of the project's parent-child hierarchy. Its direnct children are <see cref="ServiceInstance"/>s,
/// that act as the fundamental components of any project.
/// </summary>
public sealed class EngineInstance : Instance {
	private bool isRunning = false;
	private Dictionary<Type,ServiceInstance> services = new();
	private readonly int mainThreadId = Environment.CurrentManagedThreadId;

	protected override bool isParentLocked => true;

	/// <summary>
	/// Starts all the services including physics simulation and rendering.
	/// It should only be called once inside your project.
	/// </summary>
	public void Start(bool disableWpf = false) {
		if (this.isRunning) return;
		this.isRunning = true;

		this.GetService<Workspace>().WindowClose += this.Stop;

		this.GetService<SoundService>().start();
		this.GetService<MouseService>().start();
		this.GetService<Workspace>().start(disableWpf);
		this.GetService<RunService>().start();
	}

	/// <summary>
	/// Stops all of the services
	/// </summary>
	public void Stop() {
		if (!this.isRunning) return;
		this.isRunning = false;
		this.GetService<SoundService>().stop();
		this.GetService<MouseService>().stop();
		this.GetService<RunService>().stop();
		this.GetService<Workspace>().stop();
		Logger.Info("Services stopped.");
	}

	/// <summary>
	/// Returns a service of a specifed type.
	///<br/>Throws <see cref="ServiceNotFoundException"/> if a specifed service does not exist
	/// </summary>
	/// <exception cref="ServiceNotFoundException"/>
	public T GetService<T>() where T : ServiceInstance {
		if (!this.services.TryGetValue(typeof(T), out var service)) {
			throw new ServiceNotFoundException(typeof(T));
		}
		return (T)service;
	}

	internal void registerServices() {
		void addService(ServiceInstance service) {
			service.forceSetParent(this);
			this.services.Add(service.GetType(), service);
		}
		addService(new RunService());
		addService(new Workspace());
		addService(new MouseService());
		addService(new SoundService());
	}

	internal bool isMainThread(int currentThreadId) => this.mainThreadId == currentThreadId;

	public override void Destroy() {
		Logger.Warning($"{this} cannot be destroyed because it is the root.");
	}

	internal EngineInstance() : base(skipThreadVerification: true) {
		SynchronizationContext.SetSynchronizationContext(new RunServiceUtils.MainThreadSyncContext());
	}
}
