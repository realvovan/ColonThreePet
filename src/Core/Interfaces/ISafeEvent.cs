namespace ColonThreePet.Core.Interfaces;

public interface ISafeEvent<TDelegate> where TDelegate : Delegate {
	IDisposable Subscribe(TDelegate handler, bool once = false);
	void Unsubscribe(TDelegate handler);
}