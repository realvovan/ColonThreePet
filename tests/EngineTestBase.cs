namespace ColonThreePet.Tests;

public abstract class EngineTestBase {
	protected EngineFixture engineFixture { get; }

	/// <summary>
	/// Invokes a given <see cref="Action"/> on the engine's main thread.
	/// </summary>
	protected void invoke(Action action) => this.engineFixture.Invoke(action);

	protected EngineTestBase(EngineFixture engineFixture) {
		this.engineFixture = engineFixture;
	}
}