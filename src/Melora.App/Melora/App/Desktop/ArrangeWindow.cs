using System;
using System.Runtime.InteropServices;
using Melora.Platform;

namespace Melora.App.Desktop;

internal sealed class ArrangeWindow : NativeWindow
{
	public const string ClassName = "Melora.Arrange";

	private const uint WM_KEYDOWN = 256u;

	private const uint WM_SETCURSOR = 32u;

	private const uint WM_CAPTURECHANGED = 533u;

	private const uint WM_CLOSE = 16u;

	public Action<int, int>? Down;

	public Action<int, int>? Moved;

	public Action<int?, int?>? Up;

	public Action<int>? Key;

	public Func<int, int, int>? Cursor;

	public Action? Close;

	public Action? Lost;

	private bool closing;

	private bool holding;

	private (int X, int Y) pointer;

	public bool Gone { get; private set; }

	public bool Holding => holding;

	public ArrangeWindow()
	{
		Create("Melora.Arrange", 2097288u, 2147483648u, 0, 0, 1, 1, "Melora Arrange");
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		switch (msg)
		{
		case 513u:
			pointer = (X: Native.LoWord(lParam), Y: Native.HiWord(lParam));
			holding = true;
			Native.SetCapture(base.Handle);
			Down?.Invoke(pointer.X, pointer.Y);
			return 0;
		case 512u:
			pointer = (X: Native.LoWord(lParam), Y: Native.HiWord(lParam));
			if (holding)
			{
				Moved?.Invoke(pointer.X, pointer.Y);
			}
			return 0;
		case 514u:
			if (holding)
			{
				holding = false;
				Native.ReleaseCapture();
				Up?.Invoke(Native.LoWord(lParam), Native.HiWord(lParam));
			}
			return 0;
		case 533u:
			if (holding)
			{
				holding = false;
				Up?.Invoke(null, null);
			}
			return 0;
		case 256u:
			Key?.Invoke((int)wParam);
			return 0;
		case 32u:
			if ((lParam & 0xFFFF) == 1 && Cursor != null)
			{
				uint messagePos = GetMessagePos();
				Native.GetWindowRect(base.Handle, out var r);
				int arg = (short)(messagePos & 0xFFFF) - r.Left;
				int arg2 = (short)(messagePos >> 16) - r.Top;
				SetCursor(Native.LoadCursor(0, holding ? 32646 : Cursor(arg, arg2)));
				return 1;
			}
			break;
		case 736u:
			return 0;
		case 16u:
			Close?.Invoke();
			return 0;
		case 2u:
			if (!closing)
			{
				Gone = true;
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

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint SetCursor(nint cursor);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern uint GetMessagePos();
}
