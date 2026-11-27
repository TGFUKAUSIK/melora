using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Localization;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Melora.Platform.Shell;

public static class ShellFiles
{
	private readonly record struct SizeInt(int Width, int Height);

	[ComImport]
	[Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItemImageFactory
	{
		[PreserveSig]
		int GetImage(SizeInt size, int flags, out nint bitmap);
	}

	[ComImport]
	[Guid("DE5BF786-477A-11D2-839D-00C04FD918D0")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IDragSourceHelper
	{
		[PreserveSig]
		int InitializeFromBitmap(ref DragImageInfo image, nint data);
	}

	private struct DragImageInfo
	{
		public SizeInt Size;

		public SizeInt Offset;

		public nint Bitmap;

		public uint ColorKey;
	}

	private struct BitmapHeader
	{
		public int Type;

		public int Width;

		public int Height;

		public int WidthBytes;

		public ushort Planes;

		public ushort BitsPixel;

		public nint Bits;
	}

	private struct BitmapInfo
	{
		public int Size;

		public int Width;

		public int Height;

		public short Planes;

		public short BitCount;

		public int Compression;

		public int SizeImage;

		public int XPelsPerMeter;

		public int YPelsPerMeter;

		public int ClrUsed;

		public int ClrImportant;

		public int Colors;
	}

	private static readonly Dictionary<nint, (IReadOnlyList<string> Paths, string Title)> sharing = new Dictionary<nint, (IReadOnlyList<string>, string)>();

	public static (int Width, int Height, byte[] Pixels)? Picture(string path, int size, bool iconOnly = false)
	{
		nint item = 0;
		nint bitmap = 0;
		try
		{
			Guid iid = typeof(IShellItemImageFactory).GUID;
			if (SHCreateItemFromParsingName(path, 0, ref iid, out item) < 0 || item == 0)
			{
				return null;
			}
			IShellItemImageFactory shellItemImageFactory = (IShellItemImageFactory)Marshal.GetObjectForIUnknown(item);
			try
			{
				if (shellItemImageFactory.GetImage(new SizeInt(size, size), iconOnly ? 4 : 0, out bitmap) < 0 || bitmap == 0)
				{
					return null;
				}
			}
			finally
			{
				Marshal.ReleaseComObject(shellItemImageFactory);
			}
			return Pixels(bitmap);
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Log.Info((iconOnly ? "app icon" : "ley") + ": no picture for a file (" + ex.Message + ")");
			return null;
		}
		finally
		{
			if (bitmap != 0)
			{
				DeleteObject(bitmap);
			}
			if (item != 0)
			{
				Marshal.Release(item);
			}
		}
	}

	private static (int, int, byte[])? Pixels(nint bitmap)
	{
		BitmapInfo info = default(BitmapInfo);
		if (GetObjectW(bitmap, Marshal.SizeOf<BitmapHeader>(), out var header) == 0 || header.Width <= 0 || header.Height <= 0)
		{
			return null;
		}
		int width = header.Width;
		int height = header.Height;
		info.Size = Marshal.SizeOf<BitmapInfo>();
		info.Width = width;
		info.Height = -height;
		info.Planes = 1;
		info.BitCount = 32;
		byte[] array = new byte[width * height * 4];
		nint dC = GetDC(0);
		try
		{
			if (GetDIBits(dC, bitmap, 0u, (uint)height, array, ref info, 0u) == 0)
			{
				return null;
			}
		}
		finally
		{
			ReleaseDC(0, dC);
		}
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < array.Length; i += 4)
		{
			byte b = array[i + 3];
			if (b != 0)
			{
				flag = true;
			}
			if (array[i] > b || array[i + 1] > b || array[i + 2] > b)
			{
				flag2 = true;
			}
		}
		for (int j = 0; j < array.Length; j += 4)
		{
			if (!flag)
			{
				array[j + 3] = byte.MaxValue;
			}
			else if (flag2)
			{
				int num = array[j + 3];
				array[j] = (byte)(array[j] * num / 255);
				array[j + 1] = (byte)(array[j + 1] * num / 255);
				array[j + 2] = (byte)(array[j + 2] * num / 255);
			}
		}
		return (width, height, array);
	}

	public static void DragOut(nint window, string path, (int Width, int Height, byte[] Pixels)? picture = null)
	{
		nint num = 0;
		nint num2 = 0;
		nint data = 0;
		try
		{
			num = ILCreateFromPathW(path);
			if (num == 0)
			{
				Log.Info("ley: a file to drag out isn't there");
				return;
			}
			num2 = ILClone(num);
			ILRemoveLastID(num2);
			nint num3 = ILFindLastID(num);
			Guid iid = typeof(IDataObject).GUID;
			int num4 = SHCreateDataObject(num2, 1u, new nint[1] { num3 }, 0, ref iid, out data);
			if (num4 < 0 || data == 0)
			{
				Log.Info($"ley: no data object to drag (0x{num4:X8})");
				return;
			}
			if (picture.HasValue)
			{
				(int, int, byte[]) valueOrDefault = picture.GetValueOrDefault();
				DragImage(data, valueOrDefault);
			}
			num4 = SHDoDragDrop(window, data, 0, 5u, out var effect);
			Log.Info($"ley: a file dragged out ({num4 switch
			{
				262401 => "called off", 
				262400 => "dropped", 
				_ => $"0x{num4:X8}", 
			}}, effect {effect})");
		}
		finally
		{
			if (data != 0)
			{
				Marshal.Release(data);
			}
			if (num2 != 0)
			{
				ILFree(num2);
			}
			if (num != 0)
			{
				ILFree(num);
			}
		}
	}

