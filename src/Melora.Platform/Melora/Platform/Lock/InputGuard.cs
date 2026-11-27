using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Lock;
using Melora.Platform.Display;

namespace Melora.Platform.Lock;

public sealed class InputGuard : IDisposable
{
	private readonly LockInputPolicy policy = new LockInputPolicy();

	private readonly ConcurrentDictionary<nint, bool> ours = new ConcurrentDictionary<nint, bool>();

	private readonly LockNative.HookProc keyboardProc;

	private readonly LockNative.HookProc mouseProc;

	private readonly Native.WinEventProc foregroundProc;

	private Thread? thread;

	private uint threadId;

	private nint keyboardHook;

	private nint mouseHook;

	private volatile bool active;

	private volatile int starts;

	private int swallowedButtons;

	private bool maskFailed;

	public Action? Touched { get; set; }

	public Action<long>? Tapped { get; set; }

	public bool Active => active;

	public bool Hooked
	{
		get
		{
			if (keyboardHook != 0)
			{
				return mouseHook != 0;
			}
			return false;
		}
	}

	public Action<nint, int, int, int>? Wheel { get; set; }

	public InputGuard()
	{
		keyboardProc = KeyboardHook;
		mouseProc = MouseHook;
		foregroundProc = ForegroundChanged;
	}

	public void SetWindows(IEnumerable<nint> windows)
	{
		ours.Clear();
		foreach (nint window in windows)
		{
			ours[window] = true;
		}
	}

	public void Start()
	{
		if (active)
		{
			return;
		}
		List<int> list = new List<int>();
		for (int i = 1; i < 255; i++)
		{
			if ((LockNative.GetAsyncKeyState(i) & 0x8000) != 0)
			{
				list.Add(i);
			}
		}
		policy.Begin(list);
		swallowedButtons = 0;
		active = true;
		int mine = ++starts;
		ManualResetEventSlim ready = new ManualResetEventSlim();
		(thread = new Thread((ThreadStart)delegate
		{
			nint moduleHandle = Native.GetModuleHandle(null);
			nint num = LockNative.SetWindowsHookEx(13, keyboardProc, moduleHandle, 0u);
			nint num2 = LockNative.SetWindowsHookEx(14, mouseProc, moduleHandle, 0u);
			if (num == 0 || num2 == 0)
			{
				Log.Warn($"Melora lock: a hook didn't take ({Marshal.GetLastPInvokeError()})");
			}
			nint num3 = Native.SetWinEventHook(3u, 3u, 0, foregroundProc, 0u, 0u, 2u);
			if (num3 == 0)
			{
				Log.Warn("Melora lock: the front window can't be watched — a screenshot's wait runs its minute");
			}
			if (mine == starts)
			{
				keyboardHook = num;
				mouseHook = num2;
				threadId = LockNative.GetCurrentThreadId();
			}
			ready.Set();
			Native.MSG m;
			while (active && mine == starts && Native.GetMessage(out m, 0, 0u, 0u) > 0)
			{
				Native.TranslateMessage(in m);
				Native.DispatchMessage(in m);
			}
			if (num != 0)
			{
				LockNative.UnhookWindowsHookEx(num);
			}
			if (num2 != 0)
			{
				LockNative.UnhookWindowsHookEx(num2);
			}
			if (num3 != 0)
			{
				Native.UnhookWinEvent(num3);
			}
			if (mine == starts)
			{
				keyboardHook = (mouseHook = 0);
			}
		})
		{
			IsBackground = true,
			Name = "Melora Lock input guard",
			Priority = ThreadPriority.Highest
		}).Start();
		if (!ready.Wait(TimeSpan.FromSeconds(2L)))
		{
			Log.Warn("Melora lock: the input guard's thread is slow to start");
		}
		Log.Info($"Melora lock: input guarded ({policy.HeldAtStart} keys held from the shortcut)");
	}

	public void Stop()
	{
		if (active)
		{
			active = false;
			if (threadId != 0)
			{
				LockNative.PostThreadMessage(threadId, 18u, 0, 0);
			}
			thread?.Join(TimeSpan.FromSeconds(1L));
			thread = null;
			threadId = 0u;
			Log.Info("Melora lock: input released");
		}
	}

	private unsafe nint KeyboardHook(int code, nint wParam, nint lParam)
	{
		if (code < 0 || !active)
		{
			return LockNative.CallNextHookEx(0, code, wParam, lParam);
		}
		try
		{
			if ((((LockNative.KBDLLHOOKSTRUCT*)lParam)->flags & 0x10) != 0 && ((LockNative.KBDLLHOOKSTRUCT*)lParam)->dwExtraInfo == 1313622833)
			{
				return LockNative.CallNextHookEx(0, code, wParam, lParam);
			}
			long num = wParam;
			bool flag = ((num == 256 || num == 260) ? true : false);
			bool down = flag;
			long tickCount = Environment.TickCount64;
			if (((LockNative.KBDLLHOOKSTRUCT*)lParam)->vkCode == 27)
			{
				OverlayCheck();
			}
			bool num2 = Waiting(tickCount);
			InputVerdict inputVerdict = policy.Key((int)((LockNative.KBDLLHOOKSTRUCT*)lParam)->vkCode, down, tickCount, Native.GetForegroundWindow());
			if (!num2 && policy.Grace.Active(tickCount))
			{
				Log.Info("Melora lock: a screenshot — waiting for its overlay, whose clicks and Esc go to it");
			}
			if (policy.MaskFirst)
			{
				SendMask();
			}
			switch (inputVerdict)
			{
			case InputVerdict.Pass:
				return LockNative.CallNextHookEx(0, code, wParam, lParam);
			case InputVerdict.Touch:
				Touch();
				break;
			case InputVerdict.Tap:
				Tap();
				break;
			}
			return 1;
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: a key", e);
			Touch();
			return 1;
		}
	}

