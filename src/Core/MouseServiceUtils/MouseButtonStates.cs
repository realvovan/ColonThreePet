using ColonThreePet.Core.Events;

namespace ColonThreePet.Core.MouseServiceUtils;

/// <summary>
/// Represents the state of every mouse button.
/// </summary>
public struct MouseButtonStates() {
	public ButtonStates LeftButton = ButtonStates.Released;
	public ButtonStates RightButton = ButtonStates.Released;
	public ButtonStates MiddleButton = ButtonStates.Released;
	public ButtonStates XButton1 = ButtonStates.Released;
	public ButtonStates XButton2 = ButtonStates.Released;
}