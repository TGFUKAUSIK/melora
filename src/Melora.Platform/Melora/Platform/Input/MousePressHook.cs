using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Platform.Lock;

namespace Melora.Platform.Input;

public sealed partial class MousePressHook : IDisposable
{
	private const uint WM_SYNC = 32817u;

	private readonly Action<int, int> pressed;

	private readonly LockNative.HookProc proc;

	private Thread? thread;

	private uint threadId;

	private nint hook;

	private volatile bool want;

	private bool disposed;

	public bool On
	{
		get
		{
			return want;
		}
		set
		{
			if (want == value || disposed)
			{
				return;
			}
			want = value;
			if (thread == null)
			{
				Start();
				return;
			}
			Thread.MemoryBarrier();
			uint num = Volatile.Read(in threadId);
			if (num != 0 && !LockNative.PostThreadMessage(num, 32817u, 0, 0))
			{
				Log.Warn("island clicks: the hook thread couldn't be told");
			}
		}
	}

	public MousePressHook(Action<int, int> pressed)
	{
		this.pressed = pressed;
		proc = Callback;
	}

	private void Start()
	{
		ManualResetEventSlim ready = new ManualResetEventSlim();
		try
		{
			thread = new Thread((ThreadStart)delegate
			{
				Run(ready);
			})
			{
				IsBackground = true,
				Name = "Melora.Island-clicks",
				Priority = ThreadPriority.AboveNormal
			};
			thread.Start();
			if (!ready.Wait(2000))
			{
				Log.Warn("island clicks: the hook thread was slow to start");
			}
		}
		finally
		{
			if (ready != null)
			{
				((IDisposable)ready).Dispose();
			}
		}
	}

	private void Run(ManualResetEventSlim ready)
	{
		PeekMessage(out var _, 0, 0u, 0u, 0u);
		Interlocked.Exchange(ref threadId, LockNative.GetCurrentThreadId());
		try
		{
			ready.Set();
		}
		catch (ObjectDisposedException)
		{
		}
		Sync();
		Native.MSG m2;
		while (Native.GetMessage(out m2, 0, 0u, 0u) > 0)
		{
			if (m2.message == 32817)
			{
				Sync();
			}
		}
		Unhook();
	}

	private void Sync()
	{
		if (want && hook == 0)
		{
			hook = LockNative.SetWindowsHookEx(14, proc, Native.GetModuleHandle(null), 0u);
			if (hook == 0)
			{
				Log.Warn($"island clicks: the mouse hook didn't take ({Marshal.GetLastPInvokeError()})");
			}
		}
		else if (!want && hook != 0)
		{
			Unhook();
		}
	}

	private void Unhook()
	{
		if (hook != 0)
		{
			LockNative.UnhookWindowsHookEx(hook);
		}
		hook = 0;
	}

	private nint Callback(int code, nint wParam, nint lParam)
	{
		bool flag = code >= 0;
		if (flag)
		{
			bool flag2;
			switch ((uint)wParam)
			{
			case 513u:
			case 516u:
			case 519u:
			case 523u:
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		if (flag)
		{
			try
			{
				LockNative.MSLLHOOKSTRUCT mSLLHOOKSTRUCT = Marshal.PtrToStructure<LockNative.MSLLHOOKSTRUCT>(lParam);
				pressed(mSLLHOOKSTRUCT.pt.X, mSLLHOOKSTRUCT.pt.Y);
			}
			catch (Exception e)
			{
				try
				{
					Log.Error("island clicks: hook", e);
				}
				catch (Exception)
				{
				}
			}
		}
		return LockNative.CallNextHookEx(hook, code, wParam, lParam);
	}

	public void Dispose()
	{
		if (!disposed)
		{
			disposed = true;
			want = false;
			Thread.MemoryBarrier();
			uint num = Volatile.Read(in threadId);
			if (num != 0)
			{
				LockNative.PostThreadMessage(num, 18u, 0, 0);
			}
			thread?.Join(1000);
			thread = null;
		}
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool PeekMessage(out Native.MSG m, nint h, uint min, uint max, uint remove)
	{
		m = default(Native.MSG);
		int num;
		fixed (Native.MSG* _m_native = &m)
		{
			num = __PInvoke(_m_native, h, min, max, remove);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "PeekMessageW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(Native.MSG* __m_native, nint __h_native, uint __min_native, uint __max_native, uint __remove_native);
	}
}