	private unsafe nint MouseHook(int code, nint wParam, nint lParam)
	{
		if (code < 0 || !active)
		{
			return LockNative.CallNextHookEx(0, code, wParam, lParam);
		}
		try
		{
			uint num = (uint)wParam;
			bool flag;
			switch (num)
			{
			case 512u:
				return LockNative.CallNextHookEx(0, code, wParam, lParam);
			case 513u:
			case 516u:
			case 519u:
			case 522u:
			case 523u:
			case 526u:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			bool flag2 = flag;
			switch (num)
			{
			case 514u:
			case 517u:
			case 520u:
			case 524u:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag && swallowedButtons > 0)
			{
				swallowedButtons--;
				return 1;
			}
			if (!flag2)
			{
				return LockNative.CallNextHookEx(0, code, wParam, lParam);
			}
			nint num2 = LockNative.WindowFromPoint(((LockNative.MSLLHOOKSTRUCT*)lParam)->pt);
			nint num3 = ((num2 == 0) ? 0 : LockNative.GetAncestor(num2, 2u));
			flag = ((num == 522 || num == 526) ? true : false);
			if (flag && ours.ContainsKey(num3))
			{
				if (num == 522)
				{
					try
					{
						Wheel?.Invoke(num3, ((LockNative.MSLLHOOKSTRUCT*)lParam)->pt.X, ((LockNative.MSLLHOOKSTRUCT*)lParam)->pt.Y, (short)(((LockNative.MSLLHOOKSTRUCT*)lParam)->mouseData >> 16));
					}
					catch (Exception e)
					{
						Log.Error("Melora lock: wheel", e);
					}
				}
				return 1;
			}
			long tickCount = Environment.TickCount64;
			OverlayCheck();
			Waiting(tickCount);
			bool flag3 = ours.ContainsKey(num3);
			if (policy.Mouse(flag3 && num == 513, flag3, tickCount) == InputVerdict.Pass)
			{
				return LockNative.CallNextHookEx(0, code, wParam, lParam);
			}
			if ((num != 522 && num != 526) || 1 == 0)
			{
				swallowedButtons++;
			}
			if (policy.WinDown || policy.AltDown)
			{
				SendMask();
			}
			Touch();
			return 1;
		}
		catch (Exception e2)
		{
			Log.Error("Melora lock: a click", e2);
			Touch();
			return 1;
		}
	}

	private void ForegroundChanged(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time)
	{
		if (!active || obj != 0)
		{
			return;
		}
		try
		{
			long tickCount = Environment.TickCount64;
			bool flag = Waiting(tickCount);
			bool flag2 = policy.Grace.Overlay != 0;
			policy.Grace.Foreground(hwnd, tickCount);
			bool flag3 = policy.Grace.Active(tickCount);
			if (flag && !flag3)
			{
				Log.Info("Melora lock: the screenshot's overlay went");
			}
			else if (!flag && flag3)
			{
				Log.Info("Melora lock: the screenshot's overlay came late (" + DisplayNative.ClassOf(hwnd) + ") — its clicks and Esc go to it");
			}
			else if (flag3 && !flag2 && policy.Grace.Overlay != 0)
			{
				Log.Info("Melora lock: the screenshot's overlay is in front (" + DisplayNative.ClassOf(hwnd) + ")");
			}
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: the front window", e);
		}
	}

	private bool Waiting(long now)
	{
		bool begun = policy.Grace.Begun;
		bool flag = policy.Grace.Active(now);
		if (begun && !flag && policy.Grace.EndedWithNoOverlay)
		{
			Log.Info("Melora lock: no screenshot overlay came — Esc and clicks act on Melora Lock again");
		}
		return flag;
	}

	private void OverlayCheck()
	{
		nint overlay = policy.Grace.Overlay;
		if (overlay != 0 && (!Native.IsWindow(overlay) || !Native.IsWindowVisible(overlay)))
		{
			policy.Grace.OverlayGone();
		}
	}

	private unsafe void SendMask()
	{
		LockNative.INPUT* ptr = stackalloc LockNative.INPUT[2];
		for (int i = 0; i < 2; i++)
		{
			ptr[i] = default(LockNative.INPUT);
			ptr[i].type = 1u;
			ptr[i].u.ki.wVk = 232;
			ptr[i].u.ki.dwFlags = ((i != 0) ? 2u : 0u);
			ptr[i].u.ki.dwExtraInfo = 1313622833u;
		}
		if (LockNative.SendInput(2u, ptr, sizeof(LockNative.INPUT)) != 2 && !maskFailed)
		{
			maskFailed = true;
			Log.Warn($"Melora lock: the masking key wasn't sent ({Marshal.GetLastPInvokeError()}) — a lone Win may open Start");
		}
	}

	private void Touch()
	{
		try
		{
			Touched?.Invoke();
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: touch", e);
		}
	}

	private void Tap()
	{
		try
		{
			Tapped?.Invoke(Environment.TickCount64);
		}
		catch (Exception e)
		{
			Log.Error("Melora lock: tap", e);
			Touch();
		}
	}

	public void Dispose()
	{
		Stop();
	}
}
