#nullable disable
using System.Runtime.InteropServices;

namespace ColonThreePet.Core.RunServiceUtils;

static class DisplayInfo {
	const int ENUM_CURRENT_SETTINGS = -1;

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	struct DEVMODE {
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
		public ushort dmSpecVersion;
		public ushort dmDriverVersion;
		public ushort dmSize;
		public ushort dmDriverExtra;
		public uint dmFields;
		public int dmPositionX;
		public int dmPositionY;
		public uint dmDisplayOrientation;
		public uint dmDisplayFixedOutput;
		public short dmColor;
		public short dmDuplex;
		public short dmYResolution;
		public short dmTTOption;
		public short dmCollate;
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
		public ushort dmLogPixels;
		public uint dmBitsPerPel;
		public uint dmPelsWidth;
		public uint dmPelsHeight;
		public uint dmDisplayFlags;
		public uint dmDisplayFrequency;
		public uint dmICMMethod;
		public uint dmICMIntent;
		public uint dmMediaType;
		public uint dmDitherType;
		public uint dmReserved1;
		public uint dmReserved2;
		public uint dmPanningWidth;
		public uint dmPanningHeight;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

	public static int PrimaryRefreshRate {
		get {
			var dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
			return EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm)
				? (int)dm.dmDisplayFrequency
				: 60; // fallback
		}
	}
}