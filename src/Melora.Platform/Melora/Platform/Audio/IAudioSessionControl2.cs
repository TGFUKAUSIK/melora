using System;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionControl2
{
	[PreserveSig]
	int GetState(out int state);

	[PreserveSig]
	int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);

	[PreserveSig]
	int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, in Guid eventContext);

	[PreserveSig]
	int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);

	[PreserveSig]
	int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, in Guid eventContext);

	[PreserveSig]
	int GetGroupingParam(out Guid grouping);

	[PreserveSig]
	int SetGroupingParam(in Guid grouping, in Guid eventContext);

	[PreserveSig]
	int RegisterAudioSessionNotification(IAudioSessionEvents events);

	[PreserveSig]
	int UnregisterAudioSessionNotification(IAudioSessionEvents events);

	[PreserveSig]
	int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);

	[PreserveSig]
	int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);

	[PreserveSig]
	int GetProcessId(out uint processId);

	[PreserveSig]
	int IsSystemSoundsSession();

	[PreserveSig]
	int SetDuckingPreference(int optOut);
}
