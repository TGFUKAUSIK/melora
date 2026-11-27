using System;

namespace Melora.Platform.Audio;

internal static class AudioConst
{
	public const uint DEVICE_STATE_ACTIVE = 1u;

	public const uint CLSCTX_ALL = 23u;

	public const uint STGM_READ = 0u;

	public const int S_OK = 0;

	public const int AudioSessionStateInactive = 0;

	public const int AudioSessionStateActive = 1;

	public const int AudioSessionStateExpired = 2;

	public const ushort VT_LPWSTR = 31;

	public const ushort VT_UI4 = 19;

	public const ushort VT_LPWSTR_ALT = 30;

	public static readonly Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

	public static readonly Guid IID_IAudioSessionManager2 = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");

	public static readonly Guid IID_IAudioMeterInformation = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");

	public static readonly PropertyKey PKEY_Device_FriendlyName = new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14u);

	public static readonly PropertyKey PKEY_Device_EnumeratorName = new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 24u);

	public static readonly PropertyKey PKEY_AudioEndpoint_FormFactor = new PropertyKey(new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), 0u);

	public static readonly PropertyKey PKEY_AudioEndpoint_JackSubType = new PropertyKey(new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), 8u);

	public static readonly Guid KSNODETYPE_DISPLAYPORT_INTERFACE = new Guid("E47E4031-3EA6-418d-8F9B-B73843CCBA97");

	public static readonly Guid KSNODETYPE_HDMI_INTERFACE = new Guid("D1B9CC2A-F519-417f-91C9-55FA65481001");
}
