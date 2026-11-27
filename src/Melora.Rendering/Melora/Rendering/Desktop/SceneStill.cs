using System;
using System.Numerics;
using System.Runtime.InteropServices;
using SharpGen.Runtime;
using Vortice;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.Rendering.Desktop;

public static class SceneStill
{
	public static byte[] Draw(Graphics g, int width, int height, double scale, Action<ID2D1DeviceContext> draw)
	{
		int num = (int)Math.Round((double)width * scale);
		int num2 = (int)Math.Round((double)height * scale);
		using ID2D1DeviceContext iD2D1DeviceContext = g.D2D.CreateDeviceContext(DeviceContextOptions.None);
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		float num3 = (float)(96.0 * scale);
		using ID2D1Bitmap1 iD2D1Bitmap = iD2D1DeviceContext.CreateBitmap(new SizeI(num, num2), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, num3, num3, BitmapOptions.Target | BitmapOptions.CannotDraw));
		using ID2D1Bitmap1 iD2D1Bitmap2 = iD2D1DeviceContext.CreateBitmap(new SizeI(num, num2), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, num3, num3, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
		iD2D1DeviceContext.Target = iD2D1Bitmap;
		iD2D1DeviceContext.Dpi = new Size(num3, num3);
		iD2D1DeviceContext.BeginDraw();
		iD2D1DeviceContext.Clear(new Color4(0f, 0f, 0f, 0f));
		draw(iD2D1DeviceContext);
		Result result = iD2D1DeviceContext.EndDraw();
		if (result.Failure)
		{
			throw new InvalidOperationException($"Direct2D couldn't draw the picture: 0x{result.Code:X8}");
		}
		iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
		MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
		byte[] array = new byte[num * num2 * 4];
		for (int i = 0; i < num2; i++)
		{
			Marshal.Copy(mappedRectangle.Bits + (nint)(i * mappedRectangle.Pitch), array, i * num * 4, num * 4);
		}
		iD2D1Bitmap2.Unmap();
		return array;
	}

	public static byte[] Scene(Graphics g, Fonts fonts, SceneState state, double scale, Func<string, string> text, double top = 0.0, double bottom = 0.0)
	{
		return Draw(g, (int)state.Width, (int)state.Height, scale, delegate(ID2D1DeviceContext ctx)
		{
			ScenePaint paint = new ScenePaint(g, fonts);
			foreach (ScenePiece item in ScenePieces.For(state, paint, text))
			{
				PiecePose piecePose = ScenePieces.Snapped(item, ScenePieces.Below(item, ScenePieces.Pose(item, state), state, top, bottom), scale);
				if (!(piecePose.Opacity <= 0.0))
				{
					using ID2D1CommandList image = Melora.Rendering.Desktop.Draw.Record(ctx, item.Paint);
					ctx.Transform = Matrix3x2.CreateTranslation(-item.Anchor) * Matrix3x2.CreateScale((float)piecePose.Scale) * Matrix3x2.CreateRotation((float)(piecePose.Rotation * Math.PI / 180.0)) * Matrix3x2.CreateTranslation(piecePose.Position);
					if (piecePose.Opacity < 1.0)
					{
						LayerParameters1 layerParameters = new LayerParameters1
						{
							ContentBounds = new RawRectF(0f, 0f, (float)item.Width, (float)item.Height),
							MaskTransform = Matrix3x2.Identity,
							Opacity = (float)piecePose.Opacity,
							MaskAntialiasMode = AntialiasMode.PerPrimitive
						};
						ctx.PushLayer(layerParameters, null);
						ctx.DrawImage(image, InterpolationMode.HighQualityCubic);
						ctx.PopLayer();
					}
					else
					{
						ctx.DrawImage(image, InterpolationMode.HighQualityCubic);
					}
					ctx.Transform = Matrix3x2.Identity;
				}
			}
		});
	}
}
