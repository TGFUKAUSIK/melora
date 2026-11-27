using System;
using System.Runtime.InteropServices;
using Melora.Diagnostics;

namespace Melora.Platform.Audio;

internal sealed class AppOutputPolicy : IDisposable
{
	private const string ClassName = "Windows.Media.Internal.AudioPolicyConfig";

	private static readonly Guid IidFrom21390 = new Guid("ab3d4648-e242-459f-b02f-541c70306324");

	private static readonly Guid IidFrom17134 = new Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258");

	private const string MmDevApiToken = "\\\\?\\SWD#MMDEVAPI#";

	private const string RenderInterface = "#{e6327cad-dcec-4949-ae8a-991e976a79d2}";

	private const int SlotSet = 25;

	private const int SlotGet = 26;

	private nint factory;

	private bool broken;

	public bool Works
	{
		get
		{
			if (factory != 0)
			{
				return !broken;
			}
			return false;
		}
	}

	private AppOutputPolicy(nint factory)
	{
		this.factory = factory;
	}

	public unsafe static AppOutputPolicy? Create()
	{
		int build = Environment.OSVersion.Version.Build;
		if (build < 17134)
		{
			return null;
		}
		Guid iid = ((build >= 21390) ? IidFrom21390 : IidFrom17134);
		nint hstring = 0;
		try
		{
			fixed (char* source = &"Windows.Media.Internal.AudioPolicyConfig".GetPinnableReference())
			{
				if (AudioNative.WindowsCreateString(source, (uint)"Windows.Media.Internal.AudioPolicyConfig".Length, out hstring) != 0)
				{
					return null;
				}
			}
			nint num2;
			int num = AudioNative.RoGetActivationFactory(hstring, in iid, out num2);
			if (num != 0 || num2 == 0)
			{
				Log.Warn($"audio: per-app output unavailable on build {build} (0x{num:X8})");
				return null;
			}
			return new AppOutputPolicy(num2);
		}
		catch (Exception ex) when (((ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			return null;
		}
		finally
		{
			if (hstring != 0)
			{
				AudioNative.WindowsDeleteString(hstring);
			}
		}
	}

	public unsafe string? Get(uint processId)
	{
		if (!Works)
		{
			return null;
		}
		nint num = 0;
		if (((delegate* unmanaged[Stdcall]<nint, uint, int, int, nint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)factory) + (nint)26 * (nint)sizeof(nint))))(factory, processId, 0, 1, &num) != 0)
		{
			return null;
		}
		if (num == 0)
		{
			return null;
		}
		try
		{
			uint length;
			char* value = AudioNative.WindowsGetStringRawBuffer(num, out length);
			return (length == 0) ? null : Unpack(new string(value, 0, (int)length));
		}
		finally
		{
			AudioNative.WindowsDeleteString(num);
		}
	}

	public unsafe bool Set(uint processId, string? endpointId)
	{
		if (!Works)
		{
			return false;
		}
		nint hstring = 0;
		try
		{
			if (!string.IsNullOrEmpty(endpointId))
			{
				string text = "\\\\?\\SWD#MMDEVAPI#" + endpointId + "#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
				fixed (char* source = text)
				{
					AudioNative.WindowsCreateString(source, (uint)text.Length, out hstring);
				}
			}
			delegate* unmanaged[Stdcall]<nint, uint, int, int, nint, int> delegate_002A = (delegate* unmanaged[Stdcall]<nint, uint, int, int, nint, int>)(*(IntPtr*)((nint)(*(IntPtr*)factory) + (nint)25 * (nint)sizeof(nint)));
			ERole[] array = new ERole[2]
			{
				ERole.eMultimedia,
				ERole.eConsole
			};
			foreach (ERole eRole in array)
			{
				int num = delegate_002A(factory, processId, 0, (int)eRole, hstring);
				if (num != 0)
				{
					Fail("Set", num);
					return false;
				}
			}
			return true;
		}
		finally
		{
			if (hstring != 0)
			{
				AudioNative.WindowsDeleteString(hstring);
			}
		}
	}

	internal static string Unpack(string id)
	{
		if (id.StartsWith("\\\\?\\SWD#MMDEVAPI#", StringComparison.OrdinalIgnoreCase))
		{
			id = id.Substring("\\\\?\\SWD#MMDEVAPI#".Length);
		}
		if (id.EndsWith("#{e6327cad-dcec-4949-ae8a-991e976a79d2}", StringComparison.OrdinalIgnoreCase))
		{
			string text = id;
			int length = "#{e6327cad-dcec-4949-ae8a-991e976a79d2}".Length;
			id = text.Substring(0, text.Length - length);
		}
		return id;
	}

	private void Fail(string what, int hr)
	{
		if ((hr != -2147024891 && hr != -2147024809) || 1 == 0)
		{
			Log.Warn($"audio: AudioPolicyConfig {what} 0x{hr:X8} — per-app output off for this session");
			broken = true;
		}
	}

	public void Dispose()
	{
		nint num = factory;
		factory = 0;
		if (num != 0)
		{
			Marshal.Release(num);
		}
	}
}
