using System;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISimpleAudioVolume
{
	[PreserveSig]
	int SetMasterVolume(float level, in Guid eventContext);

	[PreserveSig]
	int GetMasterVolume(out float level);

	[PreserveSig]
	int SetMute(int mute, in Guid eventContext);

	[PreserveSig]
	int GetMute(out int mute);
}
