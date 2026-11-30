using ColonThreePet.Core.Instances;
using ColonThreePet.Core.Math;
using SharpHook;
using System.Windows.Input;

namespace ColonThreePet.Core.Events;

public enum MouseButtons {
	Left,
	Middle,
	Right,
	XButton1,
	XButton2,
	Unknown
}

public enum ButtonStates {
	Released,
	Pressed
}

public class MouseButtonPressEventArgs : EventArgs {
	public MouseButtons Button { get; init; }
	public ButtonStates State { get; init; }
	public int ClickCount { get; init; }
	public Vector2d Position { get; init; }

	public Vector2d GetRelativePosition(WorldInstance relativeTo) {
		return this.Position - relativeTo.Position;
	}

	public Vector2d GetRelativePosition(Vector2d relativeTo) {
		return this.Position - relativeTo;
	}

	internal static MouseButtonPressEventArgs fromWinMouseButtonArgs(MouseButtonEventArgs args, Vector2d? mousePosition = null) {
		return new MouseButtonPressEventArgs {
			Position = mousePosition ?? Engine.GetService<MouseService>().GetMousePosition(),
			ClickCount = args.ClickCount,
			State = args.ButtonState == MouseButtonState.Released ? ButtonStates.Released : ButtonStates.Pressed,
			Button = args.ChangedButton switch {
				MouseButton.Left => MouseButtons.Left,
				MouseButton.Middle => MouseButtons.Middle,
				MouseButton.Right => MouseButtons.Right,
				MouseButton.XButton1 => MouseButtons.XButton1,
				MouseButton.XButton2 => MouseButtons.XButton2,

				_ => MouseButtons.Unknown
			}
		};
	}

	internal static MouseButtonPressEventArgs fromSimpleHookArgs(MouseHookEventArgs args, ButtonStates mouseState) {
		return new MouseButtonPressEventArgs {
			Position = new Vector2d(args.Data.X, args.Data.Y),
			ClickCount = args.Data.Clicks,
			State = mouseState,
			Button = args.Data.Button switch {
				SharpHook.Data.MouseButton.Button1 => MouseButtons.Left,
				SharpHook.Data.MouseButton.Button2 => MouseButtons.Right,
				SharpHook.Data.MouseButton.Button3 => MouseButtons.Middle,
				SharpHook.Data.MouseButton.Button4 => MouseButtons.XButton1,
				SharpHook.Data.MouseButton.Button5 => MouseButtons.XButton2,

				_ => MouseButtons.Unknown,
			}
		};
	}
}