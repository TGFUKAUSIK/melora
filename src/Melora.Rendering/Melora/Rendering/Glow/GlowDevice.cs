using System;
using System.Threading;
using SharpGen.Runtime;
using Vortice.Direct3D;
using Vortice.Direct3D11;

namespace Melora.Rendering.Glow;

public sealed class GlowDevice : IDisposable
{
	private readonly ID3D11Device4? watcher;

	private readonly int cookie;

	internal ID3D11Device Device { get; }

	internal GlowShader Shader { get; }

	public bool Watched { get; }

	public bool Removed => Device.DeviceRemovedReason.Failure;

	public GlowDevice(WaitHandle? removed = null)
	{
		D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, null, out ID3D11Device device).CheckError();
		Device = device;
		GpuBlock.Saw(Device);
		Shader = new GlowShader(Device);
		if (removed == null)
		{
			return;
		}
		try
		{
			watcher = Device.QueryInterfaceOrNull<ID3D11Device4>();
			if (!(watcher == null))
			{
				cookie = watcher.RegisterDeviceRemovedEvent(removed.SafeWaitHandle.DangerousGetHandle());
				Watched = true;
			}
		}
		catch (SharpGenException)
		{
			watcher?.Dispose();
			watcher = null;
		}
	}

	public void Dispose()
	{
		if (watcher != null)
		{
			try
			{
				if (Watched)
				{
					watcher.UnregisterDeviceRemoved(cookie);
				}
			}
			catch (SharpGenException)
			{
			}
			watcher.Dispose();
		}
		Shader.Dispose();
		Device.Dispose();
	}
}
