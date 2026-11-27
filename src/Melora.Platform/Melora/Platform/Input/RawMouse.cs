using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;

namespace Melora.Platform.Input;

public sealed partial class RawMouse
{
	public sealed partial class Listener : IDisposable
	{
		private readonly RawMouse hub;

		internal readonly Action Report;

		internal readonly Func<bool> Wants;

		internal readonly nuint Timer;

		internal Action? Due;

		internal bool Gone;

		internal Listener(RawMouse hub, Action report, Func<bool> wants, nuint timer)
		{
			this.hub = hub;
			Report = report;
			Wants = wants;
			Timer = timer;
		}

		public void Sync()
		{
			hub.Sync();
		}

		public bool After(TimeSpan delay, Action then)
		{
			return hub.After(this, delay, then);
		}

		public void Dispose()
		{
			if (!Gone)
			{
				Gone = true;
				hub.Remove(this);
			}
		}
	}

	private struct RAWINPUTDEVICE
	{
		public ushort usUsagePage;

		public ushort usUsage;

		public uint dwFlags;

		public nint hwndTarget;
	}

	private const string ClassName = "Melora.RawMouse";

	private const uint WM_INPUT = 255u;

	private const uint WM_TIMER = 275u;

	private const uint WM_SYNC = 32820u;

	private const uint RIDEV_REMOVE = 1u;

	private const uint RIDEV_INPUTSINK = 256u;

	private static readonly nint HWND_MESSAGE = -3;

	private static readonly Native.WndProc proc = Proc;

	private static RawMouse? shared;

	private static readonly object making = new object();

	private readonly object gate = new object();

	private readonly List<Listener> listeners = new List<Listener>();

	private Thread? thread;

	private nint hwnd;

	private int threadId;

	private nuint nextTimer = 1u;

	private bool registered;

	private bool warned;

	[ThreadStatic]
	private static RawMouse? current;

	private static bool classRegistered;

	private static readonly nint DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4;

	public static RawMouse Shared
	{
		get
		{
			lock (making)
			{
				return shared ?? (shared = new RawMouse());
			}
		}
	}

	private RawMouse()
	{
	}

	public Listener Listen(Action report, Func<bool> wants)
	{
		Listener listener;
		lock (gate)
		{
			listener = new Listener(this, report, wants, nextTimer++);
			listeners.Add(listener);
		}
		if (thread == null)
		{
			Start();
		}
		return listener;
	}

	private void Remove(Listener l)
	{
		lock (gate)
		{
			listeners.Remove(l);
		}
		Sync();
	}

