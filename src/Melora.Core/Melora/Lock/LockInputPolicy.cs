using System.Collections.Generic;
using System.Linq;

namespace Melora.Lock;

public sealed class LockInputPolicy
{
	private readonly HashSet<int> heldAtStart = new HashSet<int>();

	private readonly HashSet<int> counted = new HashSet<int>();

	private readonly HashSet<int> modifiers = new HashSet<int>();

	private readonly HashSet<int> shots = new HashSet<int>();

	public const int Space = 32;

	public const int Escape = 27;

	public const int PrintScreen = 44;

	public const int S = 83;

	public const int LeftWin = 91;

	public const int RightWin = 92;

	public const int LeftShift = 160;

	public const int RightShift = 161;

	public const int LeftCtrl = 162;

	public const int RightCtrl = 163;

	public const int LeftAlt = 164;

	public const int RightAlt = 165;

	public const int MaskKey = 232;

	public bool WinDown => modifiers.Any(IsWin);

	public bool ShiftDown => modifiers.Any(IsShift);

	public bool CtrlDown => modifiers.Any(IsCtrl);

	public bool AltDown => modifiers.Any(IsAlt);

	public ScreenshotGrace Grace { get; } = new ScreenshotGrace();

	public bool MaskFirst { get; private set; }

	public int HeldAtStart => heldAtStart.Count;

	public static bool IsMediaKey(int vk)
	{
		if (vk >= 173)
		{
			return vk <= 179;
		}
		return false;
	}

	public static bool IsModifier(int vk)
	{
		switch (vk)
		{
		case 16:
		case 17:
		case 18:
		case 91:
		case 92:
		case 160:
		case 161:
		case 162:
		case 163:
		case 164:
		case 165:
			return true;
		default:
			return false;
		}
	}

	private static bool IsWin(int vk)
	{
		if ((uint)(vk - 91) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static bool IsShift(int vk)
	{
		if (vk == 16 || (uint)(vk - 160) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static bool IsCtrl(int vk)
	{
		if (vk == 17 || (uint)(vk - 162) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static bool IsAlt(int vk)
	{
		if (vk == 18 || (uint)(vk - 164) <= 1u)
		{
			return true;
		}
		return false;
	}

	public void Begin(IEnumerable<int> keysDown)
	{
		heldAtStart.Clear();
		counted.Clear();
		modifiers.Clear();
		shots.Clear();
		Grace.End();
		MaskFirst = false;
		foreach (int item in keysDown)
		{
			heldAtStart.Add(item);
			bool flag = IsModifier(item);
			if (flag)
			{
				bool flag2 = (uint)(item - 16) <= 2u;
				flag = !flag2;
			}
			if (flag)
			{
				modifiers.Add(item);
			}
		}
	}

	public InputVerdict Key(int vk, bool down, long now = 0L, nint foreground = 0)
	{
		MaskFirst = false;
		if (IsMediaKey(vk))
		{
			return InputVerdict.Pass;
		}
		if (IsModifier(vk))
		{
			if (down)
			{
				MaskFirst = modifiers.Add(vk) && (IsWin(vk) || IsAlt(vk));
				return InputVerdict.Pass;
			}
			modifiers.Remove(vk);
			heldAtStart.Remove(vk);
			MaskFirst = IsWin(vk) || IsAlt(vk);
			return InputVerdict.Pass;
		}
		if (heldAtStart.Contains(vk))
		{
			if (down)
			{
				return InputVerdict.Swallow;
			}
			heldAtStart.Remove(vk);
			return InputVerdict.Pass;
		}
		if (!down)
		{
			if (shots.Remove(vk))
			{
				return InputVerdict.Pass;
			}
			if (!counted.Remove(vk))
			{
				return InputVerdict.Pass;
			}
			return InputVerdict.Swallow;
		}
		if (shots.Contains(vk))
		{
			return InputVerdict.Pass;
		}
		if (vk == 44 || (vk == 83 && WinDown && ShiftDown))
		{
			shots.Add(vk);
			Grace.Begin(now, foreground);
			return InputVerdict.Pass;
		}
		if (vk == 27 && Grace.EscPasses(now) && !WinDown && !CtrlDown && !AltDown)
		{
			return InputVerdict.Pass;
		}
		if (!counted.Add(vk))
		{
			return InputVerdict.Swallow;
		}
		MaskFirst = WinDown || AltDown;
		if (vk != 32)
		{
			return InputVerdict.Touch;
		}
		return InputVerdict.Tap;
	}

	public static InputVerdict Click(bool onMeloraLock)
	{
		if (!onMeloraLock)
		{
			return InputVerdict.Touch;
		}
		return InputVerdict.Pass;
	}

	public InputVerdict Mouse(bool onMeloraLock, bool overMeloraLock, long now)
	{
		if (!onMeloraLock && (overMeloraLock || !Grace.ClicksPass(now)))
		{
			return InputVerdict.Touch;
		}
		return InputVerdict.Pass;
	}
}
