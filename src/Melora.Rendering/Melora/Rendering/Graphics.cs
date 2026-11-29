using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Diagnostics;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using WinRT;
using Windows.Foundation;
using Windows.Graphics.DirectX;
using Windows.UI.Composition;

namespace Melora.Rendering;

public sealed class Graphics : IDisposable
{
	private string lastDrawer = "nobody";

	private readonly HashSet<string> told = new HashSet<string>();

	public Compositor Compositor { get; }

	public ID3D11Device D3D { get; }

	public ID2D1Device D2D { get; }

	public IDWriteFactory DWrite { get; } = Vortice.DirectWrite.DWrite.DWriteCreateFactory<IDWriteFactory>();

	public CompositionGraphicsDevice Device { get; }

	public Graphics(Compositor compositor)
	{
		Compositor = compositor;
		D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, null, out ID3D11Device device).CheckError();
		D3D = device;
		GpuBlock.Saw(D3D);
		using IDXGIDevice dxgiDevice = D3D.QueryInterface<IDXGIDevice>();
		using ID2D1Factory1 iD2D1Factory = D2D1.D2D1CreateFactory<ID2D1Factory1>();
		D2D = iD2D1Factory.CreateDevice(dxgiDevice);
		CastExtensions.As<ICompositorInterop>(compositor).CreateGraphicsDevice(D2D.NativePointer, out var device2);
		Device = MarshalInspectable<CompositionGraphicsDevice>.FromAbi(device2);
		Marshal.Release(device2);
	}

	public CompositionDrawingSurface Surface(Vector2 pixels, Action<ID2D1DeviceContext> draw, string drawer = "other")
	{
		CompositionDrawingSurface compositionDrawingSurface = Device.CreateDrawingSurface(new Windows.Foundation.Size(pixels.X, pixels.Y), DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied);
		ICompositionDrawingSurfaceInterop compositionDrawingSurfaceInterop = CastExtensions.As<ICompositionDrawingSurfaceInterop>(compositionDrawingSurface);
		Guid iid = typeof(ID2D1DeviceContext).GUID;
		compositionDrawingSurfaceInterop.BeginDraw(0, ref iid, out var updateObject, out var offset);
		try
		{
			using ID2D1DeviceContext iD2D1DeviceContext = new ID2D1DeviceContext(updateObject);
			Vortice.Mathematics.Size dpi = iD2D1DeviceContext.Dpi;
			PrimitiveBlend primitiveBlend = iD2D1DeviceContext.PrimitiveBlend;
			if (dpi.Width != 96f || dpi.Height != 96f || primitiveBlend != PrimitiveBlend.SourceOver)
			{
				bool flag;
				lock (told)
				{
					flag = told.Add($"{lastDrawer} {dpi.Width}x{dpi.Height} {primitiveBlend}");
				}
				if (flag)
				{
					Log.Warn($"graphics: {drawer} got the shared Direct2D context at {dpi.Width:0.##}x{dpi.Height:0.##} DPI, blend {primitiveBlend}, as {lastDrawer} left it");
				}
			}
			lastDrawer = drawer;
			iD2D1DeviceContext.Dpi = new Vortice.Mathematics.Size(96f, 96f);
			iD2D1DeviceContext.PrimitiveBlend = PrimitiveBlend.SourceOver;
			iD2D1DeviceContext.Transform = Matrix3x2.CreateTranslation(offset.X, offset.Y);
			iD2D1DeviceContext.Clear(new Color4(0f, 0f, 0f, 0f));
			draw(iD2D1DeviceContext);
			return compositionDrawingSurface;
		}
		finally
		{
			compositionDrawingSurfaceInterop.EndDraw();
		}
	}

	public void Dispose()
	{
		Device.Dispose();
		CoverBitmaps.Forget(D2D);
		D2D.Dispose();
		DWrite.Dispose();
		D3D.Dispose();
	}
}
