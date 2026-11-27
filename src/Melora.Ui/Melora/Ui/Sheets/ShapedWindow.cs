using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Melora.Diagnostics;

namespace Melora.Ui.Sheets;

internal static class ShapedWindow
{
	internal struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	internal struct POINT
	{
		public int X;

		public int Y;
	}

	private const int GWL_STYLE = -16;

	private const int GWL_EXSTYLE = -20;

	private const long WS_POPUP = 2147483648L;

	private const long WS_CAPTION = 12582912L;

	private const long WS_THICKFRAME = 262144L;

	private const long WS_SYSMENU = 524288L;

	private const long WS_MINIMIZEBOX = 131072L;

	private const long WS_MAXIMIZEBOX = 65536L;

	private const long WS_EX_DLGMODALFRAME = 1L;

	private const long WS_EX_WINDOWEDGE = 256L;

	private const long WS_EX_CLIENTEDGE = 512L;

	private const long WS_EX_STATICEDGE = 131072L;

	private const uint SWP_NOSIZE = 1u;

	private const uint SWP_NOMOVE = 2u;

	private const uint SWP_NOZORDER = 4u;

	private const uint SWP_NOACTIVATE = 16u;

	private const uint SWP_FRAMECHANGED = 32u;

	private const uint SWP_NOOWNERZORDER = 512u;

	public static void Frameless(nint hwnd)
	{
		if (hwnd == 0)
		{
			return;
		}
		try
		{
			long windowLongPtr = GetWindowLongPtr(hwnd, -16);
			long windowLongPtr2 = GetWindowLongPtr(hwnd, -20);
			long num = (windowLongPtr & -13565953) | 0x80000000u;
			long num2 = windowLongPtr2 & -131842;
			if (num != windowLongPtr || num2 != windowLongPtr2)
			{
				SetWindowLongPtr(hwnd, -16, (nint)num);
				SetWindowLongPtr(hwnd, -20, (nint)num2);
				SetWindowPos(hwnd, 0, 0, 0, 0, 0, 567u);
			}
			int value = 1;
			DwmSetWindowAttribute(hwnd, 2, ref value, 4);
			int value2 = 1;
			DwmSetWindowAttribute(hwnd, 33, ref value2, 4);
			int value3 = -2;
			DwmSetWindowAttribute(hwnd, 34, ref value3, 4);
		}
		catch (Exception ex)
		{
			Log.Warn("ui: a shaped window kept its frame: " + ex.Message);
		}
	}

	public static Action Guarded(string what, Action action)
	{
		return delegate
		{
			try
			{
				action();
			}
			catch (Exception e)
			{
				Log.Error("ui: " + what, e);
			}
		};
	}

	public static void SetRegion(nint hwnd, nint region)
	{
		if (region != 0 && (hwnd == 0 || SetWindowRgn(hwnd, region, redraw: true) == 0))
		{
			DeleteObject(region);
		}
	}

	internal static string Describe(nint hwnd)
	{
		long windowLongPtr = GetWindowLongPtr(hwnd, -16);
		long windowLongPtr2 = GetWindowLongPtr(hwnd, -20);
		GetWindowRect(hwnd, out var rect);
		GetClientRect(hwnd, out var rect2);
		POINT point = default(POINT);
		ClientToScreen(hwnd, ref point);
		return $"style 0x{windowLongPtr:X8}, ex 0x{windowLongPtr2:X8}, window {rect.Left},{rect.Top} {rect.Right - rect.Left}x{rect.Bottom - rect.Top}, client {rect2.Right}x{rect2.Bottom} at +{point.X - rect.Left},+{point.Y - rect.Top}";
	}

	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", ExactSpelling = true)]
	private static extern long GetWindowLongPtr(nint hwnd, int index);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", ExactSpelling = true)]
	private static extern nint SetWindowLongPtr(nint hwnd, int index, nint value);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags)
	{
		return __PInvoke(hwnd, after, x, y, cx, cy, flags) != 0;
		[DllImport("user32.dll", EntryPoint = "SetWindowPos", ExactSpelling = true)]
		static extern int __PInvoke(nint __hwnd_native, nint __after_native, int __x_native, int __y_native, int __cx_native, int __cy_native, uint __flags_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal unsafe static bool GetWindowRect(nint hwnd, out RECT rect)
	{
		rect = default(RECT);
		int num;
		fixed (RECT* _rect_native = &rect)
		{
			num = __PInvoke(hwnd, _rect_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetWindowRect", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, RECT* __rect_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private unsafe static bool GetClientRect(nint hwnd, out RECT rect)
	{
		rect = default(RECT);
		int num;
		fixed (RECT* _rect_native = &rect)
		{
			num = __PInvoke(hwnd, _rect_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetClientRect", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, RECT* __rect_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private unsafe static bool ClientToScreen(nint hwnd, ref POINT point)
	{
		int num;
		fixed (POINT* _point_native = &point)
		{
			num = __PInvoke(hwnd, _point_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "ClientToScreen", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, POINT* __point_native);
	}

	[SkipLocalsInit]
	private unsafe static int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size)
	{
		int result;
		fixed (int* _value_native = &value)
		{
			result = __PInvoke(hwnd, attribute, _value_native, size);
		}
		return result;
		[DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, int __attribute_native, int* __value_native, int __size_native);
	}

	[SkipLocalsInit]
	private static int SetWindowRgn(nint hwnd, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw)
	{
		int _redraw_native = (redraw ? 1 : 0);
		return __PInvoke(hwnd, region, _redraw_native);
		[DllImport("user32.dll", EntryPoint = "SetWindowRgn", ExactSpelling = true)]
		static extern int __PInvoke(nint __hwnd_native, nint __region_native, int __redraw_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static bool DeleteObject(nint handle)
	{
		return __PInvoke(handle) != 0;
		[DllImport("gdi32.dll", EntryPoint = "DeleteObject", ExactSpelling = true)]
		static extern int __PInvoke(nint __handle_native);
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	internal static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int widthEllipse, int heightEllipse);

	[DllImport("gdi32.dll", ExactSpelling = true)]
	internal static extern int CombineRgn(nint destination, nint source1, nint source2, int mode);

	[SkipLocalsInit]
	internal unsafe static nint CreatePolygonRgn([In] POINT[] points, int count, int fillMode)
	{
		nint result;
		fixed (POINT* ptr = &ArrayMarshaller<POINT, POINT>.ManagedToUnmanagedIn.GetPinnableReference(points))
		{
			void* _points_native = ptr;
			result = __PInvoke((POINT*)_points_native, count, fillMode);
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "CreatePolygonRgn", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(POINT* __points_native, int __count_native, int __fillMode_native);
	}
}
