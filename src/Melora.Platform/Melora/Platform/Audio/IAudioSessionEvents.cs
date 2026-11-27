using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("24918ACC-64B3-37C1-8CA9-74A66E9957A8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionEvents
{
	[PreserveSig]
	int OnDisplayNameChanged([MarshalAs(UnmanagedType.LPWStr)] string name, nint eventContext);

	[PreserveSig]
	int OnIconPathChanged([MarshalAs(UnmanagedType.LPWStr)] string path, nint eventContext);

	[PreserveSig]
	int OnSimpleVolumeChanged(float level, int muted, nint eventContext);

	[PreserveSig]
	int OnChannelVolumeChanged(uint channelCount, nint channelVolumes, uint changedChannel, nint eventContext);

	[PreserveSig]
	int OnGroupingParamChanged(nint grouping, nint eventContext);

	[PreserveSig]
	int OnStateChanged(int state);

	[PreserveSig]
	int OnSessionDisconnected(int reason);
}