	private void Start()
	{
		lock (making)
		{
			if (thread != null)
			{
				return;
			}
			ManualResetEventSlim ready = new ManualResetEventSlim();
			try
			{
				thread = new Thread((ThreadStart)delegate
				{
					Run(ready);
				})
				{
					IsBackground = true,
					Name = "Melora.raw-mouse"
				};
				thread.Start();
				if (!ready.Wait(2000))
				{
					Log.Warn("raw mouse: the thread was slow to start");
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
	}

	private void Run(ManualResetEventSlim ready)
	{
		current = this;
		threadId = Environment.CurrentManagedThreadId;
		if (SetThreadDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2) == 0)
		{
			Log.Warn("raw mouse: the thread kept its DPI awareness");
		}
		nint num = 0;
		try
		{
			RegisterClass();
			num = Native.CreateWindowEx(0u, "Melora.RawMouse", "", 0u, 0, 0, 0, 0, HWND_MESSAGE, 0, Native.GetModuleHandle(null), 0);
		}
		catch (Exception e)
		{
			Log.Error("raw mouse: its window", e);
		}
		Volatile.Write(ref hwnd, num);
		try
		{
			ready.Set();
		}
		catch (ObjectDisposedException)
		{
		}
		if (num == 0)
		{
			Log.Warn("raw mouse: no window, so no mouse for the island's watch or the parallax");
			return;
		}
		SyncNow();
		Native.MSG m;
		while (Native.GetMessage(out m, 0, 0u, 0u) > 0)
		{
			Native.DispatchMessage(in m);
		}
	}

	private unsafe static void RegisterClass()
	{
		if (classRegistered)
		{
			return;
		}
		fixed (char* lpszClassName = &"Melora.RawMouse".GetPinnableReference())
		{
			Native.WNDCLASSEXW c = new Native.WNDCLASSEXW
			{
				cbSize = sizeof(Native.WNDCLASSEXW),
				lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc),
				hInstance = Native.GetModuleHandle(null),
				lpszClassName = lpszClassName
			};
			if (Native.RegisterClassEx(in c) == 0)
			{
				throw new InvalidOperationException($"RegisterClassEx({"Melora.RawMouse"}) failed: {Marshal.GetLastPInvokeError()}");
			}
		}
		classRegistered = true;
	}

	private static nint Proc(nint h, uint msg, nint w, nint l)
	{
		RawMouse rawMouse = current;
		if (rawMouse != null)
		{
			try
			{
				switch (msg)
				{
				case 255u:
					rawMouse.Reported();
					break;
				case 32820u:
					rawMouse.SyncNow();
					return 0;
				case 275u:
					rawMouse.Fired((nuint)w);
					return 0;
				}
			}
			catch (Exception e)
			{
				try
				{
					Log.Error("raw mouse", e);
				}
				catch (Exception)
				{
				}
			}
		}
		return Native.DefWindowProc(h, msg, w, l);
	}

	private Listener[] Snapshot()
	{
		lock (gate)
		{
			return listeners.ToArray();
		}
	}

	private void Reported()
	{
		if (!registered)
		{
			return;
		}
		Listener[] array = Snapshot();
		foreach (Listener listener in array)
		{
			if (!listener.Gone && listener.Wants())
			{
				try
				{
					listener.Report();
				}
				catch (Exception e)
				{
					Log.Error("raw mouse: a listener", e);
				}
			}
		}
	}

	private bool After(Listener l, TimeSpan delay, Action then)
	{
		if (l.Gone || Environment.CurrentManagedThreadId != threadId)
		{
			return false;
		}
		l.Due = then;
		if (SetTimer(hwnd, l.Timer, (uint)Math.Max(1.0, delay.TotalMilliseconds), 0) != 0)
		{
			return true;
		}
		l.Due = null;
		return false;
	}

	private void Fired(nuint id)
	{
		KillTimer(hwnd, id);
		Listener listener = Snapshot().FirstOrDefault((Listener x) => x.Timer == id);
		if (listener != null && !listener.Gone)
		{
			Action due = listener.Due;
			if (due != null)
			{
				listener.Due = null;
				due();
			}
		}
	}

	private void Sync()
	{
		if (thread != null && Environment.CurrentManagedThreadId == threadId)
		{
			SyncNow();
			return;
		}
		nint num = Volatile.Read(in hwnd);
		if (num != 0 && !Native.PostMessage(num, 32820u, 0, 0))
		{
			Log.Warn("raw mouse: its thread couldn't be told");
		}
	}

	private unsafe void SyncNow()
	{
		bool flag = Snapshot().Any((Listener l) => !l.Gone && l.Wants());
		if (flag == registered)
		{
			return;
		}
		RAWINPUTDEVICE rAWINPUTDEVICE = new RAWINPUTDEVICE
		{
			usUsagePage = 1,
			usUsage = 2,
			dwFlags = ((!flag) ? 1u : 256u),
			hwndTarget = (flag ? hwnd : 0)
		};
		if (RegisterRawInputDevices(&rAWINPUTDEVICE, 1u, (uint)sizeof(RAWINPUTDEVICE)))
		{
			registered = flag;
			return;
		}
		if (flag && !warned)
		{
			warned = true;
			Log.Warn($"raw mouse: the mouse's raw input didn't register ({Marshal.GetLastPInvokeError()})");
		}
		if (!flag)
		{
			registered = false;
		}
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool RegisterRawInputDevices(RAWINPUTDEVICE* devices, uint count, uint size)
	{
		Marshal.SetLastSystemError(0);
		int num = __PInvoke(devices, count, size);
		int lastSystemError = Marshal.GetLastSystemError();
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("user32.dll", EntryPoint = "RegisterRawInputDevices", ExactSpelling = true)]
		static extern unsafe int __PInvoke(RAWINPUTDEVICE* __devices_native, uint __count_native, uint __size_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nuint SetTimer(nint h, nuint id, uint ms, nint proc);

	[DllImport("user32.dll", EntryPoint = "KillTimer", ExactSpelling = true)]
	private static extern bool KillTimer(nint h, nuint id);


	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint SetThreadDpiAwarenessContext(nint context);
}
