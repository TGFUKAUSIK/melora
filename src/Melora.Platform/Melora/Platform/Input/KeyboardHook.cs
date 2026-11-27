using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;

namespace Melora.Platform.Input;

public sealed partial class KeyboardHook : IDisposable
{
	private delegate nint HookProc(int code, nint wParam, nint lParam);

	private struct KBDLLHOOKSTRUCT
	{
		public uint vkCode;

		public uint scanCode;

		public uint flags;

		public uint time;

		public nuint dwExtraInfo;
	}

	private readonly object gate = new object();

	private readonly Dictionary<string, Action<KeyStroke>> listeners = new Dictionary<string, Action<KeyStroke>>();

	private readonly HashSet<int> held = new HashSet<int>();

	private Thread? thread;

	private uint threadId;

	private nint hook;

	private HookProc? proc;

	private bool paused;

	public bool Paused
	{
		get
		{
			return paused;
		}
		set
		{
			if (paused != value)
			{
				paused = value;
				bool flag;
				lock (gate)
				{
					flag = listeners.Count > 0;
				}
				Apply(flag && !paused);
			}
		}
	}

	public bool Running => thread != null;

	public void Listen(string name, Action<KeyStroke>? handler)
	{
		bool flag;
		lock (gate)
		{
			if (handler == null)
			{
				listeners.Remove(name);
			}
			else
			{
				listeners[name] = handler;
			}
			flag = listeners.Count > 0;
		}
		Apply(flag && !paused);
	}

	private void Apply(bool want)
	{
		if (want && thread == null)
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
					Name = "Melora.keys",
					Priority = ThreadPriority.AboveNormal
				};
				thread.Start();
				if (!ready.Wait(2000))
				{
					Log.Warn("keys: the hook thread was slow to start");
				}
				return;
			}
			finally
			{
				if (ready != null)
				{
					((IDisposable)ready).Dispose();
				}
			}
		}
		if (!want && thread != null)
		{
			PostThreadMessage(threadId, 18u, 0, 0);
			thread.Join(2000);
			thread = null;
			held.Clear();
		}
	}

	private void Run(ManualResetEventSlim ready)
	{
		threadId = GetCurrentThreadId();
		proc = Callback;
		hook = SetWindowsHookEx(13, proc, Native.GetModuleHandle(null), 0u);
		int lastPInvokeError = Marshal.GetLastPInvokeError();
		try
		{
			ready.Set();
		}
		catch (ObjectDisposedException)
		{
		}
		if (hook == 0)
		{
			Log.Info($"keys: the keyboard hook failed ({lastPInvokeError})");
		}
		else
		{
			Log.Info("keys: listening");
		}
		Native.MSG m;
		while (GetMessage(out m, 0, 0u, 0u) > 0)
		{
		}
		if (hook != 0)
		{
			UnhookWindowsHookEx(hook);
		}
		hook = 0;
		Log.Info("keys: stopped listening");
	}

	private nint Callback(int code, nint wParam, nint lParam)
	{
		if (code >= 0)
		{
			try
			{
				KBDLLHOOKSTRUCT kBDLLHOOKSTRUCT = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
				int num = (int)wParam;
				bool flag = ((num == 256 || num == 260) ? true : false);
				bool flag2 = flag;
				flag = ((num == 257 || num == 261) ? true : false);
				bool flag3 = flag;
				if ((flag2 || flag3) && (kBDLLHOOKSTRUCT.flags & 0x10) == 0)
				{
					int vkCode = (int)kBDLLHOOKSTRUCT.vkCode;
					bool num2 = flag2 && !held.Add(vkCode);
					if (flag3)
					{
						held.Remove(vkCode);
					}
					if (!num2)
					{
						bool flag4 = Held(17);
						bool num3 = Held(91) || Held(92);
						bool flag5 = flag4 && Held(165);
						flag = num3 || (flag4 && !flag5);
						if (!flag)
						{
							bool flag6 = (uint)(num - 260) <= 1u;
							flag = flag6 && !flag5;
						}
						bool shortcut = flag;
						Action<KeyStroke>[] array;
						lock (gate)
						{
							array = listeners.Values.ToArray();
						}
						KeyStroke obj = new KeyStroke(flag2, vkCode, shortcut);
						Action<KeyStroke>[] array2 = array;
						for (int i = 0; i < array2.Length; i++)
						{
							array2[i](obj);
						}
					}
				}
			}
			catch (Exception e)
			{
				try
				{
					Log.Error("keys: hook", e);
				}
				catch (Exception)
				{
				}
			}
		}
		return CallNextHookEx(hook, code, wParam, lParam);
	}

	private static bool Held(int vk)
	{
		return (GetAsyncKeyState(vk) & 0x8000) != 0;
	}

	public void Dispose()
	{
		lock (gate)
		{
			listeners.Clear();
		}
		Apply(want: false);
	}

	[DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", ExactSpelling = true, SetLastError = true)]
	private static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint thread);


	[DllImport("user32.dll", EntryPoint = "UnhookWindowsHookEx", ExactSpelling = true)]
	private static extern bool UnhookWindowsHookEx(nint hook);


	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint CallNextHookEx(nint hook, int code, nint w, nint l);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern short GetAsyncKeyState(int vk);

	[SkipLocalsInit]
	private static unsafe int GetMessage(out Native.MSG m, nint h, uint a, uint b)
	{
		m = default(Native.MSG);
		int result;
		fixed (Native.MSG* _m_native = &m)
		{
			result = __PInvoke(_m_native, h, a, b);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetMessageW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(Native.MSG* __m_native, nint __h_native, uint __a_native, uint __b_native);
	}

	[DllImport("user32.dll", EntryPoint = "PostThreadMessageW", ExactSpelling = true)]
	private static extern bool PostThreadMessage(uint thread, uint msg, nint w, nint l);


	[DllImport("kernel32.dll", ExactSpelling = true)]
	private static extern uint GetCurrentThreadId();
}
