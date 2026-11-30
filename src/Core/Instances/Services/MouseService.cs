using ColonThreePet.Core.Events;
using ColonThreePet.Core.Math;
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
	private bool isMousePressed = false;
	//

	private static readonly RunService RunService = Engine.GetService<RunService>();
	private SimpleGlobalHook globalHook = new SimpleGlobalHook();

	/// <summary>Fires when any mouse button is pressed</summary>
	public event EventHandler<MouseButtonPressEventArgs>? MousePress;
	/// <summary>Fires when any mouse button is released</summary>
	public event EventHandler<MouseButtonPressEventArgs>? MouseRelease;

	///<summary>Determines whether any mouse button is pressed</summary>
	public bool IsMousePressed {
		get => this.isMousePressed;
		private set => this.setPropertyAndNotify(ref this.isMousePressed, value);
	}

	internal void start() {
		this.globalHook.MousePressed += (_, args) => {
			RunService.MainThreadContext.Defer(this, nameof(MousePress), () => {
				this.IsMousePressed = true;
				this.MousePress?.Invoke(this, MouseButtonPressEventArgs.fromSimpleHookArgs(args, ButtonStates.Pressed));
			});
		};

		this.globalHook.MouseReleased += (_, args) => {
			RunService.MainThreadContext.Defer(this, nameof(MouseRelease), () => {
				this.IsMousePressed = false;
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