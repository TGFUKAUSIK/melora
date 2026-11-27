using System;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioEndpointVolume
{
	[PreserveSig]
	int RegisterControlChangeNotify(IAudioEndpointVolumeCallback notify);

	[PreserveSig]
	int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback notify);

	[PreserveSig]
	int GetChannelCount(out uint count);

	[PreserveSig]
	int SetMasterVolumeLevel(float levelDb, in Guid eventContext);

	[PreserveSig]
	int SetMasterVolumeLevelScalar(float level, in Guid eventContext);

	[PreserveSig]
	int GetMasterVolumeLevel(out float levelDb);

	[PreserveSig]
	int GetMasterVolumeLevelScalar(out float level);

	[PreserveSig]
	int SetChannelVolumeLevel(uint channel, float levelDb, in Guid eventContext);

	[PreserveSig]
	int SetChannelVolumeLevelScalar(uint channel, float level, in Guid eventContext);

	[PreserveSig]
	int GetChannelVolumeLevel(uint channel, out float levelDb);

	[PreserveSig]
	int GetChannelVolumeLevelScalar(uint channel, out float level);

	[PreserveSig]
	int SetMute(int mute, in Guid eventContext);

	[PreserveSig]
	int GetMute(out int mute);

	[PreserveSig]
	int GetVolumeStepInfo(out uint step, out uint stepCount);

	[PreserveSig]
	int VolumeStepUp(in Guid eventContext);

	[PreserveSig]
	int VolumeStepDown(in Guid eventContext);

	[PreserveSig]
	int QueryHardwareSupport(out uint mask);

	[PreserveSig]
	int GetVolumeRange(out float minDb, out float maxDb, out float incrementDb);
}
