using System;
using Melora.Platform.Lock;

namespace Melora.Platform.Camera;

public sealed class CameraAway : NativeWindow
{
	private const uint WM_POWERBROADCAST = 536u;

	private const uint PBT_APMSUSPEND = 4u;

	private const uint WTS_CONSOLE_DISCONNECT = 2u;

	private const uint WTS_REMOTE_DISCONNECT = 4u;

	private readonly bool registered;

	public Action<string>? Away { get; set; }

	public CameraAway()
	{
		Create("Melora.CameraAway", 0u, 0u, 0, 0, 0, 0, "Melora camera");
		registered = LockNative.WTSRegisterSessionNotification(base.Handle, 0u);
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 689u:
			if (wParam == 7)
			{
				Away?.Invoke("screen locked");
			}
			else
			{
				uint num = (uint)wParam;
				if ((num == 2 || num == 4) ? true : false)
				{
					Away?.Invoke("session switched away");
				}
			}
			return 0;
		case 536u:
			if ((long)wParam == 4)
			{
				Away?.Invoke("sleep");
				return 1;
			}
			break;
		case 22u:
			if (wParam != 0)
			{
				Away?.Invoke("session ending");
				return 0;
			}
			break;
		}
		return null;
	}

	public override void Dispose()
	{
		Away = null;
		if (registered && base.Handle != 0)
		{
			LockNative.WTSUnRegisterSessionNotification(base.Handle);
		}
		base.Dispose();
	}
}
