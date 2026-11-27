using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Melora.Diagnostics;
using Melora.Island;
using Melora.Platform;
using Windows.System;

namespace Melora.App;

internal sealed class FullScreenWatch : NativeWindow
{
	private sealed class Member(Action foreground, Action changed) : IDisposable
	{
		public Action Foreground { get; } = foreground;

		public Action Changed { get; } = changed;

		public void Dispose()
		{
			Leave(this);
		}
	}

	private static FullScreenWatch? shared;

	private static readonly List<Member> members = new List<Member>();

	private static readonly uint TaskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

	private static readonly uint AppBarMessage = Native.RegisterWindowMessage("Melora.FullScreenAppBar");

	private const uint ABM_NEW = 0u;

	private const uint ABM_REMOVE = 1u;

	private const uint ABN_FULLSCREENAPP = 2u;

	private const uint WINEVENT_OUTOFCONTEXT = 0u;

	private readonly Native.WinEventProc proc;

	private nint foregroundHook;

	private nint moveHook;

	private int moveProcess;

	private bool appBar;

	private readonly DispatcherQueueTimer soon;

	private readonly DispatcherQueueTimer later;

	public static IDisposable Join(Action foreground, Action changed)
	{
		Member member = new Member(foreground, changed);
		members.Add(member);
		if (shared == null)
		{
			shared = new FullScreenWatch();
		}
		return member;
	}

	private static void Leave(Member m)
	{
		if (members.Remove(m) && members.Count <= 0)
		{
			shared?.Dispose();
			shared = null;
		}
	}

	private FullScreenWatch()
	{
		DispatcherQueue forCurrentThread = DispatcherQueue.GetForCurrentThread();
		soon = OneShot(forCurrentThread, TimeSpan.FromMilliseconds(60L), delegate
		{
			Tell(foreground: false);
		});
		later = OneShot(forCurrentThread, FullScreenRule.SecondLook, delegate
		{
			Tell(foreground: false);
		});
		Create("Melora.FullScreenWatch", 128u, 0u, 0, 0, 0, 0, "Melora full screen");
		proc = delegate(nint _, uint ev, nint hwnd, int obj, int child, uint _, uint _)
		{
			if (ev != 32779 || (hwnd != 0 && obj == 0 && child == 0))
			{
				Guard.Run("full screen: event", delegate
				{
					Heard(ev, hwnd, obj, child);
				});
			}
		};
		foregroundHook = Native.SetWinEventHook(3u, 3u, 0, proc, 0u, 0u, 0u);
		if (foregroundHook == 0)
		{
			Log.Warn("full screen: the foreground hook couldn't be set");
		}
		FollowFront();
		RegisterAppBar();
	}

	private static DispatcherQueueTimer OneShot(DispatcherQueue queue, TimeSpan after, Action tick)
	{
		DispatcherQueueTimer t = queue.CreateTimer();
		t.Interval = after;
		t.IsRepeating = false;
		t.Tick += delegate
		{
			t.Stop();
			Guard.Run("full screen: a look", tick);
		};
		return t;
	}

	private void Heard(uint ev, nint hwnd, int obj, int child)
	{
		nint foregroundWindow = Native.GetForegroundWindow();
		if (FullScreenRule.Matters(ev, hwnd, obj, child, foregroundWindow))
		{
			if (ev == 3)
			{
				FollowFront();
				Tell(foreground: true);
			}
			else if (!soon.IsRunning)
			{
				soon.Start();
			}
			Later();
		}
	}

	private void FollowFront()
	{
		nint foregroundWindow = Native.GetForegroundWindow();
		int processId = 0;
		if (foregroundWindow != 0)
		{
			Native.GetWindowThreadProcessId(foregroundWindow, out processId);
		}
		if (processId != moveProcess || (moveHook == 0 && processId != 0))
		{
			if (moveHook != 0)
			{
				Native.UnhookWinEvent(moveHook);
			}
			moveHook = 0;
			moveProcess = processId;
			if (processId != 0)
			{
				moveHook = Native.SetWinEventHook(32779u, 32779u, 0, proc, (uint)processId, 0u, 0u);
			}
		}
	}

	private void Later()
	{
		later.Stop();
		later.Start();
	}

	private static void Tell(bool foreground)
	{
		Member[] array = members.ToArray();
		foreach (Member member in array)
		{
			Guard.Run("full screen: an island", foreground ? member.Foreground : member.Changed);
		}
	}

	private void RegisterAppBar()
	{
		Native.APPBARDATA data = new Native.APPBARDATA
		{
			cbSize = Marshal.SizeOf<Native.APPBARDATA>(),
			hWnd = base.Handle,
			uCallbackMessage = AppBarMessage
		};
		appBar = Native.SHAppBarMessage(0u, ref data) != 0;
		if (!appBar)
		{
			Log.Info("full screen: the shell took no appbar (window events still tell)");
		}
	}

	private void RemoveAppBar()
	{
		if (appBar)
		{
			Native.APPBARDATA data = new Native.APPBARDATA
			{
				cbSize = Marshal.SizeOf<Native.APPBARDATA>(),
				hWnd = base.Handle
			};
			Native.SHAppBarMessage(1u, ref data);
			appBar = false;
		}
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		if (msg == AppBarMessage)
		{
			if ((int)wParam == 2)
			{
				if (!soon.IsRunning)
				{
					soon.Start();
				}
				Later();
			}
			return 0;
		}
		if (msg == TaskbarCreated)
		{
			appBar = false;
			RegisterAppBar();
			Later();
			return 0;
		}
		return null;
	}

	public override void Dispose()
	{
		soon.Stop();
		later.Stop();
		if (foregroundHook != 0)
		{
			Native.UnhookWinEvent(foregroundHook);
		}
		if (moveHook != 0)
		{
			Native.UnhookWinEvent(moveHook);
		}
		foregroundHook = (moveHook = 0);
		RemoveAppBar();
		base.Dispose();
	}
}
