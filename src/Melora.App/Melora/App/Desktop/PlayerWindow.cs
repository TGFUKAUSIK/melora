using System;
using System.Runtime.InteropServices;
using Melora.Platform;

namespace Melora.App.Desktop;

internal sealed class PlayerWindow : NativeWindow
{
	public const string ClassName = "Melora.DesktopPlayer";

	private const uint WM_CAPTURECHANGED = 533u;

	private const uint TME_LEAVE = 2u;

	public Action? Lost;

	public Func<int, int, bool>? Down;

	public Action<int, int>? Moved;

	public Action<int?, int?>? Up;

	private bool closing;

	private bool holding;

	private bool tracking;

	public PlayerWindow()
	{
		Create("Melora.DesktopPlayer", 136315008u, 2147483648u, 0, 0, 1, 1, "Melora Player");
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 33u:
			return 3;
		case 513u:
		{
			Func<int, int, bool>? down = Down;
			if (down != null && down(Native.LoWord(lParam), Native.HiWord(lParam)) && base.Handle != 0)
			{
				holding = true;
				Native.SetCapture(base.Handle);
			}
			return 0;
		}
		case 512u:
			if (!tracking && base.Handle != 0)
			{
				Native.TRACKMOUSEEVENT e = new Native.TRACKMOUSEEVENT
				{
					cbSize = Marshal.SizeOf<Native.TRACKMOUSEEVENT>(),
					dwFlags = 2u,
					hwndTrack = base.Handle
				};
				tracking = Native.TrackMouseEvent(ref e);
			}
			if (holding)
			{
				Moved?.Invoke(Native.LoWord(lParam), Native.HiWord(lParam));
			}
			return 0;
		case 675u:
			tracking = false;
			return 0;
		case 514u:
			if (holding)
			{
				holding = false;
				Up?.Invoke(Native.LoWord(lParam), Native.HiWord(lParam));
				Native.ReleaseCapture();
			}
			return 0;
		case 533u:
			if (holding)
			{
				holding = false;
				Up?.Invoke(null, null);
			}
			return 0;
		case 2u:
			if (!closing)
			{
				Lost?.Invoke();
				return null;
			}
			break;
		}
		return null;
	}

	public override void Dispose()
	{
		closing = true;
		base.Dispose();
	}
}
