using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

internal static class ComUtil
{
	public static void Release(object? o)
	{
		if (o != null && Marshal.IsComObject(o))
		{
			try
			{
				Marshal.ReleaseComObject(o);
			}
			catch (Exception)
			{
			}
		}
	}

	public static T? Activate<T>(IMMDevice device, Guid iid) where T : class
	{
		if (device.Activate(in iid, 23u, 0, out object instance) != 0)
		{
			return null;
		}
		return instance as T;
	}

	public static string? Id(IMMDevice device)
	{
		if (device.GetId(out string id) != 0)
		{
			return null;
		}
		return id;
	}

	public static string? ReadString(IPropertyStore store, PropertyKey key)
	{
		if (store.GetValue(in key, out var value) != 0)
		{
			return null;
		}
		try
		{
			return (value.vt == 31 && value.pointer != 0) ? Marshal.PtrToStringUni(value.pointer) : null;
		}
		finally
		{
			AudioNative.PropVariantClear(ref value);
		}
	}

	public static uint? ReadUInt(IPropertyStore store, PropertyKey key)
	{
		if (store.GetValue(in key, out var value) != 0)
		{
			return null;
		}
		try
		{
			return (value.vt == 19) ? new uint?(value.uintValue) : ((uint?)null);
		}
		finally
		{
			AudioNative.PropVariantClear(ref value);
		}
	}

	public static List<IMMDevice> ActiveOutputs(IMMDeviceEnumerator enumerator)
	{
		List<IMMDevice> list = new List<IMMDevice>();
		if (enumerator.EnumAudioEndpoints(EDataFlow.eRender, 1u, out IMMDeviceCollection devices) != 0)
		{
			return list;
		}
		try
		{
			devices.GetCount(out var count);
			for (uint num = 0u; num < count; num++)
			{
				if (devices.Item(num, out IMMDevice device) == 0)
				{
					list.Add(device);
				}
			}
			return list;
		}
		finally
		{
			Release(devices);
		}
	}

	public static string? DefaultOutputId(IMMDeviceEnumerator enumerator)
	{
		if (enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out IMMDevice device) != 0)
		{
			return null;
		}
		try
		{
			return Id(device);
		}
		finally
		{
			Release(device);
		}
	}
}
