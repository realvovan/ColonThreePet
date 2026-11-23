namespace ColonThreePet.Core.Exceptions;

public class InvalidThreadException : Exception {
	public InvalidThreadException() : base(
		"This operation may not be executed because a different thread owns this instance. Use MainThreadContext.Invoke to execute it on the main thread."
	) { }

	public InvalidThreadException(string message) : base(message) { }
	public InvalidThreadException(string message, Exception inner) : base(message, inner) { }
}