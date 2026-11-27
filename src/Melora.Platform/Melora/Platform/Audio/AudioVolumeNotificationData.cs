using System;

namespace Melora.Platform.Audio;

internal struct AudioVolumeNotificationData
{
	public Guid guidEventContext;

	public int bMuted;

	public float fMasterVolume;

	public uint nChannels;
}
