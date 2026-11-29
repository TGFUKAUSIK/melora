using System;
using System.Threading;
using Melora.Diagnostics;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;

namespace Melora.Rendering;

public static class GpuBlock
{
	private static int real;

	private static int told;

	public static event Action<string>? Suspected;

	public static bool Software(ID3D11Device device, out string name)
	{
		name = "";
		using IDXGIDevice iDXGIDevice = device.QueryInterface<IDXGIDevice>();
		using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
		using IDXGIAdapter1 iDXGIAdapter2 = iDXGIAdapter.QueryInterfaceOrNull<IDXGIAdapter1>();
		if (iDXGIAdapter2 == null)
		{
			return false;
		}
		AdapterDescription1 description = iDXGIAdapter2.Description1;
		name = description.Description;
		return (description.Flags & AdapterFlags.Software) != AdapterFlags.None || (description.VendorId == 5140 && description.DeviceId == 140);
	}

	public static void Saw(ID3D11Device device)
	{
		bool software;
		string name;
		try
		{
			software = Software(device, out name);
		}
		catch
		{
			return;
		}
		Saw(software, name);
	}

	public static void Saw(bool software, string name)
	{
		if (!software)
		{
			Volatile.Write(ref real, 1);
		}
		else if (Volatile.Read(in real) != 0 && Interlocked.Exchange(ref told, 1) != 1)
		{
			try
			{
				GpuBlock.Suspected?.Invoke(name);
			}
			catch (Exception e)
			{
				Log.Error("graphics: suspected", e);
			}
		}
	}

	public static bool StillSoftware()
	{
		D3D11.D3D11CreateDevice(IntPtr.Zero, DriverType.Hardware, DeviceCreationFlags.None, new FeatureLevel[4]
		{
			FeatureLevel.Level_11_1,
			FeatureLevel.Level_11_0,
			FeatureLevel.Level_10_1,
			FeatureLevel.Level_10_0
		}, out ID3D11Device device, out ID3D11DeviceContext immediateContext).CheckError();
		using (immediateContext)
		{
			using (device)
			{
				string name;
				return Software(device, out name);
			}
		}
	}

	public static void Clear()
	{
		Volatile.Write(ref told, 0);
	}
}
