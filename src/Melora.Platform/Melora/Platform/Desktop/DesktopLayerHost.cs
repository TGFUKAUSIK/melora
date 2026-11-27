using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using Melora.Desktop;
using Melora.Diagnostics;

namespace Melora.Platform.Desktop;

public static class DesktopLayerHost
{
	private delegate int EnumProc(nint h, nint l);

	public const uint ProgmanSplit = 1324u;

	private const long WS_CHILD = 1073741824L;

	private const long WS_EX_LAYERED = 524288L;

	private const long WS_EX_TRANSPARENT = 32L;

	private const uint SWP_FRAMECHANGED = 32u;

	public static DesktopWindows Look()
	{
		nint num = FindWindowW("Progman", null);
		if (num == 0)
		{
			return new DesktopWindows(0L, IconsInProgman: false, 0L, 0L, 0L);
		}
		SendMessageTimeoutW(num, 1324u, 13, 1, 0u, 1000u, out var _);
		bool iconsInProgman = FindWindowExW(num, 0, "SHELLDLL_DefView", null) != 0;
		nint num2 = FindWindowExW(num, 0, "WorkerW", null);
		nint iconsWorker = 0;
		EnumWindows(delegate(nint h, nint _)
		{
			if (FindWindowExW(h, 0, "SHELLDLL_DefView", null) != 0 && ClassOf(h) == "WorkerW")
			{
				iconsWorker = h;
				return 0;
			}
			return 1;
		}, 0);
		nint num3 = ((iconsWorker != 0) ? FindWindowExW(0, iconsWorker, "WorkerW", null) : 0);
		return new DesktopWindows(num, iconsInProgman, num2, iconsWorker, num3);
	}

	public static DesktopLayer Attach(nint hwnd, Native.RECT bounds, HackFuse fuse, bool above = false)
	{
		DesktopWindows desktopWindows = Look();
		int build = Environment.OSVersion.Version.Build;
		DesktopLayer desktopLayer;
		long num;
		if (above)
		{
			(desktopLayer, num) = DesktopTreeAbove.Choose(desktopWindows, build, fuse.Blown);
		}
		else
		{
			(desktopLayer, num) = DesktopTreeChoice.Choose(desktopWindows, build, fuse.Blown);
		}
		Log.Info($"desktop layer: {desktopLayer}{(above ? " above the icons" : "")} (progman {desktopWindows.Progman:X}, icons in progman {desktopWindows.IconsInProgman}, workers {desktopWindows.IconsWorkerW:X}/{desktopWindows.WallpaperWorkerW:X}/{desktopWindows.ProgmanWorkerW:X}{(fuse.Blown ? ", fuse blown" : "")})");
		if (desktopLayer != DesktopLayer.Bottom)
		{
			fuse.Arm();
			try
			{
				long num2 = Native.GetWindowLongPtr(hwnd, -16);
				Native.SetWindowLongPtr(hwnd, -16, (nint)((num2 & -2147483649L) | 0x40000000));
				if (SetParent(hwnd, (nint)num) == 0 && Marshal.GetLastPInvokeError() != 0)
				{
					throw new InvalidOperationException($"SetParent failed ({Marshal.GetLastPInvokeError()})");
				}
				Native.SetWindowLongPtr(hwnd, -16, (nint)DesktopLayerPlace.ChildStyle(Native.GetWindowLongPtr(hwnd, -16), above));
				GetWindowRect((nint)num, out var r);
				(int X, int Y) tuple3 = DesktopLayerPlace.InParent(bounds.Left, bounds.Top, r.Left, r.Top);
				int item = tuple3.X;
				int item2 = tuple3.Y;
				nint num3 = ((!above && desktopLayer == DesktopLayer.Raised) ? FindWindowExW((nint)num, 0, "SHELLDLL_DefView", null) : 0);
				bool flag = above || num3 != 0;
				Native.SetWindowPos(hwnd, num3, item, item2, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, (uint)(0x10 | ((!flag) ? 4 : 0) | 0x40 | 0x20));
				if (!above && ((ulong)Native.GetWindowLongPtr(hwnd, -16) & 0x4000000uL) != 0L)
				{
					Log.Warn("desktop layer: Windows kept WS_CLIPSIBLINGS — Melora's windows under this one may be clipped away");
				}
				if (GetParent(hwnd) != (nint)num)
				{
					throw new InvalidOperationException("the desktop didn't take the window");
				}
				fuse.Held();
				return desktopLayer;
			}
			catch (Exception ex)
			{
				Log.Warn($"desktop layer {desktopLayer} failed, falling back to the bottom: {ex.Message}");
				Detach(hwnd, desktopLayer);
			}
		}
		if (above)
		{
			KeepOverIcons(hwnd, bounds, desktopWindows);
			return DesktopLayer.Bottom;
		}
		nint windowLongPtr = Native.GetWindowLongPtr(hwnd, -20);
		Native.SetWindowLongPtr(hwnd, -20, (nint)((ulong)windowLongPtr | 0x80000uL | 0x20));
		SetLayeredWindowAttributes(hwnd, 0u, byte.MaxValue, 2u);
		KeepAtBottom(hwnd, bounds);
		return DesktopLayer.Bottom;
	}

