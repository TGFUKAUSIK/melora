using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPolicyConfig
{
	[PreserveSig]
	int GetMixFormat();

	[PreserveSig]
	int GetDeviceFormat();

	[PreserveSig]
	int ResetDeviceFormat();

	[PreserveSig]
	int SetDeviceFormat();

	[PreserveSig]
	int GetProcessingPeriod();

	[PreserveSig]
	int SetProcessingPeriod();

	[PreserveSig]
	int GetShareMode();

	[PreserveSig]
	int SetShareMode();

	[PreserveSig]
	int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, in PropertyKey key, out PropVariant value);

	[PreserveSig]
	int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, in PropertyKey key, in PropVariant value);

	[PreserveSig]
	int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ERole role);

	[PreserveSig]
	int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, short visible);
}
