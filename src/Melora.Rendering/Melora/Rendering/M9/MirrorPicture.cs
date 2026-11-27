using System;
using System.Numerics;
using Melora.Platform;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using WinRT;
using Windows.Foundation;
using Windows.Graphics.DirectX;
using Windows.UI.Composition;

namespace Melora.Rendering.M9;

public sealed class MirrorPicture : IDisposable
{
	private static Guid contextId = typeof(ID2D1DeviceContext).GUID;

	private readonly Graphics g;

	private CompositionDrawingSurface? surface;

	private ICompositionDrawingSurfaceInterop? interop;

	private ID2D1Bitmap1? bitmap;

	private ID2D1BitmapBrush1? brush;

	private (int W, int H) frameSize;

	public SpriteVisual Visual { get; }

	public int Pixels { get; private set; }

	public bool HasPicture { get; private set; }

	public MirrorPicture(Graphics g)
	{
		this.g = g;
		Visual = g.Compositor.CreateSpriteVisual();
		Visual.Opacity = 0f;
	}

	public void Resize(float dips, float scale)
	{
		Visual.Size = new Vector2(dips, dips);
		int num = Math.Max(1, (int)MathF.Ceiling(dips * scale));
		if (num != Pixels || !(surface != null))
		{
			Pixels = num;
			CompositionBrush compositionBrush = Visual.Brush;
			CompositionDrawingSurface compositionDrawingSurface = surface;
			surface = g.Device.CreateDrawingSurface(new Windows.Foundation.Size(num, num), DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied);
			interop = CastExtensions.As<ICompositionDrawingSurfaceInterop>(surface);
			CompositionSurfaceBrush compositionSurfaceBrush = g.Compositor.CreateSurfaceBrush(surface);
			compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
			Visual.Brush = compositionSurfaceBrush;
			compositionBrush?.Dispose();
			compositionDrawingSurface?.Dispose();
			HasPicture = false;
		}
	}

	public void Frame(nint pixels, int width, int height, int stride)
	{
		ICompositionDrawingSurfaceInterop compositionDrawingSurfaceInterop = interop;
		if (compositionDrawingSurfaceInterop == null || width <= 0 || height <= 0)
		{
			return;
		}
		compositionDrawingSurfaceInterop.BeginDraw(0, ref contextId, out var updateObject, out var offset);
		try
		{
			using ID2D1DeviceContext iD2D1DeviceContext = new ID2D1DeviceContext(updateObject);
			Start(iD2D1DeviceContext, offset);
			if (!(bitmap == null))
			{
				(int, int) tuple = frameSize;
				if (tuple.Item1 == width && tuple.Item2 == height)
				{
					goto IL_00e2;
				}
			}
			brush?.Dispose();
			bitmap?.Dispose();
			bitmap = iD2D1DeviceContext.CreateBitmap(new SizeI(width, height), IntPtr.Zero, 0u, new BitmapProperties1(new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Ignore)));
			brush = iD2D1DeviceContext.CreateBitmapBrush(bitmap, new BitmapBrushProperties1(ExtendMode.Clamp, ExtendMode.Clamp, InterpolationMode.Linear));
			frameSize = (W: width, H: height);
			goto IL_00e2;
			IL_00e2:
			bitmap.CopyFromMemory(pixels, (uint)stride);
			float num = Pixels;
			float num2 = MathF.Max(num / (float)width, num / (float)height);
			brush.Transform = Matrix3x2.CreateScale(0f - num2, num2) * Matrix3x2.CreateTranslation(num / 2f + (float)width * num2 / 2f, num / 2f - (float)height * num2 / 2f);
			iD2D1DeviceContext.FillEllipse(new Ellipse(new Vector2(num / 2f, num / 2f), num / 2f, num / 2f), brush);
			HasPicture = true;
		}
		finally
		{
			compositionDrawingSurfaceInterop.EndDraw();
		}
	}

	public void Clear()
	{
		brush?.Dispose();
		bitmap?.Dispose();
		brush = null;
		bitmap = null;
		frameSize = default((int, int));
		if (!HasPicture)
		{
			return;
		}
		ICompositionDrawingSurfaceInterop compositionDrawingSurfaceInterop = interop;
		if (compositionDrawingSurfaceInterop == null)
		{
			return;
		}
		HasPicture = false;
		compositionDrawingSurfaceInterop.BeginDraw(0, ref contextId, out var updateObject, out var offset);
		try
		{
			using ID2D1DeviceContext ctx = new ID2D1DeviceContext(updateObject);
			Start(ctx, offset);
		}
		finally
		{
			compositionDrawingSurfaceInterop.EndDraw();
		}
	}

	private static void Start(ID2D1DeviceContext ctx, Native.POINT offset)
	{
		ctx.Dpi = new Vortice.Mathematics.Size(96f, 96f);
		ctx.PrimitiveBlend = PrimitiveBlend.SourceOver;
		ctx.Transform = Matrix3x2.CreateTranslation(offset.X, offset.Y);
		ctx.Clear(new Color4(0f, 0f, 0f, 0f));
	}

	public void Dispose()
	{
		brush?.Dispose();
		bitmap?.Dispose();
		brush = null;
		bitmap = null;
		try
		{
			Visual.Parent?.Children.Remove(Visual);
		}
		catch (ObjectDisposedException)
		{
		}
		try
		{
			Visual.Brush?.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
		surface?.Dispose();
		surface = null;
		interop = null;
		try
		{
			Visual.Dispose();
		}
		catch (ObjectDisposedException)
		{
		}
	}
}