	public static void KeepOverIcons(nint hwnd, Native.RECT bounds, DesktopWindows? seen = null)
	{
		DesktopWindows desktopWindows = seen ?? Look();
		nint num = (nint)((desktopWindows.IconsWorkerW != 0L) ? desktopWindows.IconsWorkerW : desktopWindows.Progman);
		if (num == 0)
		{
			KeepAtBottom(hwnd, bounds);
			return;
		}
		nint window = GetWindow(num, 3u);
		if (window == hwnd)
		{
			window = GetWindow(hwnd, 3u);
		}
		Native.SetWindowPos(hwnd, (window != 0) ? window : 1, bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, 80u);
	}

	public static void Move(nint hwnd, DesktopLayer layer, Native.RECT bounds, bool above = false)
	{
		if (layer == DesktopLayer.Bottom)
		{
			if (above)
			{
				KeepOverIcons(hwnd, bounds);
			}
			else
			{
				KeepAtBottom(hwnd, bounds);
			}
			return;
		}
		nint parent = GetParent(hwnd);
		if (parent != 0 && GetWindowRect(parent, out var r))
		{
			var (x, y) = DesktopLayerPlace.InParent(bounds.Left, bounds.Top, r.Left, r.Top);
			Native.SetWindowPos(hwnd, 0, x, y, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, 20u);
		}
	}

	public static void KeepAbove(nint hwnd, DesktopLayer layer)
	{
		if (layer != DesktopLayer.Bottom && GetParent(hwnd) != 0 && GetWindow(hwnd, 3u) != 0)
		{
			Native.SetWindowPos(hwnd, 0, 0, 0, 0, 0, 19u);
		}
	}

	public static void KeepAtBottom(nint hwnd, Native.RECT bounds)
	{
		nint num = FindWindowW("Progman", null);
		nint num2 = ((num != 0) ? GetWindow(num, 3u) : 0);
		if (num2 == hwnd)
		{
			num2 = GetWindow(hwnd, 3u);
		}
		Native.SetWindowPos(hwnd, (num2 != 0) ? num2 : 1, bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top, 80u);
	}

	public static void Detach(nint hwnd, DesktopLayer layer)
	{
		try
		{
			nint parent = GetParent(hwnd);
			Native.ShowWindow(hwnd, 0);
			if (parent != 0)
			{
				SetParent(hwnd, 0);
				nint windowLongPtr = Native.GetWindowLongPtr(hwnd, -16);
				Native.SetWindowLongPtr(hwnd, -16, (nint)(((ulong)windowLongPtr & 0xFFFFFFFFBFFFFFFFuL) | 0x80000000u));
				RedrawWindow(parent, 0, 0, 133u);
			}
			nint windowLongPtr2 = Native.GetWindowLongPtr(hwnd, -20);
			Native.SetWindowLongPtr(hwnd, -20, (nint)((long)windowLongPtr2 & -524321L));
		}
		catch (Exception ex)
		{
			Log.Warn($"desktop layer: detaching {layer}: {ex.Message}");
		}
	}

	public static bool StillAttached(nint hwnd, DesktopLayer layer)
	{
		if (IsWindow(hwnd))
		{
			if (layer != DesktopLayer.Bottom)
			{
				return GetParent(hwnd) != 0;
			}
			return true;
		}
		return false;
	}

