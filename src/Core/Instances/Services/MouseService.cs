using ColonThreePet.Core.Events;
using ColonThreePet.Core.Math;
using ColonThreePet.Core.MouseServiceUtils;
using SharpHook;
using System.Runtime.InteropServices;

namespace ColonThreePet.Core.Instances;

/// <summary>
/// Service responsible for mouse input reading.
/// </summary>
public class MouseService : ServiceInstance {
	[StructLayout(LayoutKind.Sequential)]
	private record struct POINT(int X, int Y);

	[DllImport("user32.dll")]
	private static extern bool GetCursorPos(out POINT lpPoint);

	// property fields
	private MouseButtonStates mouseButtonStates = new();
	//

	private static readonly RunService RunService = Engine.GetService<RunService>();
	private SimpleGlobalHook globalHook = new SimpleGlobalHook();

	/// <summary>Fires when any mouse button is pressed</summary>
	public event EventHandler<MouseButtonPressEventArgs>? MousePress;
	/// <summary>Fires when any mouse button is released</summary>
	public event EventHandler<MouseButtonPressEventArgs>? MouseRelease;

	/// <summary>Determines the state of every mouse button.</summary>
	public MouseButtonStates MouseButtonStates => this.mouseButtonStates;

	private void setMouseButtonState(SharpHook.Data.MouseButton mouseButton, ButtonStates state) {
		switch (mouseButton) {
			case SharpHook.Data.MouseButton.Button1:
				this.mouseButtonStates.LeftButton = state;
				break;
			case SharpHook.Data.MouseButton.Button2:
				this.mouseButtonStates.RightButton = state;
				break;
			case SharpHook.Data.MouseButton.Button3:
				this.mouseButtonStates.MiddleButton = state;
				break;
			case SharpHook.Data.MouseButton.Button4:
				this.mouseButtonStates.XButton1 = state;
				break;
			case SharpHook.Data.MouseButton.Button5:
				this.mouseButtonStates.XButton2 = state;
				break;
		}
	}

	internal void start() {
		this.globalHook.MousePressed += (_, args) => {
			RunService.MainThreadContext.Defer(this, nameof(MousePress), () => {
				this.setMouseButtonState(args.Data.Button, ButtonStates.Pressed);
				this.notifyPropertyChange(nameof(MouseButtonStates));
				this.MousePress?.Invoke(this, MouseButtonPressEventArgs.fromSimpleHookArgs(args, ButtonStates.Pressed));
			});
		};

		this.globalHook.MouseReleased += (_, args) => {
			RunService.MainThreadContext.Defer(this, nameof(MouseRelease), () => {
				this.setMouseButtonState(args.Data.Button, ButtonStates.Released);
				this.notifyPropertyChange(nameof(MouseButtonStates));
				this.MouseRelease?.Invoke(this, MouseButtonPressEventArgs.fromSimpleHookArgs(args, ButtonStates.Released));
			});
		};

		this.globalHook.RunAsync();
	}

	internal void stop() {
		this.globalHook.Stop();
	}

	/// <summary>Returns the current position of the mouse pointer on the screen.</summary>
	public Vector2d GetMousePosition() {
		GetCursorPos(out POINT p);
		return new Vector2d(p.X, p.Y);
	}
}