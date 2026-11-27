using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Platform;

namespace Melora.App.Desktop;

internal sealed class CoverCatcher : NativeWindow
{
	public const string ClassName = "Melora.CoverCatcher";

	private const uint WS_EX_LAYERED = 524288u;

	private const uint WM_LBUTTONDOWN = 513u;

	public Action? Clicked;

	public Action<bool>? Hover;

	private bool inside;

	private bool pressed;

	public CoverCatcher()
	{
		Create("Melora.CoverCatcher", 134742144u, 2147483648u, 0, 0, 1, 1, "Melora Cover");
		SetLayeredWindowAttributes(base.Handle, 0u, 1, 2u);
	}

	protected unsafe override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 33u:
			return 3;
		case 512u:
			if (!inside)
			{
				inside = true;
				Native.TRACKMOUSEEVENT e = new Native.TRACKMOUSEEVENT
				{
					cbSize = sizeof(Native.TRACKMOUSEEVENT),
					dwFlags = 2u,
					hwndTrack = base.Handle
				};
				Native.TrackMouseEvent(ref e);
				Hover?.Invoke(obj: true);
				return 0;
			}
			break;
		case 675u:
			inside = (pressed = false);
			Hover?.Invoke(obj: false);
			return 0;
		case 513u:
			pressed = true;
			return 0;
		case 514u:
			if (!pressed)
			{
				return 0;
			}
			pressed = false;
			Clicked?.Invoke();
			return 0;
		}
		return null;
	}

	public void Place(Native.RECT rect, nint iconsHolder)
	{
		nint num = ((iconsHolder != 0) ? GetWindow(iconsHolder, 3u) : 0);
		if (num == base.Handle)
		{
			num = GetWindow(base.Handle, 3u);
		}
		Native.SetWindowPos(base.Handle, (num != 0) ? num : 1, rect.Left, rect.Top, rect.Width, rect.Height, 80u);
	}

	public void Park()
	{
		Native.ShowWindow(base.Handle, 0);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetWindow(nint h, uint cmd);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags)
	{
		return __PInvoke(h, key, alpha, flags) != 0;
		[DllImport("user32.dll", EntryPoint = "SetLayeredWindowAttributes", ExactSpelling = true)]
		static extern int __PInvoke(nint __h_native, uint __key_native, byte __alpha_native, uint __flags_native);
	}
}