	public static bool Orphaned(nint hwnd, DesktopLayer layer)
	{
		bool flag = IsWindow(hwnd);
		nint num = (flag ? GetParent(hwnd) : 0);
		nint num2 = FindWindowW("Progman", null);
		uint processId = 0u;
		uint processId2 = 0u;
		if (num != 0)
		{
			GetWindowThreadProcessId(num, out processId);
		}
		if (num2 != 0)
		{
			GetWindowThreadProcessId(num2, out processId2);
		}
		return DesktopLayerCheck.Orphaned(layer, flag, num, num != 0 && IsWindow(num), num2, processId, processId2);
	}

	private static string ClassOf(nint h)
	{
		StringBuilder stringBuilder = new StringBuilder(64);
		GetClassNameW(h, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	[SkipLocalsInit]
	private static unsafe nint FindWindowW(string? cls, string? name)
	{
		nint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(cls))
			{
				void* _cls_native = ptr2;
				result = __PInvoke((ushort*)_cls_native, (ushort*)_name_native);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "FindWindowW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(ushort* __cls_native, ushort* __name_native);
	}

	[SkipLocalsInit]
	private static unsafe nint FindWindowExW(nint parent, nint after, string? cls, string? name)
	{
		nint result;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
		{
			void* _name_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(cls))
			{
				void* _cls_native = ptr2;
				result = __PInvoke(parent, after, (ushort*)_cls_native, (ushort*)_name_native);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "FindWindowExW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __parent_native, nint __after_native, ushort* __cls_native, ushort* __name_native);
	}

	[SkipLocalsInit]
	private static unsafe nint SendMessageTimeoutW(nint h, uint msg, nint w, nint l, uint flags, uint timeout, out nint result)
	{
		result = 0;
		nint result2;
		fixed (nint* _result_native = &result)
		{
			result2 = __PInvoke(h, msg, w, l, flags, timeout, _result_native);
		}
		return result2;
		[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __h_native, uint __msg_native, nint __w_native, nint __l_native, uint __flags_native, uint __timeout_native, nint* __result_native);
	}

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool EnumWindows(EnumProc proc, nint l);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassNameW(nint h, StringBuilder name, int max);

	[DllImport("user32.dll", EntryPoint = "SetParent", ExactSpelling = true)]
	private static extern nint SetParent(nint child, nint parent);


	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetParent(nint h);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetWindow(nint h, uint cmd);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool GetWindowRect(nint h, out Native.RECT r)
	{
		r = default(Native.RECT);
		int num;
		fixed (Native.RECT* _r_native = &r)
		{
			num = __PInvoke(h, _r_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetWindowRect", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __h_native, Native.RECT* __r_native);
	}

	[DllImport("user32.dll", EntryPoint = "IsWindow", ExactSpelling = true)]
	private static extern bool IsWindow(nint h);


	[SkipLocalsInit]
	private static unsafe uint GetWindowThreadProcessId(nint h, out uint processId)
	{
		processId = 0u;
		uint result;
		fixed (uint* _processId_native = &processId)
		{
			result = __PInvoke(h, _processId_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(nint __h_native, uint* __processId_native);
	}

	[DllImport("user32.dll", EntryPoint = "RedrawWindow", ExactSpelling = true)]
	private static extern bool RedrawWindow(nint h, nint rect, nint rgn, uint flags);


	[DllImport("user32.dll", EntryPoint = "SetLayeredWindowAttributes", ExactSpelling = true)]
	private static extern bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags);


	public static void Lowest(nint hwnd, DesktopLayer layer)
	{
		nint parent = GetParent(hwnd);
		if (parent == 0)
		{
			return;
		}
		switch (layer)
		{
		case DesktopLayer.Classic:
			Native.SetWindowPos(hwnd, 1, 0, 0, 0, 0, 19u);
			break;
		case DesktopLayer.Raised:
		{
			nint num = FindWindowExW(parent, 0, "WorkerW", null);
			if (num != 0)
			{
				nint window = GetWindow(num, 3u);
				if (window != hwnd && window != 0)
				{
					Native.SetWindowPos(hwnd, window, 0, 0, 0, 0, 19u);
				}
			}
			break;
		}
		}
	}
}
