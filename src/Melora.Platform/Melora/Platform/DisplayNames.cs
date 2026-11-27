using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform;

public static class DisplayNames
{
	public readonly record struct Name(string Friendly, bool BuiltIn, string Key = "");

	private struct LUID
	{
		public uint Low;

		public int High;
	}

	private struct PATH_INFO
	{
		public LUID sourceAdapter;

		public uint sourceId;

		public uint sourceModeIndex;

		public uint sourceFlags;

		public LUID targetAdapter;

		public uint targetId;

		public uint targetModeIndex;

		public uint outputTechnology;

		public uint rotation;

		public uint scaling;

		public uint refreshNumerator;

		public uint refreshDenominator;

		public uint scanLineOrdering;

		public uint targetAvailable;

		public uint targetFlags;

		public uint flags;
	}

	private struct DEVICE_INFO_HEADER
	{
		public uint type;

		public uint size;

		public LUID adapterId;

		public uint id;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct SOURCE_DEVICE_NAME
	{
		public DEVICE_INFO_HEADER header;

		public unsafe fixed char viewGdiDeviceName[32];
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct TARGET_DEVICE_NAME
	{
		public DEVICE_INFO_HEADER header;

		public uint flags;

		public uint outputTechnology;

		public ushort edidManufactureId;

		public ushort edidProductCodeId;

		public uint connectorInstance;

		public unsafe fixed char monitorFriendlyDeviceName[64];

		public unsafe fixed char monitorDevicePath[128];
	}

	private const uint QDC_ONLY_ACTIVE_PATHS = 2u;

	private const int ERROR_INSUFFICIENT_BUFFER = 122;

	private const int ModeInfoSize = 64;

	public unsafe static IReadOnlyDictionary<string, Name> Read()
	{
		Dictionary<string, Name> dictionary = new Dictionary<string, Name>(StringComparer.OrdinalIgnoreCase);
		try
		{
			for (int i = 0; i < 3; i++)
			{
				if (GetDisplayConfigBufferSizes(2u, out var paths, out var modes) != 0)
				{
					return dictionary;
				}
				PATH_INFO[] array = new PATH_INFO[Math.Max(1u, paths)];
				byte[] array2 = new byte[Math.Max(1u, modes) * 64];
				int num;
				fixed (PATH_INFO* pathArray = array)
				{
					fixed (byte* modeArray = array2)
					{
						num = QueryDisplayConfig(2u, ref paths, pathArray, ref modes, modeArray, 0);
					}
				}
				switch (num)
				{
				default:
					return dictionary;
				case 0:
				{
					for (int j = 0; j < paths; j++)
					{
						SOURCE_DEVICE_NAME sOURCE_DEVICE_NAME = new SOURCE_DEVICE_NAME
						{
							header = Header(1u, sizeof(SOURCE_DEVICE_NAME), array[j].sourceAdapter, array[j].sourceId)
						};
						if (DisplayConfigGetDeviceInfo(&sOURCE_DEVICE_NAME.header) == 0)
						{
							TARGET_DEVICE_NAME tARGET_DEVICE_NAME = new TARGET_DEVICE_NAME
							{
								header = Header(2u, sizeof(TARGET_DEVICE_NAME), array[j].targetAdapter, array[j].targetId)
							};
							if (DisplayConfigGetDeviceInfo(&tARGET_DEVICE_NAME.header) == 0)
							{
								string key = new string(sOURCE_DEVICE_NAME.viewGdiDeviceName).TrimEnd('\0');
								string friendly = new string(tARGET_DEVICE_NAME.monitorFriendlyDeviceName).TrimEnd('\0');
								string key2 = new string(tARGET_DEVICE_NAME.monitorDevicePath).TrimEnd('\0');
								uint outputTechnology = tARGET_DEVICE_NAME.outputTechnology;
								bool flag = ((outputTechnology == 11 || outputTechnology == 13 || outputTechnology == 2147483648u) ? true : false);
								bool builtIn = flag;
								dictionary.TryAdd(key, new Name(friendly, builtIn, key2));
							}
						}
					}
					return dictionary;
				}
				case 122:
					break;
				}
			}
		}
		catch (Exception ex) when (((ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			Log.Warn("display names: " + ex.Message);
		}
		return dictionary;
	}

	private static DEVICE_INFO_HEADER Header(uint type, int size, LUID adapter, uint id)
	{
		return new DEVICE_INFO_HEADER
		{
			type = type,
			size = (uint)size,
			adapterId = adapter,
			id = id
		};
	}

	[SkipLocalsInit]
	private static unsafe int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes)
	{
		paths = 0u;
		modes = 0u;
		int result;
		fixed (uint* _modes_native = &modes)
		{
			fixed (uint* _paths_native = &paths)
			{
				result = __PInvoke(flags, _paths_native, _modes_native);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetDisplayConfigBufferSizes", ExactSpelling = true)]
		static extern unsafe int __PInvoke(uint __flags_native, uint* __paths_native, uint* __modes_native);
	}

	[SkipLocalsInit]
	private static unsafe int QueryDisplayConfig(uint flags, ref uint paths, PATH_INFO* pathArray, ref uint modes, byte* modeArray, nint topology)
	{
		int result;
		fixed (uint* _modes_native = &modes)
		{
			fixed (uint* _paths_native = &paths)
			{
				result = __PInvoke(flags, _paths_native, pathArray, _modes_native, modeArray, topology);
			}
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "QueryDisplayConfig", ExactSpelling = true)]
		static extern unsafe int __PInvoke(uint __flags_native, uint* __paths_native, PATH_INFO* __pathArray_native, uint* __modes_native, byte* __modeArray_native, nint __topology_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private unsafe static extern int DisplayConfigGetDeviceInfo(DEVICE_INFO_HEADER* packet);
}
