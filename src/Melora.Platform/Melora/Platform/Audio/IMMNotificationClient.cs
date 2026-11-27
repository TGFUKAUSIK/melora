using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMNotificationClient
{
	[PreserveSig]
	int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, uint newState);

	[PreserveSig]
	int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

	[PreserveSig]
	int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

	[PreserveSig]
	int OnDefaultDeviceChanged(EDataFlow flow, ERole role, [MarshalAs(UnmanagedType.LPWStr)] string? defaultDeviceId);

	[PreserveSig]
	int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, PropertyKey key);
}
