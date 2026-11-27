using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Media;
using Melora.Platform.Audio;
using Melora.Platform.Shell;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Melora.Platform;

public static class AppIcons
{
	public sealed record Icon(int Size, byte[] Pixels);

	private struct BITMAPINFOHEADER
	{
		public int biSize;

		public int biWidth;

		public int biHeight;

		public short biPlanes;

		public short biBitCount;

		public int biCompression;

		public int biSizeImage;

		public int biXPelsPerMeter;

		public int biYPelsPerMeter;

		public int biClrUsed;

		public int biClrImportant;
	}

	private struct ICONINFO
	{
		public int fIcon;

		public int xHotspot;

		public int yHotspot;

		public nint hbmMask;

		public nint hbmColor;
	}

	private static readonly Dictionary<string, string> exes = new Dictionary<string, string>
	{
		["Chrome"] = "chrome.exe",
		["Edge"] = "msedge.exe",
		["Firefox"] = "firefox.exe",
		["Brave"] = "brave.exe",
		["Opera"] = "opera.exe",
		["Vivaldi"] = "vivaldi.exe",
		["Arc"] = "Arc.exe",
		["Yandex"] = "browser.exe"
	};

	public const int Largest = 256;

	private static readonly ConcurrentDictionary<string, Lazy<Task<byte[]?>>> tiles = new ConcurrentDictionary<string, Lazy<Task<byte[]>>>(StringComparer.OrdinalIgnoreCase);

	private static readonly ConcurrentDictionary<string, byte> unfound = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

	public static Icon? ForBrowser(string app, int size)
	{
		if (!exes.TryGetValue(app, out string value))
		{
			return null;
		}
		string text = null;
		RegistryKey[] array = new RegistryKey[2]
		{
			Registry.CurrentUser,
			Registry.LocalMachine
		};
		for (int i = 0; i < array.Length; i++)
		{
			using RegistryKey registryKey = array[i].OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\App Paths\\" + value);
			if (registryKey?.GetValue(null) is string text2 && File.Exists(text2.Trim('"')))
			{
				text = text2.Trim('"');
				break;
			}
		}
		if (text != null)
		{
			return FromFile(text, size);
		}
		return null;
	}

	public unsafe static Icon? FromFile(string path, int size)
	{
		if (SHDefExtractIcon(path, 0, 0u, out var large, out var small, (uint)(size | 0x100000)) != 0 || large == 0)
		{
			return null;
		}
		try
		{
			if (!GetIconInfo(large, out var info))
			{
				return null;
			}
			try
			{
				BITMAPINFOHEADER info2 = new BITMAPINFOHEADER
				{
					biSize = sizeof(BITMAPINFOHEADER),
					biWidth = size,
					biHeight = -size,
					biPlanes = 1,
					biBitCount = 32
				};
				byte[] array = new byte[size * size * 4];
				nint dC = GetDC(0);
				fixed (byte* bits = array)
				{
					GetDIBits(dC, info.hbmColor, 0u, (uint)size, bits, ref info2, 0u);
				}
				ReleaseDC(0, dC);
				for (int i = 0; i < array.Length; i += 4)
				{
					int num = array[i + 3];
					array[i] = (byte)(array[i] * num / 255);
					array[i + 1] = (byte)(array[i + 1] * num / 255);
					array[i + 2] = (byte)(array[i + 2] * num / 255);
				}
				return new Icon(size, array);
			}
			finally
			{
				Native.DeleteObject(info.hbmColor);
				Native.DeleteObject(info.hbmMask);
			}
		}
		finally
		{
			Native.DestroyIcon(large);
			if (small != 0)
			{
				Native.DestroyIcon(small);
			}
		}
	}

	[SkipLocalsInit]
	private static unsafe int SHDefExtractIcon(string file, int index, uint flags, out nint large, out nint small, uint size)
	{
		large = 0;
		small = 0;
		int result;
		fixed (nint* _small_native = &small)
		{
			fixed (nint* _large_native = &large)
			{
				fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(file))
				{
					void* _file_native = ptr;
					result = __PInvoke((ushort*)_file_native, index, flags, _large_native, _small_native, size);
				}
			}
		}
		return result;
		[DllImport("shell32.dll", EntryPoint = "SHDefExtractIconW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(ushort* __file_native, int __index_native, uint __flags_native, nint* __large_native, nint* __small_native, uint __size_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool GetIconInfo(nint icon, out ICONINFO info)
	{
		info = default(ICONINFO);
		int num;
		fixed (ICONINFO* _info_native = &info)
		{
			num = __PInvoke(icon, _info_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "GetIconInfo", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __icon_native, ICONINFO* __info_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetDC(nint h);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern int ReleaseDC(nint h, nint dc);

	[SkipLocalsInit]
	private static unsafe int GetDIBits(nint dc, nint bitmap, uint start, uint lines, byte* bits, ref BITMAPINFOHEADER info, uint usage)
	{
		int result;
		fixed (BITMAPINFOHEADER* _info_native = &info)
		{
			result = __PInvoke(dc, bitmap, start, lines, bits, _info_native, usage);
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "GetDIBits", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __dc_native, nint __bitmap_native, uint __start_native, uint __lines_native, byte* __bits_native, BITMAPINFOHEADER* __info_native, uint __usage_native);
	}

	public static Task<byte[]?> TileAsync(string aumid, string app)
	{
		return tiles.GetOrAdd(aumid, (string id) => new Lazy<Task<byte[]>>(() => Task.Run(() => MakeTileAsync(id, app)))).Value;
	}

	private static async Task<byte[]?> MakeTileAsync(string aumid, string app)
	{
		byte[] png = null;
		try
		{
			(int, int, byte[])? tuple = ForPlayer(aumid, app);
			if (tuple.HasValue)
			{
				(int Width, int Height, byte[] Pixels) icon = tuple.GetValueOrDefault();
				png = await PngAsync(AppIconTile.Make(icon.Width, icon.Height, icon.Pixels), 512);
				Log.Info($"not music: {app}'s icon, {icon.Width}×{icon.Height}, drawn at {AppIconTile.DrawnSide(icon.Width, icon.Height, icon.Pixels)}");
			}
			else if (unfound.TryAdd(aumid, 0))
			{
				Log.Info("not music: no icon found for " + aumid + " (no cover shows)");
			}
		}
		catch (Exception e)
		{
			Log.Warn("not music: " + app + "'s icon", e);
		}
		if (png == null)
		{
			tiles.TryRemove(aumid, out Lazy<Task<byte[]>> _);
		}
		return png;
	}

	public static (int Width, int Height, byte[] Pixels)? ForPlayer(string aumid, string app, int size = 256)
	{
		if (!aumid.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			(int, int, byte[])? tuple = ShellFiles.Picture("shell:AppsFolder\\" + aumid, size, iconOnly: true);
			if (tuple.HasValue)
			{
				return tuple.GetValueOrDefault();
			}
		}
		uint num = PlayerProcess.Find(aumid, app);
		if (num != 0)
		{
			string text = AppIdentity.ImagePath(num);
			if (text != null)
			{
				(int, int, byte[])? tuple = ShellFiles.Picture(text, size, iconOnly: true);
				if (tuple.HasValue)
				{
					return tuple.GetValueOrDefault();
				}
			}
		}
		return null;
	}

	public static async Task<byte[]> PngAsync(byte[] pixels, int side)
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
		obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)side, (uint)side, 96.0, 96.0, pixels);
		await obj.FlushAsync();
		byte[] bytes = new byte[stream.Size];
		stream.Seek(0uL);
		await stream.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);
		return bytes;
	}
}
