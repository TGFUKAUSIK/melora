using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceEnumerator
{
	[PreserveSig]
	int EnumAudioEndpoints(EDataFlow dataFlow, uint stateMask, out IMMDeviceCollection devices);

	[PreserveSig]
	int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice device);

	[PreserveSig]
	int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);

	[PreserveSig]
	int RegisterEndpointNotificationCallback(IMMNotificationClient client);

	[PreserveSig]
	int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
}
