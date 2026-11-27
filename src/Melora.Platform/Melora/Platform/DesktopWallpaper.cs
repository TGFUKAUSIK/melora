using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Security;
using Microsoft.Win32;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Storage;
using Melora.Wallpapers;

namespace Melora.Platform;

public sealed partial class DesktopWallpaper : IDesktop, IWallpaperPosition
{
	private enum DesktopWallpaperPosition
	{
		Center,
		Tile,
		Stretch,
		Fit,
		Fill,
		Span
	}

	private struct Rect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	[ComImport]
	[Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")]
	private partial class DesktopWallpaperClass
	{
	}

	[ComImport]
	[Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IDesktopWallpaperCom
	{
		void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);

		void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitorID, [MarshalAs(UnmanagedType.LPWStr)] out string wallpaper);

		void GetMonitorDevicePathAt(uint monitorIndex, [MarshalAs(UnmanagedType.LPWStr)] out string monitorID);

		uint GetMonitorDevicePathCount();

		void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out Rect displayRect);

		void SetBackgroundColor(uint color);

		uint GetBackgroundColor();

		void SetPosition(DesktopWallpaperPosition position);

		DesktopWallpaperPosition GetPosition();

		void SetSlideshow(nint items);

		nint GetSlideshow();

		void SetSlideshowOptions(uint options, uint slideshowTick);

		void GetSlideshowOptions(out uint options, out uint slideshowTick);

