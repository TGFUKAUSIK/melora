namespace Melora.Mirror;

public static class CameraErrors
{
	public const uint AccessDenied = 2147942405u;

	public const uint NoCaptureDevices = 3222121440u;

	public const uint NotFound = 2147943568u;

	public const uint FailedStartStreaming = 3222091524u;

	public const uint DeviceInvalidated = 3222093442u;

	public const uint DevicePreempted = 3222093443u;

	public const uint NoSystemResources = 2147943850u;

	public const uint SharingViolation = 2147942432u;

	public const uint Busy = 2147942570u;

	public static MirrorTrouble Classify(uint hr, bool starting)
	{
		switch (hr)
		{
		case 2147942405u:
			return MirrorTrouble.Denied;
		case 2147943568u:
		case 3222121440u:
			return MirrorTrouble.NoCamera;
		case 2147942432u:
		case 2147942570u:
		case 2147943850u:
		case 3222091524u:
		case 3222093443u:
			return MirrorTrouble.Busy;
		case 3222093442u:
			return starting ? MirrorTrouble.NoCamera : MirrorTrouble.Lost;
		default:
			return starting ? MirrorTrouble.Failed : MirrorTrouble.Lost;
		}
	}
}
