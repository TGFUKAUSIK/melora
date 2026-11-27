using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionManager2
{
	[PreserveSig]
	int GetAudioSessionControl(nint sessionGuid, uint streamFlags, [MarshalAs(UnmanagedType.IUnknown)] out object control);

	[PreserveSig]
	int GetSimpleAudioVolume(nint sessionGuid, uint streamFlags, out ISimpleAudioVolume volume);

	[PreserveSig]
	int GetSessionEnumerator(out IAudioSessionEnumerator sessions);

	[PreserveSig]
	int RegisterSessionNotification(IAudioSessionNotification notification);

	[PreserveSig]
	int UnregisterSessionNotification(IAudioSessionNotification notification);

	[PreserveSig]
	int RegisterDuckNotification([MarshalAs(UnmanagedType.LPWStr)] string sessionId, nint duckNotification);

	[PreserveSig]
	int UnregisterDuckNotification(nint duckNotification);
}
