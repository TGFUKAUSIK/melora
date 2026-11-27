using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Mathematics;
using WinRT;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;

namespace Melora.Rendering;

public sealed class FrameRecorder : IDisposable
{
	private readonly ID3D11Device device;

	private readonly ID3D11Texture2D staging;

	private readonly Direct3D11CaptureFramePool pool;

	private readonly GraphicsCaptureSession session;

	private readonly int left;

	private readonly int top;

	private readonly int width;

	private readonly int height;

	private readonly Action<CapturedFrame> onFrame;

	private readonly object gate = new object();

	private bool running;

	private bool disposed;

	public int Dropped { get; private set; }

	public FrameRecorder(nint monitor, int left, int top, int width, int height, Action<CapturedFrame> onFrame)
	{
		this.left = left;
		this.top = top;
		this.width = width;
		this.height = height;
		this.onFrame = onFrame;
		D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, null, out ID3D11Device iD3D11Device).CheckError();
		device = iD3D11Device;
		ID3D11Device iD3D11Device2 = device;
		Texture2DDescription description = new Texture2DDescription
		{
			Width = (uint)width,
			Height = (uint)height,
			MipLevels = 1u,
			ArraySize = 1u,
			Format = Format.B8G8R8A8_UNorm,
			SampleDescription = new SampleDescription(1u, 0u),
			Usage = ResourceUsage.Staging,
			CPUAccessFlags = CpuAccessFlags.Read
		};
		staging = iD3D11Device2.CreateTexture2D(in description);
		nint num = ActivationFactory.Get("Windows.Graphics.Capture.GraphicsCaptureItem").AsInterface<IGraphicsCaptureItemInterop>().CreateForMonitor(monitor, new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760"));
		GraphicsCaptureItem graphicsCaptureItem = MarshalInspectable<GraphicsCaptureItem>.FromAbi(num);
		Marshal.Release(num);
		using IDXGIDevice iDXGIDevice = device.QueryInterface<IDXGIDevice>();
		Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(iDXGIDevice.NativePointer, out var graphicsDevice));
		IDirect3DDevice direct3DDevice = MarshalInspectable<IDirect3DDevice>.FromAbi(graphicsDevice);
		Marshal.Release(graphicsDevice);
		pool = Direct3D11CaptureFramePool.CreateFreeThreaded(direct3DDevice, DirectXPixelFormat.B8G8R8A8UIntNormalized, 4, graphicsCaptureItem.Size);
		session = pool.CreateCaptureSession(graphicsCaptureItem);
		try
		{
			session.IsCursorCaptureEnabled = false;
		}
		catch (Exception)
		{
		}
		pool.FrameArrived += delegate(Direct3D11CaptureFramePool p, object _)
		{
			Arrived(p);
		};
	}

	public void Start()
	{
		lock (gate)
		{
			running = true;
		}
		session.StartCapture();
	}

	public void Stop()
	{
		lock (gate)
		{
			running = false;
		}
	}

	private unsafe void Arrived(Direct3D11CaptureFramePool p)
	{
		using Direct3D11CaptureFrame direct3D11CaptureFrame = p.TryGetNextFrame();
		lock (gate)
		{
			if (!running || disposed)
			{
				return;
			}
			if (direct3D11CaptureFrame == null)
			{
				Dropped++;
				return;
			}
			SizeInt32 contentSize = direct3D11CaptureFrame.ContentSize;
			if (contentSize.Width < left + width || contentSize.Height < top + height)
			{
				Dropped++;
				return;
			}
			using ID3D11Texture2D srcResource = new ID3D11Texture2D(direct3D11CaptureFrame.Surface.As<IDirect3DDxgiInterfaceAccess>().GetInterface(typeof(ID3D11Texture2D).GUID));
			ID3D11DeviceContext immediateContext = device.ImmediateContext;
			immediateContext.CopySubresourceRegion(staging, 0u, 0u, 0u, 0u, srcResource, 0u, new Box(left, top, 0, left + width, top + height, 1));
			MappedSubresource mappedSubresource = immediateContext.Map(staging, 0u);
			try
			{
				onFrame(new CapturedFrame(direct3D11CaptureFrame.SystemRelativeTime.Ticks, width, height, (byte*)mappedSubresource.DataPointer, (int)mappedSubresource.RowPitch));
			}
			finally
			{
				immediateContext.Unmap(staging, 0u);
			}
		}
	}

	public void Dispose()
	{
		lock (gate)
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			running = false;
		}
		session.Dispose();
		pool.Dispose();
		staging.Dispose();
		device.Dispose();
	}

	[SkipLocalsInit]
	private unsafe static int CreateDirect3D11DeviceFromDXGIDevice(nint dxgiDevice, out nint graphicsDevice)
	{
		graphicsDevice = 0;
		int result;
		fixed (nint* _graphicsDevice_native = &graphicsDevice)
		{
			result = __PInvoke(dxgiDevice, _graphicsDevice_native);
		}
		return result;
		[DllImport("d3d11.dll", EntryPoint = "CreateDirect3D11DeviceFromDXGIDevice", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __dxgiDevice_native, nint* __graphicsDevice_native);
	}
}