		void AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string? monitorID, int direction);

		uint GetStatus();

		void Enable([MarshalAs(UnmanagedType.Bool)] bool enable);
	}

	[ComImport]
	[Guid("B63EA76D-1F85-456F-A19C-48159EFA858B")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItemArray
	{
		void BindToHandler(nint bindContext, ref Guid handler, ref Guid iid, out nint result);

		void GetPropertyStore(int flags, ref Guid iid, out nint result);

		void GetPropertyDescriptionList(nint keyType, ref Guid iid, out nint result);

		void GetAttributes(int flags, uint mask, out uint attributes);

		uint GetCount();

		IShellItem GetItemAt(uint index);

		void EnumItems(out nint items);
	}

	[ComImport]
	[Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItem
	{
		void BindToHandler(nint bindContext, ref Guid handler, ref Guid iid, out nint result);

		void GetParent(out IShellItem parent);

		[return: MarshalAs(UnmanagedType.LPWStr)]
		string GetDisplayName(uint form);

		void GetAttributes(uint mask, out uint attributes);

		void Compare(IShellItem other, uint hint, out int order);
	}

	private static readonly WallpaperRepaint repaint = new WallpaperRepaint();

	public IReadOnlyList<string> Monitors
	{
		get
		{
			IDesktopWallpaperCom desktopWallpaperCom = Create();
			try
			{
				List<string> list = new List<string>();
				list.AddRange(from m in WallpaperMonitors.MainFirst(Placed(desktopWallpaperCom))
					select m.Id);
				return new global::_003C_003Ez__ReadOnlyList<string>(list);
			}
			finally
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	public string Recorded
	{
		get
		{
			try
			{
				return (Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", null) as string) ?? "";
			}
			catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
			{
				return "";
			}
		}
	}

	public static OwnWallpaperSet? OwnSet { get; set; }

	public WallpaperPosition Position
	{
		get
		{
			IDesktopWallpaperCom desktopWallpaperCom = Create();
			try
			{
				return (WallpaperPosition)desktopWallpaperCom.GetPosition();
			}
			finally
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
		set
		{
			IDesktopWallpaperCom desktopWallpaperCom = Create();
			try
			{
				desktopWallpaperCom.SetPosition((DesktopWallpaperPosition)value);
			}
			finally
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	public bool PlainPicture
	{
		get
		{
			IDesktopWallpaperCom desktopWallpaperCom = Create();
			try
			{
				return WallpaperRepaint.PlainPicture(BackgroundKind(), (desktopWallpaperCom.GetStatus() & 2) != 0, span: false);
			}
			finally
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	private static IDesktopWallpaperCom Create()
	{
		return (IDesktopWallpaperCom)new DesktopWallpaperClass();
	}

	public IReadOnlyList<WallpaperMonitor> Placed()
	{
		IDesktopWallpaperCom desktopWallpaperCom = Create();
		try
		{
			return Placed(desktopWallpaperCom);
		}
		finally
		{
			Marshal.ReleaseComObject(desktopWallpaperCom);
		}
	}

	private static List<WallpaperMonitor> Placed(IDesktopWallpaperCom com)
	{
		uint monitorDevicePathCount = com.GetMonitorDevicePathCount();
		List<WallpaperMonitor> list = new List<WallpaperMonitor>((int)monitorDevicePathCount);
		for (uint num = 0u; num < monitorDevicePathCount; num++)
		{
			com.GetMonitorDevicePathAt(num, out string monitorID);
			try
			{
				com.GetMonitorRECT(monitorID, out var displayRect);
				list.Add(new WallpaperMonitor(monitorID, displayRect.Left, displayRect.Top, displayRect.Right - displayRect.Left, displayRect.Bottom - displayRect.Top));
			}
			catch (COMException)
			{
			}
		}
		return list;
	}

	public string Wallpaper(string? monitor = null)
	{
		IDesktopWallpaperCom desktopWallpaperCom = Create();
		try
		{
			if (monitor == null)
			{
				monitor = First(desktopWallpaperCom);
			}
			if (monitor == null)
			{
				return "";
			}
			desktopWallpaperCom.GetWallpaper(monitor, out string wallpaper);
			return wallpaper ?? "";
		}
		catch (COMException)
		{
			return "";
		}
		finally
		{
			Marshal.ReleaseComObject(desktopWallpaperCom);
		}
	}

	private static string? First(IDesktopWallpaperCom com)
	{
		return (from m in WallpaperMonitors.MainFirst(Placed(com))
			select m.Id).FirstOrDefault();
	}

	public void Set(string file, string? monitor = null)
	{
		IDesktopWallpaperCom desktopWallpaperCom = Create();
		try
		{
			desktopWallpaperCom.SetWallpaper(monitor, Path.GetFullPath(file));
		}
		finally
		{
			Marshal.ReleaseComObject(desktopWallpaperCom);
		}
	}

	private static List<(string Monitor, string To)> SetPictures(IDesktopWallpaperCom com, IReadOnlyDictionary<string, string> pictures, IReadOnlyList<(string Monitor, string To)> sets, string what)
	{
		string text = WallpaperSets.OneForAll(pictures, sets);
		if (text != null)
		{
			try
			{
				com.SetWallpaper(null, text);
				return new List<(string, string)>();
			}
			catch (COMException ex)
			{
				Log.Warn(what + ": the picture for every monitor refused, each tried on its own (" + ex.Message + ")");
			}
		}
		List<(string, string)> list = new List<(string, string)>();
		foreach (var (text2, text3) in sets)
		{
			try
			{
				com.SetWallpaper(text2, text3);
			}
			catch (COMException ex2)
			{
				Log.Warn(what + ": a monitor's picture refused (" + ex2.Message + ")");
				list.Add((text2, text3));
			}
		}
		return list;
	}

	public static void Repaint(IReadOnlyList<Native.RECT> areas)
	{
		if (areas.Count == 0)
		{
			return;
		}
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			bool flag = (desktopWallpaperCom.GetStatus() & 2) != 0;
			bool flag2 = desktopWallpaperCom.GetPosition() == DesktopWallpaperPosition.Span;
			int? num = BackgroundKind();
			if (!WallpaperRepaint.PlainPicture(num, flag, flag2))
			{
				Log.Info($"wallpaper: not set again (kind {num?.ToString(CultureInfo.InvariantCulture) ?? "not recorded"}{(flag ? ", a slideshow" : "")}{(flag2 ? ", span" : "")})");
				return;
			}
			OwnWallpaperSet ownSet = OwnSet;
			long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			List<RepaintMonitor> list = new List<RepaintMonitor>();
			uint monitorDevicePathCount = desktopWallpaperCom.GetMonitorDevicePathCount();
			for (uint num2 = 0u; num2 < monitorDevicePathCount; num2++)
			{
				desktopWallpaperCom.GetMonitorDevicePathAt(num2, out string monitorID);
				try
				{
					desktopWallpaperCom.GetMonitorRECT(monitorID, out var displayRect);
					desktopWallpaperCom.GetWallpaper(monitorID, out string wallpaper);
					string picture = ownSet?.Seen(wallpaper ?? "", monitorID, nowMs) ?? wallpaper ?? "";
					list.Add(new RepaintMonitor(monitorID, new FxRect(displayRect.Left, displayRect.Top, displayRect.Right - displayRect.Left, displayRect.Bottom - displayRect.Top), picture));
				}
				catch (COMException)
				{
				}
			}
			List<FxRect> list2 = new List<FxRect>();
			list2.AddRange(areas.Select((Native.RECT a) => new FxRect(a.Left, a.Top, a.Width, a.Height)));
			List<(string, string)> list3 = WallpaperRepaint.Sets(list, new global::_003C_003Ez__ReadOnlyList<FxRect>(list2), File.Exists);
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (RepaintMonitor item in list)
			{
				dictionary[item.Id] = item.Picture;
			}
			if (list3.Count > SetPictures(desktopWallpaperCom, dictionary, list3, "wallpaper: repaint").Count)
			{
				repaint.Repainted(Pictures(desktopWallpaperCom), Environment.TickCount64);
			}
		}
		catch (COMException ex2)
		{
			Log.Warn("wallpaper: repaint (" + ex2.Message + ")");
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	public static bool RepaintEcho()
	{
		long tickCount = Environment.TickCount64;
		if (!repaint.Recent(tickCount))
		{
			return false;
		}
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			return repaint.IsEcho(Pictures(desktopWallpaperCom), tickCount);
		}
		catch (COMException ex)
		{
			Log.Warn("wallpaper: reading the pictures (" + ex.Message + ")");
			return false;
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	private static Dictionary<string, string> Pictures(IDesktopWallpaperCom com)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		uint monitorDevicePathCount = com.GetMonitorDevicePathCount();
		for (uint num = 0u; num < monitorDevicePathCount; num++)
		{
			com.GetMonitorDevicePathAt(num, out string monitorID);
			try
			{
				com.GetMonitorRECT(monitorID, out var _);
				com.GetWallpaper(monitorID, out string wallpaper);
				dictionary[monitorID] = wallpaper ?? "";
			}
			catch (COMException)
			{
			}
		}
		return dictionary;
	}

	private static int? BackgroundKind()
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Wallpapers");
			return (registryKey?.GetValue("BackgroundType") is int value) ? new int?(value) : ((int?)null);
		}
		catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public static string? PictureAt(Native.RECT bounds)
	{
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			uint monitorDevicePathCount = desktopWallpaperCom.GetMonitorDevicePathCount();
			for (uint num = 0u; num < monitorDevicePathCount; num++)
			{
				desktopWallpaperCom.GetMonitorDevicePathAt(num, out string monitorID);
				try
				{
					desktopWallpaperCom.GetMonitorRECT(monitorID, out var displayRect);
					if (displayRect.Left != bounds.Left || displayRect.Top != bounds.Top || displayRect.Right != bounds.Right || displayRect.Bottom != bounds.Bottom)
					{
						continue;
					}
					desktopWallpaperCom.GetWallpaper(monitorID, out string wallpaper);
					return (!string.IsNullOrEmpty(wallpaper) && File.Exists(wallpaper)) ? wallpaper : null;
				}
				catch (COMException)
				{
				}
			}
			return null;
		}
		catch (Exception ex2) when (((ex2 is COMException || ex2 is InvalidCastException || ex2 is UnauthorizedAccessException || ex2 is IOException) ? 1 : 0) != 0)
		{
			Log.Warn("wallpaper: a monitor's picture (" + ex2.Message + ")");
			return null;
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	public static bool Spanned()
	{
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			return desktopWallpaperCom.GetPosition() == DesktopWallpaperPosition.Span;
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Warn("wallpaper: the position not read (" + ex.Message + ")");
			return false;
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	public static string FollowMovedPictures(Func<string, string> follow)
	{
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			if ((desktopWallpaperCom.GetStatus() & 2) != 0)
			{
				return FollowSlideshow(desktopWallpaperCom, follow);
			}
			if (DataMove.SolidColour(BackgroundKind(), RecordedPicture()))
			{
				return "the background is a solid colour: left alone";
			}
			Dictionary<string, string> pictures = Pictures(desktopWallpaperCom).ToDictionary<KeyValuePair<string, string>, string, string>((KeyValuePair<string, string> p) => p.Key, (KeyValuePair<string, string> p) => LongPath(p.Value), StringComparer.OrdinalIgnoreCase);
			IReadOnlyList<(string, string)> readOnlyList = DataMove.PicturesToFollow(pictures, follow, File.Exists);
			if (readOnlyList.Count == 0)
			{
				return "no monitor shows a picture from the old folder";
			}
			int num = readOnlyList.Count - SetPictures(desktopWallpaperCom, pictures, readOnlyList, "data: the desktop's picture not moved along").Count;
			if (num > 0)
			{
				repaint.Repainted(Pictures(desktopWallpaperCom), Environment.TickCount64);
			}
			return $"{num} of {readOnlyList.Count} monitor(s) now show the picture from {"Melora.Data"}";
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
		{
			return "IDesktopWallpaper refused (" + ex.Message + "): tried again at the next start";
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	public static string RecordedPicture()
	{
		try
		{
			return (Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", null) is string { Length: >0 } text) ? LongPath(text) : "";
		}
		catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			return "";
		}
	}

	private static string FollowSlideshow(IDesktopWallpaperCom com, Func<string, string> follow)
	{
		List<string> list = SlideshowItems(com);
		if (list == null)
		{
			return "a slideshow whose items couldn't be read: left alone";
		}
		IReadOnlyList<string> readOnlyList = DataMove.SlideshowToFollow(list, follow, (string p) => Directory.Exists(p) || File.Exists(p));
		if (readOnlyList == null)
		{
			return "a slideshow, not from the old folder: left alone";
		}
		com.GetSlideshowOptions(out var options, out var slideshowTick);
		SetSlideshow(com, readOnlyList);
		com.GetSlideshowOptions(out var options2, out var slideshowTick2);
		if (options2 != options || slideshowTick2 != slideshowTick)
		{
			com.SetSlideshowOptions(options, slideshowTick);
		}
		repaint.Repainted(Pictures(com), Environment.TickCount64);
		return "the slideshow now shows " + string.Join(", ", readOnlyList.Select(Path.GetFileName)) + " from Melora.Data";
	}

	private static List<string>? SlideshowItems(IDesktopWallpaperCom com)
	{
		nint num = 0;
		try
		{
			num = com.GetSlideshow();
			if (num == 0)
			{
				return null;
			}
			IShellItemArray shellItemArray = (IShellItemArray)Marshal.GetObjectForIUnknown(num);
			try
			{
				uint count = shellItemArray.GetCount();
				List<string> list = new List<string>((int)count);
				for (uint num2 = 0u; num2 < count; num2++)
				{
					IShellItem itemAt = shellItemArray.GetItemAt(num2);
					try
					{
						list.Add(LongPath(itemAt.GetDisplayName(2147844096u)));
					}
					finally
					{
						Marshal.ReleaseComObject(itemAt);
					}
				}
				return (list.Count > 0) ? list : null;
			}
			finally
			{
				Marshal.ReleaseComObject(shellItemArray);
			}
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
		{
			return null;
		}
		finally
		{
			if (num != 0)
			{
				Marshal.Release(num);
			}
		}
	}

	private static void SetSlideshow(IDesktopWallpaperCom com, IReadOnlyList<string> paths)
	{
		nint[] array = new nint[paths.Count];
		nint array2 = 0;
		try
		{
			for (int i = 0; i < paths.Count; i++)
			{
				uint attributesOut;
				int num = SHParseDisplayName(paths[i], 0, out array[i], 0u, out attributesOut);
				if (num < 0)
				{
					throw new COMException(paths[i] + " not found by the shell", num);
				}
			}
			int num2 = SHCreateShellItemArrayFromIDLists((uint)array.Length, array, out array2);
			if (num2 < 0)
			{
				throw new COMException("the slideshow's items not made", num2);
			}
			com.SetSlideshow(array2);
		}
		finally
		{
			if (array2 != 0)
			{
				Marshal.Release(array2);
			}
			nint[] array3 = array;
			foreach (nint num3 in array3)
			{
				if (num3 != 0)
				{
					Marshal.FreeCoTaskMem(num3);
				}
			}
		}
	}

	[SkipLocalsInit]
	private static unsafe int SHParseDisplayName(string name, nint bindContext, out nint idList, uint attributesIn, out uint attributesOut)
	{
		idList = 0;
		attributesOut = 0u;
		int result;
		fixed (uint* _attributesOut_native = &attributesOut)
		{
			fixed (nint* _idList_native = &idList)
			{
				fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(name))
				{
					void* _name_native = ptr;
					result = __PInvoke((ushort*)_name_native, bindContext, _idList_native, attributesIn, _attributesOut_native);
				}
			}
		}
		return result;
		[DllImport("shell32.dll", EntryPoint = "SHParseDisplayName", ExactSpelling = true)]
		static extern unsafe int __PInvoke(ushort* __name_native, nint __bindContext_native, nint* __idList_native, uint __attributesIn_native, uint* __attributesOut_native);
	}

	[SkipLocalsInit]
	private static unsafe int SHCreateShellItemArrayFromIDLists(uint count, [In] nint[] idLists, out nint array)
	{
		array = 0;
		int result;
		fixed (nint* _array_native = &array)
		{
			fixed (nint* ptr = &ArrayMarshaller<nint, nint>.ManagedToUnmanagedIn.GetPinnableReference(idLists))
			{
				void* _idLists_native = ptr;
				result = __PInvoke(count, (nint*)_idLists_native, _array_native);
			}
		}
		return result;
		[DllImport("shell32.dll", EntryPoint = "SHCreateShellItemArrayFromIDLists", ExactSpelling = true)]
		static extern unsafe int __PInvoke(uint __count_native, nint* __idLists_native, nint* __array_native);
	}

	public static WallpaperLayout? Layout()
	{
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			bool span = false;
			try
			{
				span = desktopWallpaperCom.GetPosition() == DesktopWallpaperPosition.Span;
			}
			catch (COMException)
			{
			}
			List<(Native.RECT, string)> list = new List<(Native.RECT, string)>();
			uint monitorDevicePathCount = desktopWallpaperCom.GetMonitorDevicePathCount();
			for (uint num = 0u; num < monitorDevicePathCount; num++)
			{
				desktopWallpaperCom.GetMonitorDevicePathAt(num, out string monitorID);
				try
				{
					desktopWallpaperCom.GetMonitorRECT(monitorID, out var displayRect);
					string text = "";
					try
					{
						desktopWallpaperCom.GetWallpaper(monitorID, out string wallpaper);
						text = wallpaper ?? "";
					}
					catch (COMException)
					{
					}
					if (text.Length > 0 && !File.Exists(text))
					{
						text = Transcoded() ?? "";
					}
					list.Add((new Native.RECT
					{
						Left = displayRect.Left,
						Top = displayRect.Top,
						Right = displayRect.Right,
						Bottom = displayRect.Bottom
					}, text));
				}
				catch (COMException)
				{
				}
			}
			return new WallpaperLayout(span, list);
		}
		catch (COMException ex4)
		{
			Log.Warn("wallpaper effects: the desktop's pictures couldn't be read (" + ex4.Message + ")");
			return null;
		}
		catch (InvalidCastException ex5)
		{
			Log.Warn("wallpaper effects: no IDesktopWallpaper (" + ex5.Message + ")");
			return null;
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	private static string? Transcoded()
	{
		InlineArray5<string> buffer = default(InlineArray5<string>);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 0) = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 1) = "Microsoft";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 2) = "Windows";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 3) = "Themes";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray5<string>, string>(ref buffer, 4) = "TranscodedWallpaper";
		string text = Path.Combine(global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray5<string>, string>(in buffer, 5));
		if (!File.Exists(text))
		{
			return null;
		}
		return text;
	}

	public static (string Line, IReadOnlyList<string> Left) KeepPicturesOutOf(IReadOnlyList<string> roots, string keep)
	{
		List<string> roots2 = roots.Select(LongPath).ToList();
		IDesktopWallpaperCom desktopWallpaperCom = null;
		try
		{
			desktopWallpaperCom = Create();
			if ((desktopWallpaperCom.GetStatus() & 2) != 0)
			{
				List<string> list = SlideshowItems(desktopWallpaperCom);
				if (list != null)
				{
					List<string> list2 = list.Where((string p) => MeloraData.ItemHolding(p) != null).ToList();
					if (list2 != null && list2.Count > 0)
					{
						return (Line: "a slideshow shows Melora's data folder: left as it is", Left: list2);
					}
				}
			}
			Dictionary<string, string> dictionary = Pictures(desktopWallpaperCom).ToDictionary<KeyValuePair<string, string>, string, string>((KeyValuePair<string, string> p) => p.Key, (KeyValuePair<string, string> p) => LongPath(p.Value), StringComparer.OrdinalIgnoreCase);
			WallpaperRescue.Plan plan = WallpaperRescue.For(dictionary, roots2, keep);
			if (plan.Sets.Count == 0)
			{
				return (Line: "no monitor shows a picture from Melora's folder", Left: Array.Empty<string>());
			}
			HashSet<string> hashSet = CopyAll(plan.Copies, keep);
			List<string> list3 = new List<string>();
			List<(string, string)> list4 = new List<(string, string)>();
			foreach (var (text, text2) in plan.Sets)
			{
				if (hashSet.Contains(text2))
				{
					list4.Add((text, text2));
				}
				else
				{
					list3.Add(dictionary[text]);
				}
			}
			List<(string, string)> list5 = SetPictures(desktopWallpaperCom, dictionary, list4, "uninstall: wallpaper — a monitor kept its picture");
			foreach (var item3 in list5)
			{
				string item = item3.Item1;
				list3.Add(dictionary[item]);
			}
			int value = list4.Count - list5.Count;
			return (Line: $"{value} of {plan.Sets.Count} monitor(s) now show the picture's copy in {keep}", Left: list3);
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
		{
			var (text3, item2) = KeepRecordedPictureOutOf(roots2, keep);
			return (Line: "IDesktopWallpaper refused (" + ex.Message + "); " + text3, Left: item2);
		}
		finally
		{
			if (desktopWallpaperCom != null)
			{
				Marshal.ReleaseComObject(desktopWallpaperCom);
			}
		}
	}

	private static (string Line, IReadOnlyList<string> Left) KeepRecordedPictureOutOf(IReadOnlyList<string> roots, string keep)
	{
		string text;
		try
		{
			text = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", null) as string;
		}
		catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			return (Line: "the recorded picture couldn't be read (" + ex.Message + ")", Left: Array.Empty<string>());
		}
		if (string.IsNullOrEmpty(text))
		{
			return (Line: "no recorded picture", Left: Array.Empty<string>());
		}
		string text2 = LongPath(text);
		WallpaperRescue.Plan plan = WallpaperRescue.For(new Dictionary<string, string> { [""] = text2 }, roots, keep);
		if (plan.Copies.Count == 0)
		{
			return (Line: "the recorded picture isn't Melora's", Left: Array.Empty<string>());
		}
		string item = plan.Copies[0].To;
		if (!CopyAll(plan.Copies, keep).Contains(item))
		{
			return (Line: "the recorded picture couldn't be copied", Left: new global::_003C_003Ez__ReadOnlySingleElementList<string>(text2));
		}
		if (!SystemParametersInfo(20u, 0u, item, 3u))
		{
			return (Line: $"SystemParametersInfo refused the copy (error {Marshal.GetLastPInvokeError()})", Left: new global::_003C_003Ez__ReadOnlySingleElementList<string>(text2));
		}
		return (Line: "the recorded picture now is its copy in " + keep, Left: Array.Empty<string>());
	}

	private static HashSet<string> CopyAll(IReadOnlyList<(string From, string To)> copies, string keep)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			Directory.CreateDirectory(keep);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Warn($"uninstall: wallpaper — {keep} couldn't be made ({ex.Message})");
			return hashSet;
		}
		foreach (var copy in copies)
		{
			string item = copy.From;
			string item2 = copy.To;
			string text = $"{item2}.{Guid.NewGuid():N}.tmp";
			try
			{
				if (!File.Exists(item))
				{
					Log.Warn("uninstall: wallpaper — " + item + " is already gone");
					continue;
				}
				File.Copy(item, text, overwrite: true);
				File.Move(text, item2, overwrite: true);
				hashSet.Add(item2);
			}
			catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				Log.Warn($"uninstall: wallpaper — {item} couldn't be copied ({ex2.Message})");
				try
				{
					File.Delete(text);
				}
				catch (Exception)
				{
				}
			}
		}
		return hashSet;
	}

	private static string LongPath(string path)
	{
		if (string.IsNullOrEmpty(path) || !path.Contains('~') || path.StartsWith("\\\\", StringComparison.Ordinal))
		{
			return path;
		}
		char[] array = new char[1024];
		string text = path;
		string text2 = "";
		for (int i = 0; i < 64; i++)
		{
			if (string.IsNullOrEmpty(text))
			{
				break;
			}
			uint longPathName = GetLongPathName(text, array, (uint)array.Length);
			if (longPathName != 0 && longPathName < array.Length)
			{
				if (text2.Length != 0)
				{
					return Path.Combine(new string(array, 0, (int)longPathName), text2);
				}
				return new string(array, 0, (int)longPathName);
			}
			string directoryName = Path.GetDirectoryName(text);
			if (string.IsNullOrEmpty(directoryName) || directoryName == text)
			{
				break;
			}
			text2 = ((text2.Length == 0) ? Path.GetFileName(text) : Path.Combine(Path.GetFileName(text), text2));
			text = directoryName;
		}
		return path;
	}

	[SkipLocalsInit]
	private static unsafe uint GetLongPathName(string shortPath, [Out] char[] longPath, uint size)
	{
		uint result;
		fixed (char* ptr = &ArrayMarshaller<char, char>.ManagedToUnmanagedIn.GetPinnableReference(longPath))
		{
			void* _longPath_native = ptr;
			fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(shortPath))
			{
				void* _shortPath_native = ptr2;
				result = __PInvoke((ushort*)_shortPath_native, (char*)_longPath_native, size);
			}
		}
		return result;
		[DllImport("kernel32.dll", EntryPoint = "GetLongPathNameW", ExactSpelling = true)]
		static extern unsafe uint __PInvoke(ushort* __shortPath_native, char* __longPath_native, uint __size_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool SystemParametersInfo(uint action, uint uiParam, string pvParam, uint winIni)
	{
		int num;
		int lastSystemError;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(pvParam))
		{
			void* _pvParam_native = ptr;
			Marshal.SetLastSystemError(0);
			num = __PInvoke(action, uiParam, (ushort*)_pvParam_native, winIni);
			lastSystemError = Marshal.GetLastSystemError();
		}
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(uint __action_native, uint __uiParam_native, ushort* __pvParam_native, uint __winIni_native);
	}
}
