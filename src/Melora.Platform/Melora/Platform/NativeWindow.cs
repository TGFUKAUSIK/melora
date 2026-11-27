using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform;

public abstract class NativeWindow : IDisposable
{
	private static readonly Dictionary<nint, NativeWindow> windows = new Dictionary<nint, NativeWindow>();

	private static readonly Native.WndProc proc = Dispatch;

	private static readonly HashSet<string> registered = new HashSet<string>();

	[ThreadStatic]
	private static NativeWindow? creating;

	public nint Handle { get; private set; }

	protected unsafe void Create(string className, uint exStyle, uint style, int x, int y, int w, int h, string title = "Melora")
	{
		if (registered.Add(className))
		{
			fixed (char* lpszClassName = className)
			{
				Native.WNDCLASSEXW c = new Native.WNDCLASSEXW
				{
					cbSize = sizeof(Native.WNDCLASSEXW),
					lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc),
					hInstance = Native.GetModuleHandle(null),
					hCursor = Native.LoadCursor(0, 32512),
					lpszClassName = lpszClassName
				};
				if (Native.RegisterClassEx(in c) == 0)
				{
					throw new InvalidOperationException($"RegisterClassEx({className}) failed: {Marshal.GetLastPInvokeError()}");
				}
			}
		}
		creating = this;
		Handle = Native.CreateWindowEx(exStyle, className, title, style, x, y, w, h, 0, 0, Native.GetModuleHandle(null), 0);
		creating = null;
		if (Handle == 0)
		{
			throw new InvalidOperationException("CreateWindowEx(" + className + ") failed");
		}
		windows[Handle] = this;
	}

	private static nint Dispatch(nint hwnd, uint msg, nint w, nint l)
	{
		if (!windows.TryGetValue(hwnd, out NativeWindow value))
		{
			if (creating == null)
			{
				return Native.DefWindowProc(hwnd, msg, w, l);
			}
			value = creating;
			value.Handle = hwnd;
		}
		long start = UiStalls.Begin();
		try
		{
			return value.OnMessage(msg, w, l) ?? Native.DefWindowProc(hwnd, msg, w, l);
		}
		catch (Exception e)
		{
			Log.Error($"window message 0x{msg:X}", e);
			return Native.DefWindowProc(hwnd, msg, w, l);
		}
		finally
		{
			UiStalls.End(start, ((NativeWindow Window, uint Msg) k) => k.Window.GetType().Name + " " + MessageName(k.Msg), (value, msg));
		}
	}

	public static string MessageName(uint msg)
	{
		if (msg >= 32768)
		{
			if (msg >= 49152)
			{
				return $"a registered message 0x{msg:X4}";
			}
			return $"WM_APP+{msg - 32768}";
		}
		if (msg < 1024)
		{
			return msg switch
			{
				15u => "WM_PAINT", 
				26u => "WM_SETTINGCHANGE", 
				126u => "WM_DISPLAYCHANGE", 
				275u => "WM_TIMER", 
				512u => "WM_MOUSEMOVE", 
				513u => "WM_LBUTTONDOWN", 
				514u => "WM_LBUTTONUP", 
				516u => "WM_RBUTTONDOWN", 
				517u => "WM_RBUTTONUP", 
				522u => "WM_MOUSEWHEEL", 
				526u => "WM_MOUSEHWHEEL", 
				536u => "WM_POWERBROADCAST", 
				537u => "WM_DEVICECHANGE", 
				675u => "WM_MOUSELEAVE", 
				736u => "WM_DPICHANGED", 
				786u => "WM_HOTKEY", 
				_ => $"0x{msg:X4}", 
			};
		}
		return $"WM_USER+{msg - 1024}";
	}

	protected abstract nint? OnMessage(uint msg, nint wParam, nint lParam);

	public virtual void Dispose()
	{
		if (Handle != 0)
		{
			windows.Remove(Handle);
			Native.DestroyWindow(Handle);
			Handle = 0;
			GC.SuppressFinalize(this);
		}
	}

	public void Abandon()
	{
		if (Handle == 0)
		{
			return;
		}
		NativeWindow value;
		bool flag = windows.TryGetValue(Handle, out value) && value == this;
		if (flag && Native.IsWindow(Handle))
		{
			Dispose();
			return;
		}
		if (flag)
		{
			windows.Remove(Handle);
		}
		Handle = 0;
		GC.SuppressFinalize(this);
	}

	public static void RunLoop()
	{
		Native.MSG m;
		while (Native.GetMessage(out m, 0, 0u, 0u) > 0)
		{
			Native.TranslateMessage(in m);
			long start = UiStalls.Begin();
			try
			{
				Native.DispatchMessage(in m);
			}
			finally
			{
				UiStalls.End(start, ((nint Hwnd, uint Msg) k) => Describe(k.Hwnd, k.Msg), (m.hwnd, m.message));
			}
		}
	}

	private static string Describe(nint hwnd, uint msg)
	{
		if (!windows.TryGetValue(hwnd, out NativeWindow value))
		{
			return "a queued step or timer (" + MessageName(msg) + ")";
		}
		return value.GetType().Name + " " + MessageName(msg);
	}
}
