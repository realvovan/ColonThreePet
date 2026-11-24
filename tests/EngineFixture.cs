using ColonThreePet.Core;
using ColonThreePet.Core.Instances;

[assembly: AssemblyFixture(typeof(EngineFixture))]
public class EngineFixture : IAsyncLifetime {
	private RunService RunService;
	public async ValueTask InitializeAsync() {
		_ = Task.Run(() => {
			RunService = Engine.Instance.GetService<RunService>();
			Engine.Instance.Start(disableWpf: true);
		});
		while (RunService is null) await Task.Delay(25);
	}

	public ValueTask DisposeAsync() {
		Engine.Instance.Stop();
		return ValueTask.CompletedTask;
	}

	public void Invoke(Action action) {
		RunService.MainThreadContext.InvokeAsync(action);
	}
}