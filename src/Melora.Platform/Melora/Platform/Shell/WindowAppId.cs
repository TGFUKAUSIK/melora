using System;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform.Shell;

public static class WindowAppId
{
	private struct PropertyKey
	{
		public Guid Format;

		public uint Id;
	}

	private struct PropVariant
	{
		public ushort Type;

		public ushort Reserved1;

		public ushort Reserved2;

		public ushort Reserved3;

		public nint Pointer;

		public nint Pointer2;
	}

	[ComImport]
	[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IPropertyStore
	{
		[PreserveSig]
		int GetCount(out uint count);

		[PreserveSig]
		int GetAt(uint index, out PropertyKey key);

		[PreserveSig]
		int GetValue(ref PropertyKey key, out PropVariant value);

		[PreserveSig]
		int SetValue(ref PropertyKey key, ref PropVariant value);

		[PreserveSig]
		int Commit();
	}

	public const string Id = "Melora.App";

	private static readonly Guid AppUserModelFormat = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

	private static readonly PropertyKey RelaunchCommand = Key(2u);

	private static readonly PropertyKey RelaunchIcon = Key(3u);

	private static readonly PropertyKey RelaunchName = Key(4u);

	private static readonly PropertyKey AppId = Key(5u);

	private static PropertyKey Key(uint pid)
	{
		return new PropertyKey
		{
			Format = AppUserModelFormat,
			Id = pid
		};
	}

	public static bool Set(nint hwnd, string command, string name, string icon)
	{
		return Write(hwnd, new(PropertyKey, string)[4]
		{
			(RelaunchCommand, command),
			(RelaunchName, name),
			(RelaunchIcon, icon),
			(AppId, "Melora.App")
		});
	}

	public static void Clear(nint hwnd)
	{
		Write(hwnd, new(PropertyKey, string)[4]
		{
			(AppId, null),
			(RelaunchCommand, null),
			(RelaunchName, null),
			(RelaunchIcon, null)
		});
	}

	private static bool Write(nint hwnd, (PropertyKey Key, string? Value)[] values)
	{
		if (hwnd == 0)
		{
			return false;
		}
		Guid iid = typeof(IPropertyStore).GUID;
		if (SHGetPropertyStoreForWindow(hwnd, ref iid, out var store) < 0 || store == 0)
		{
			Log.Warn("shell: no property store for the window");
			return false;
		}
		IPropertyStore propertyStore = null;
		try
		{
			propertyStore = (IPropertyStore)Marshal.GetObjectForIUnknown(store);
			for (int i = 0; i < values.Length; i++)
			{
				(PropertyKey Key, string? Value) tuple = values[i];
				PropertyKey item = tuple.Key;
				string item2 = tuple.Value;
				PropVariant value = new PropVariant
				{
					Type = (ushort)((item2 != null) ? 31 : 0),
					Pointer = ((item2 == null) ? 0 : Marshal.StringToCoTaskMemUni(item2))
				};
				try
				{
					PropertyKey key = item;
					int num = propertyStore.SetValue(ref key, ref value);
					if (num < 0)
					{
						Log.Warn($"shell: the window's property {item.Id} refused (0x{num:X8})");
						return false;
					}
				}
				finally
				{
					PropVariantClear(ref value);
				}
			}
			return propertyStore.Commit() >= 0;
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Log.Warn("shell: the window's identity not set (" + ex.Message + ")");
			return false;
		}
		finally
		{
			if (propertyStore != null)
			{
				Marshal.ReleaseComObject(propertyStore);
			}
			Marshal.Release(store);
		}
	}

	[DllImport("shell32.dll")]
	private static extern int SHGetPropertyStoreForWindow(nint hwnd, ref Guid iid, out nint store);

	[DllImport("ole32.dll")]
	private static extern int PropVariantClear(ref PropVariant value);
}