	private static void DragImage(nint data, (int Width, int Height, byte[] Pixels) picture)
	{
		object obj = null;
		nint num = 0;
		try
		{
			(int, int, byte[]) tuple = Smaller(picture, 96);
			int item = tuple.Item1;
			int item2 = tuple.Item2;
			byte[] item3 = tuple.Item3;
			BitmapInfo info = new BitmapInfo
			{
				Size = Marshal.SizeOf<BitmapInfo>(),
				Width = item,
				Height = -item2,
				Planes = 1,
				BitCount = 32
			};
			num = CreateDIBSection(0, ref info, 0u, out var bits, 0, 0u);
			if (num != 0 && bits != 0)
			{
				Marshal.Copy(item3, 0, bits, item * item2 * 4);
				obj = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("4657278A-411B-11D2-839A-00C04FD918D0")));
				DragImageInfo image = new DragImageInfo
				{
					Size = new SizeInt(item, item2),
					Offset = new SizeInt(item / 2, item2 / 2),
					Bitmap = num,
					ColorKey = uint.MaxValue
				};
				if (obj is IDragSourceHelper dragSourceHelper && dragSourceHelper.InitializeFromBitmap(ref image, data) >= 0)
				{
					num = 0;
				}
			}
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Log.Info("ley: no picture for the drag (" + ex.Message + ")");
		}
		finally
		{
			if (num != 0)
			{
				DeleteObject(num);
			}
			if (obj != null)
			{
				Marshal.ReleaseComObject(obj);
			}
		}
	}

	private static (int, int, byte[]) Smaller((int Width, int Height, byte[] Pixels) p, int most)
	{
		var (num, num2, array) = p;
		while ((num > most || num2 > most) && num >= 2 && num2 >= 2)
		{
			int num3 = num / 2;
			int num4 = num2 / 2;
			byte[] array2 = new byte[num3 * num4 * 4];
			for (int i = 0; i < num4; i++)
			{
				for (int j = 0; j < num3; j++)
				{
					for (int k = 0; k < 4; k++)
					{
						int num5 = (2 * i * num + 2 * j) * 4 + k;
						int num6 = num5 + 4;
						int num7 = num5 + num * 4;
						int num8 = num7 + 4;
						array2[(i * num3 + j) * 4 + k] = (byte)((array[num5] + array[num6] + array[num7] + array[num8] + 2) / 4);
					}
				}
			}
			array = array2;
			num2 = num4;
			num = num3;
		}
		return (num, num2, array);
	}

	public static void Open(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo(path)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex) when (((ex is Win32Exception || ex is InvalidOperationException || ex is FileNotFoundException) ? 1 : 0) != 0)
		{
			Log.Info("ley: a file didn't open (" + ex.Message + ")");
		}
	}

	public static void Reveal(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"")
			{
				UseShellExecute = false
			});
		}
		catch (Exception ex) when (((ex is Win32Exception || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			Log.Info("ley: Explorer didn't open (" + ex.Message + ")");
		}
	}

	public static bool Share(nint window, IReadOnlyList<string> paths, string title)
	{
		if (paths.Count == 0)
		{
			return false;
		}
		try
		{
			DataTransferManager forWindow = DataTransferManagerInterop.GetForWindow(window);
			bool num = !sharing.ContainsKey(window);
			sharing[window] = (paths.ToList(), title);
			if (num)
			{
				forWindow.DataRequested += delegate(DataTransferManager sender, DataRequestedEventArgs e)
				{
					var (readOnlyList, text) = sharing.GetValueOrDefault(window);
					Fill(e.Request, readOnlyList ?? Array.Empty<string>(), text ?? "");
				};
			}
			DataTransferManagerInterop.ShowShareUIForWindow(window);
			Log.Info($"ley: Share opened for {paths.Count} file(s)");
			return true;
		}
		catch (Exception ex)
		{
			Log.Warn($"ley: Windows' Share window didn't open ({ex.GetType().Name}: {ex.Message}); the file is shown in Explorer instead");
			Reveal(paths[0]);
			return false;
		}
	}

	private static async Task Fill(DataRequest request, IReadOnlyList<string> paths, string title)
	{
		DataRequestDeferral deferral = request.GetDeferral();
		try
		{
			List<IStorageItem> items = new List<IStorageItem>();
			foreach (string path in paths)
			{
				if (File.Exists(path))
				{
					List<IStorageItem> list = items;
					list.Add(await StorageFile.GetFileFromPathAsync(path));
				}
				else if (Directory.Exists(path))
				{
					List<IStorageItem> list = items;
					list.Add(await StorageFolder.GetFolderFromPathAsync(path));
				}
			}
			if (items.Count == 0)
			{
				request.FailWithDisplayText(Strings.Get("M9.Ley.Gone"));
				return;
			}
			request.Data.Properties.Title = title;
			request.Data.SetStorageItems(items);
		}
		catch (Exception ex)
		{
			Log.Warn("ley: the files weren't handed to Share (" + ex.Message + ")");
			request.FailWithDisplayText(Strings.Get("M9.Ley.Gone"));
		}
		finally
		{
			deferral.Complete();
		}
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHCreateItemFromParsingName(string path, nint bindContext, ref Guid iid, out nint item);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern nint ILCreateFromPathW(string path);

	[DllImport("shell32.dll")]
	private static extern nint ILClone(nint pidl);

	[DllImport("shell32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool ILRemoveLastID(nint pidl);

	[DllImport("shell32.dll")]
	private static extern nint ILFindLastID(nint pidl);

	[DllImport("shell32.dll")]
	private static extern void ILFree(nint pidl);

	[DllImport("shell32.dll")]
	private static extern int SHCreateDataObject(nint folder, uint count, [In] nint[] children, nint inner, ref Guid iid, out nint data);

	[DllImport("shell32.dll")]
	private static extern int SHDoDragDrop(nint window, nint data, nint source, uint allowed, out uint effect);

	[DllImport("gdi32.dll")]
	private static extern int GetObjectW(nint handle, int size, out BitmapHeader header);

	[DllImport("gdi32.dll")]
	private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, [Out] byte[] bits, ref BitmapInfo info, uint usage);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(nint handle);

	[DllImport("gdi32.dll")]
	private static extern nint CreateDIBSection(nint dc, ref BitmapInfo info, uint usage, out nint bits, nint section, uint offset);

	[DllImport("user32.dll")]
	private static extern nint GetDC(nint window);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(nint window, nint dc);
}
