using System;
using Melora.Diagnostics;

namespace Melora.Platform.Lock;

public sealed class SessionWatch : NativeWindow
{
	private bool registered;

	public Action? Locked;

	public Action? Unlocked;

	public Action? Ending;

	public bool Registered => registered;

	public bool Register()
	{
		if (registered || base.Handle == 0)
		{
			return registered;
		}
		registered = LockNative.WTSRegisterSessionNotification(base.Handle, 0u);
		if (registered)
		{
			Log.Info("session: lock notifications on");
		}
		return registered;
	}

	public SessionWatch()
	{
		Create("Melora.Session", 0u, 0u, 0, 0, 0, 0, "Melora session");
		registered = LockNative.WTSRegisterSessionNotification(base.Handle, 0u);
		if (!registered)
		{
			Log.Warn("session: lock notifications not available");
		}
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 689u:
			switch (wParam)
			{
			case 7:
				Locked?.Invoke();
				break;
			case 8:
				Unlocked?.Invoke();
				break;
			}
			return 0;
		case 22u:
			if (wParam != 0)
			{
				Ending?.Invoke();
			}
			return 0;
		default:
			return null;
		}
	}

	public override void Dispose()
	{
		if (registered && base.Handle != 0)
		{
			LockNative.WTSUnRegisterSessionNotification(base.Handle);
		}
		base.Dispose();
	}
}
