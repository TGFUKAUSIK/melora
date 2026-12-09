using System;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Desktop;
using Melora.Glow;
using SharpGen.Runtime;
using Vortice.DXGI;
using Vortice.Direct3D11;
using WinRT;
using Windows.UI.Composition;

namespace Melora.Rendering.Glow;

public sealed class GlowSurface : IDisposable
{
	private readonly GlowDevice owner;

	private readonly ID3D11Device device;

	private readonly GlowShader shader;

	private readonly IDXGISwapChain1 chain;

	private readonly nint frameReady;

	private readonly ID3D11RenderTargetView?[] views = new ID3D11RenderTargetView?[2];

	private IDXGISwapChain3? chain3;

	private int width;

	private int height;

	private readonly System.Threading.Lock gate = new System.Threading.Lock();

	public CompositionSurfaceBrush Brush { get; }

	private bool Removed => owner.Removed;

	public GlowSurface(Compositor compositor, GlowDevice on, int width, int height)
	{
		owner = on;
		device = on.Device;
		shader = on.Shader;
		this.width = Math.Max(1, width);
		this.height = Math.Max(1, height);
		using IDXGIDevice iDXGIDevice = device.QueryInterface<IDXGIDevice>();
		using IDXGIAdapter iDXGIAdapter = iDXGIDevice.GetAdapter();
		using IDXGIFactory2 iDXGIFactory = iDXGIAdapter.GetParent<IDXGIFactory2>();
		chain = iDXGIFactory.CreateSwapChainForComposition(device, new SwapChainDescription1
		{
			Width = (uint)this.width,
			Height = (uint)this.height,
			Format = Format.B8G8R8A8_UNorm,
			BufferCount = 2u,
			BufferUsage = Usage.RenderTargetOutput,
			SampleDescription = new SampleDescription(1u, 0u),
			SwapEffect = SwapEffect.FlipSequential,
			AlphaMode = AlphaMode.Premultiplied,
			Scaling = Scaling.Stretch,
			Flags = SwapChainFlags.FrameLatencyWaitableObject
		});
		chain3 = chain.QueryInterfaceOrNull<IDXGISwapChain3>();
		try
		{
			using (IDXGISwapChain2 iDXGISwapChain = chain.QueryInterface<IDXGISwapChain2>())
			{
				iDXGISwapChain.MaximumFrameLatency = 1u;
				frameReady = iDXGISwapChain.FrameLatencyWaitableObject;
			}
			CastExtensions.As<ICompositorInterop>(compositor).CreateCompositionSurfaceForSwapChain(chain.NativePointer, out var surface);
			ICompositionSurface surface2 = MarshalInspectable<ICompositionSurface>.FromAbi(surface);
			Marshal.Release(surface);
			Brush = compositor.CreateSurfaceBrush(surface2);
			Brush.Stretch = CompositionStretch.Fill;
		}
		catch
		{
			if (frameReady != 0)
			{
				CloseHandle(frameReady);
			}
			chain3?.Dispose();
			chain.Dispose();
			throw;
		}
	}

	public void Resize(int w, int h)
	{
		using (gate.EnterScope())
		{
			if (w != width || h != height)
			{
				width = Math.Max(1, w);
				height = Math.Max(1, h);
				DropViews();
				chain.ResizeBuffers(2u, (uint)width, (uint)height, Format.B8G8R8A8_UNorm, SwapChainFlags.FrameLatencyWaitableObject);
			}
		}
	}

	public void Present(GlowFrame frame, double scale)
	{
		if (frameReady != 0)
		{
			WaitForSingleObjectEx(frameReady, 1000u, alertable: true);
		}
		using (gate.EnterScope())
		{
			try
			{
				// One view per back buffer, kept for the surface's life. The glow presents at up
				// to 60 a second; making (and throwing away) a view every frame cost more than
				// the edges it draws.
				int index = Math.Clamp((int)(chain3?.CurrentBackBufferIndex ?? 0u), 0, views.Length - 1);
				ID3D11RenderTargetView? view = views[index];
				if (view == null)
				{
					using ID3D11Texture2D resource = chain.GetBuffer<ID3D11Texture2D>((uint)index);
					view = device.CreateRenderTargetView(resource);
					views[index] = view;
				}
				shader.Draw(view, width, height, frame, scale);
				Result result = chain.Present(1u, PresentFlags.None);
				if (result == Vortice.DXGI.ResultCode.DeviceRemoved || result == Vortice.DXGI.ResultCode.DeviceReset)
				{
					DropViews();
					throw new GlowDeviceLostException(device.DeviceRemovedReason.Code);
				}
			}
			catch (SharpGenException) when (Removed)
			{
				DropViews();
				throw new GlowDeviceLostException(device.DeviceRemovedReason.Code);
			}
		}
	}

	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObjectEx(nint handle, uint ms, bool alertable);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint handle);

	public void Clear()
	{
		Present(new GlowFrame(GlowStyle.Edges, 0.0, 0.0, 0.0, default(GlowRimLook), default(Rgb), default(Rgb)), 1.0);
	}

	private void DropViews()
	{
		for (int i = 0; i < views.Length; i++)
		{
			views[i]?.Dispose();
			views[i] = null;
		}
	}

	public void Dispose()
	{
		using (gate.EnterScope())
		{
			DropViews();
			Brush.Dispose();
			if (frameReady != 0)
			{
				CloseHandle(frameReady);
			}
			chain3?.Dispose();
			chain.Dispose();
		}
	}
}
