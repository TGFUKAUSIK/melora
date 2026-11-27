using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.App.Desktop;
using Melora.App.Lock;
using Melora.Audio;
using Melora.Desktop;
using Melora.Lock;
using Melora.Rendering;
using Melora.Rendering.WallpaperFx;
using Melora.Settings;
using Melora.Weather;
using SharpGen.Runtime;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.App.Preview;

internal static class PreviewPainter
{
	private const float CoverCorner = 6f;

	public const double FaintOpacity = 0.4;

	public static byte[] Draw(Graphics g, int pw, int ph, SceneRect view, Action<ID2D1DeviceContext, Matrix3x2> draw)
	{
		using ID2D1DeviceContext iD2D1DeviceContext = g.D2D.CreateDeviceContext(DeviceContextOptions.None);
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		using ID2D1Bitmap1 iD2D1Bitmap = iD2D1DeviceContext.CreateBitmap(new SizeI(pw, ph), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target | BitmapOptions.CannotDraw));
		using ID2D1Bitmap1 iD2D1Bitmap2 = iD2D1DeviceContext.CreateBitmap(new SizeI(pw, ph), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
		iD2D1DeviceContext.Target = iD2D1Bitmap;
		iD2D1DeviceContext.TextAntialiasMode = TextAntialiasMode.Grayscale;
		iD2D1DeviceContext.BeginDraw();
		iD2D1DeviceContext.Clear(new Color4(0f, 0f, 0f, 0f));
		float scale = (float)((double)pw / view.Width);
		Matrix3x2 arg = (iD2D1DeviceContext.Transform = Matrix3x2.CreateTranslation((float)(0.0 - view.X), (float)(0.0 - view.Y)) * Matrix3x2.CreateScale(scale));
		draw(iD2D1DeviceContext, arg);
		Result result = iD2D1DeviceContext.EndDraw();
		if (result.Failure)
		{
			throw new InvalidOperationException($"Direct2D couldn't draw the example: 0x{result.Code:X8}");
		}
		iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
		MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
		try
		{
			byte[] array = new byte[pw * ph * 4];
			for (int i = 0; i < ph; i++)
			{
				Marshal.Copy(mappedRectangle.Bits + (nint)(i * mappedRectangle.Pitch), array, i * pw * 4, pw * 4);
			}
			return array;
		}
		finally
		{
			iD2D1Bitmap2.Unmap();
		}
	}

	private static Matrix3x2 At(float x, float y, Matrix3x2 at)
	{
		return Matrix3x2.CreateTranslation(x, y) * at;
	}

	private static void Faded(ID2D1DeviceContext ctx, double opacity, Action draw)
	{
		if (opacity >= 1.0)
		{
			draw();
			return;
		}
		ctx.PushLayer(new LayerParameters1
		{
			ContentBounds = new RectangleF(-100000f, -100000f, 200000f, 200000f),
			MaskTransform = Matrix3x2.Identity,
			Opacity = (float)opacity
		}, null);
		draw();
		ctx.PopLayer();
	}

	public static byte[] LockScreen(Graphics g, LockPainter p, LockLook look, float screenW, float screenH, string? part, int pw, int ph)
	{
		float num = (float)LockLayout.Zoom(screenW, screenH);
		float w = screenW / num;
		float h = screenH / num;
		double clockSize = LockClockLook.Size(look.ClockSize);
		double num2 = Looks.Size(look.PlayerSize);
		(double, double) tuple = LockPlayerFit.Sized(w, h, num2, clockSize);
		double u = tuple.Item1;
		double top = tuple.Item2;
		SceneRect view = PreviewViews.Fit(screen: new SceneRect(0.0, 0.0, w, h), part: PreviewViews.LockPart(part, w, h, num2, clockSize, look.Record), aspect: (double)pw / (double)ph);
		float scale = MathF.Min((float)((double)pw / view.Width), 1600f / MathF.Max(w, h));
		double blurRadius = LockBackdrops.BlurRadius(look.Blur);
		double saturation = LockBackdrops.Saturation(look.Kind, quiet: false);
		ID2D1Bitmap1 backdrop = p.Backdrop(look.Picture, w, h, scale, blurRadius, saturation);
		try
		{
			CardPainter cards = new CardPainter(p);
			return Draw(g, pw, ph, view, delegate(ID2D1DeviceContext ctx, Matrix3x2 at)
			{
				LockPainter.DrawBackdrop(ctx, backdrop, w, h, LockBackdrops.Darken(quiet: false));
				p.LockFace(ctx, w, look.Now, look.Font, look.GlassClock, dark: false, 0f, clockSize);
				LockPlayer(ctx, at, p, cards, look, w, (float)u, (float)top);
				ctx.Transform = at;
			});
		}
		finally
		{
			if ((object)backdrop != null)
			{
				((IDisposable)backdrop).Dispose();
			}
		}
	}

	private static void LockPlayer(ID2D1DeviceContext ctx, Matrix3x2 at, LockPainter p, CardPainter cards, LockLook look, float w, float u, float top)
	{
		LockPlacement lockPlacement = LockLayout.Place(LockMode.Normal, look.Record, stage: false, showDevices: false);
		float num = (w - (float)LockLayout.Window.Width * u) / 2f;
		float num2 = num + (float)lockPlacement.CardCenterX * u;
		float num3 = top + (float)lockPlacement.CardTop * u;
		CardContent cardContent = new CardContent
		{
			Track = look.Track,
			Outputs = new global::_003C_003Ez__ReadOnlySingleElementList<OutputDevice>(new OutputDevice("speakers", "Speakers", OutputKind.Speakers)),
			CurrentOutput = "speakers",
			Volume = 0.6,
			Glass = look.Glass,
			Opacity = look.CardOpacity
		};
		if (lockPlacement.Bare)
		{
			CardShape bare = CardShape.Bare;
			float num4 = (float)(bare.Base.Width * (double)u * bare.Zoom);
			BareCard(ctx, at, p, cards, num2 - num4 / 2f, num3, u, cardContent, look.Art);
			return;
		}
		CardShape normal = CardShape.Normal;
		float num5 = (float)((double)u * normal.Zoom);
		float num6 = (float)normal.Base.Width * num5;
		float num7 = 24f * num5;
		ctx.Transform = At(num2 - num6 / 2f - num7, num3 - num7, at);
		cards.Body(ctx, num7, num5, normal, cardContent);
		Scrub(ctx, at, cards, normal, num5, num2 - num6 / 2f, num3, cardContent);
		float d = 120f * u;
		float x = num + (float)lockPlacement.VinylCenter.X * u - d / 2f;
		float num8 = top + (float)lockPlacement.VinylCenter.Y * u - d / 2f;
		ctx.Transform = At(x, num8 + d * 0.065f, at);
		p.Blurred(ctx, (double)d * 0.08, delegate(ID2D1DeviceContext iD2D1DeviceContext)
		{
			using ID2D1SolidColorBrush brush = iD2D1DeviceContext.CreateSolidColorBrush(LockPainter.Black(0.45));
			iD2D1DeviceContext.FillEllipse(new Ellipse(new Vector2(d / 2f, d / 2f), d / 2f * 0.98f, d / 2f * 0.98f), brush);
		});
		ctx.Transform = At(x, num8, at);
		Painter.DrawVinylDisc(ctx, look.Art, d);
		Painter.DrawVinylSheen(ctx, d);
		float num9 = (float)lockPlacement.CoverSize * u;
		float x2 = num + (float)lockPlacement.CoverCenter.X * u - num9 / 2f;
		float y = top + (float)lockPlacement.CoverCenter.Y * u - num9 / 2f;
		Cover(ctx, at, p, cards, x2, y, num9, u, (float)lockPlacement.CoverRadius * u, look.CardOpacity, look.Art);
	}

	private static void BareCard(ID2D1DeviceContext ctx, Matrix3x2 at, LockPainter p, CardPainter cards, float left, float top, float u, CardContent content, Artwork? art)
	{
		CardShape bare = CardShape.Bare;
		float num = (float)((double)u * bare.Zoom);
		float num2 = 24f * num;
		ctx.Transform = At(left - num2, top - num2, at);
		cards.Body(ctx, num2, num, bare, content);
		Scrub(ctx, at, cards, bare, num, left, top, content);
		SceneRect cover = bare.Cover;
		float side = (float)cover.Width * num;
		Cover(ctx, at, p, cards, left + (float)cover.X * num, top + (float)cover.Y * num, side, u, 6f * u, content.Opacity, art);
	}

	private static void Scrub(ID2D1DeviceContext ctx, Matrix3x2 at, CardPainter cards, CardShape shape, float cu, float cardLeft, float cardTop, CardContent content)
	{
		(float Left, float Top, float Width, float Height) tuple = CardPainter.ScrubBox(shape, cu);
		float item = tuple.Left;
		float item2 = tuple.Top;
		float item3 = tuple.Width;
		float item4 = tuple.Height;
		float num = CardPainter.ScrubRoom(cu, content.Opacity);
		double num2 = Math.Max(content.Track?.Duration ?? 0.0, 1.0);
		double shown = Math.Clamp(content.Track?.Position ?? 0.0, 0.0, num2);
		ctx.Transform = At(cardLeft + item - num, cardTop + item2 - num, at);
		cards.Scrub(ctx, item3, item4, num, cu, shape, shown, num2, held: false, content.Opacity);
	}

	private static void Cover(ID2D1DeviceContext ctx, Matrix3x2 at, LockPainter p, CardPainter cards, float x, float y, float side, float u, float corner, double opacity, Artwork? art)
	{
		float num = (float)((CardLook.Clamp(opacity) >= 1.0) ? 6 : 12) * u;
		ctx.Transform = At(x - num, y - num + 2f * u, at);
		cards.CoverShadow(ctx, side, num, u, corner, opacity);
		ctx.Transform = At(x, y, at);
		RectangleF rectangleF = new RectangleF(0f, 0f, side, side);
		using ID2D1RoundedRectangleGeometry iD2D1RoundedRectangleGeometry = p.Rounded(rectangleF, corner);
		if (art == null)
		{
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.Gray(0.3)))
			{
				ctx.FillGeometry(iD2D1RoundedRectangleGeometry, brush);
				return;
			}
		}
		LockPainter.DrawFill(ctx, LockPainter.ArtBitmap(ctx, art), art.Width, art.Height, rectangleF, iD2D1RoundedRectangleGeometry);
	}

	public static byte[] DesktopScreen(Graphics g, LockPainter p, DeskLook look, PreviewMonitor monitor, string? part, int pw, int ph)
	{
		double width = monitor.Width;
		double height = monitor.Height;
		ClockFrame frame = null;
		if (look.ClockShown)
		{
			ClockState s = new ClockState
			{
				Look = look.Clock with
				{
					On = true
				},
				Width = width,
				Height = height,
				Work = monitor.Work,
				Now = look.Now,
				Region = look.Region,
				Art = look.Art,
				Place = look.ClockAt,
				Wallpaper = look.Sample
			};
			frame = ClockPieces.For(s, p);
		}
		ClockBlock? obj;
		if ((object)frame != null)
		{
			ClockFrame clockFrame = frame;
			if (!look.ClockFaint)
			{
				obj = new ClockBlock(clockFrame.Left, clockFrame.Top, clockFrame.Right, clockFrame.Bottom, clockFrame.Cap);
				goto IL_0143;
			}
		}
		obj = null;
		goto IL_0143;
		IL_0143:
		ClockBlock? clock = obj;
		(double, double, double) tuple = DesktopPlayerLayout.Place(width, height, monitor.Work, look.PlayerUnderClock, look.PlayerAt, clock, look.PlayerSize);
		double left = tuple.Item1;
		double top = tuple.Item2;
		double unit = tuple.Item3;
		SceneRect sceneRect = new SceneRect(0.0, 0.0, width, height);
		SceneRect view = ((!(part == "player")) ? PreviewViews.Fit(sceneRect, (double)pw / (double)ph, sceneRect) : PreviewViews.Fit(PreviewViews.DesktopPlayerPart(left, top, unit, look.PlayerSize), (double)pw / (double)ph, sceneRect));
		CardPainter cards = new CardPainter(p);
		CardContent content = new CardContent
		{
			Track = look.Track,
			Output = false,
			Opacity = CardLook.Clamp(look.PlayerOpacity)
		};
		return Draw(g, pw, ph, view, delegate(ID2D1DeviceContext ctx, Matrix3x2 at)
		{
			Artwork wallpaper = look.Wallpaper;
			if (wallpaper != null)
			{
				WallpaperPicture.Fill(ctx, wallpaper, new RectangleF(0f, 0f, (float)width, (float)height));
			}
			else
			{
				using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.Gray(0.2));
				ctx.FillRectangle(new RectangleF(0f, 0f, (float)width, (float)height), brush);
			}
			if (frame != null)
			{
				Faded(ctx, look.ClockFaint ? 0.4 : 1.0, delegate
				{
					ClockPieces.Still(ctx, frame.Pieces);
				});
			}
			if (look.PlayerShown)
			{
				Faded(ctx, look.PlayerFaint ? 0.4 : 1.0, delegate
				{
					BareCard(ctx, at, p, cards, (float)left, (float)top, (float)unit, content, look.Art);
				});
			}
			ctx.Transform = at;
		});
	}

	public static byte[] WallpaperFx(Graphics g, FxLook look, int pw, int ph)
	{
		IReadOnlyList<FxMonitor> readOnlyList2;
		if (!look.Span || look.Monitors.Count <= 1)
		{
			IReadOnlyList<FxMonitor> readOnlyList = new global::_003C_003Ez__ReadOnlySingleElementList<FxMonitor>(look.Monitors.FirstOrDefault((FxMonitor m) => m.Main) ?? look.Monitors[0]);
			readOnlyList2 = readOnlyList;
		}
		else
		{
			readOnlyList2 = look.Monitors;
		}
		IReadOnlyList<FxMonitor> monitors = readOnlyList2;
		bool many = monitors.Count > 1;
		List<SceneRect> list = new List<SceneRect>();
		list.AddRange(monitors.Select((FxMonitor m) => new SceneRect(m.Bounds.X, m.Bounds.Y, m.Bounds.Width, m.Bounds.Height)));
		DeskFit fit = DeskLayout.Fit(new global::_003C_003Ez__ReadOnlyList<SceneRect>(list), many ? ((float)pw - 12f) : ((float)pw), many ? ((float)ph - 12f) : ((float)ph));
		float ox = (float)(((double)pw - fit.Width) / 2.0);
		float oy = (float)(((double)ph - fit.Height) / 2.0);
		List<FxRect> list2 = monitors.Select((FxMonitor m) => m.Bounds).ToList();
		FxRect box = FxRect.Around(list2);
		FxRect fxRect = ((look.Span && many) ? box : list2[0]);
		double fx = fxRect.X + fxRect.Width / 2.0 * (1.0 + FxPreview.Pointer.X);
		double fy = fxRect.Y + fxRect.Height / 2.0 * (1.0 + FxPreview.Pointer.Y);
		List<bool> list3 = new List<bool>();
		list3.AddRange(monitors.Select((FxMonitor m) => m.Covered));
		List<FxRect> slices = (from d in FxMonitors.Desk(list2, new global::_003C_003Ez__ReadOnlyList<bool>(list3), look.Span && many, look.Parallax, look.Amount, fx, fy)
			select d.Picture).ToList();
		return Draw(g, pw, ph, new SceneRect(0.0, 0.0, pw, ph), delegate(ID2D1DeviceContext ctx, Matrix3x2 at)
		{
			float k = (float)fit.Scale;
			for (int i = 0; i < monitors.Count; i++)
			{
				FxMonitor m = monitors[i];
				SceneRect place = fit.Places[i];
				float num = (many ? 1.5f : 0f);
				RectangleF r = new RectangleF(ox + (float)place.X + num, oy + (float)place.Y + num, (float)place.Width - 2f * num, (float)place.Height - 2f * num);
				float num2 = (many ? 4 : 0);
				using ID2D1RoundedRectangleGeometry iD2D1RoundedRectangleGeometry = ctx.Factory.CreateRoundedRectangleGeometry(new RoundedRectangle
				{
					Rect = r,
					RadiusX = num2,
					RadiusY = num2
				});
				LockPainter.ClipTo(ctx, iD2D1RoundedRectangleGeometry, delegate
				{
					Artwork artwork = ((look.Span && many) ? look.SpanPicture : m.Picture);
					FxRect fxRect2 = slices[i];
					RectangleF rect = new RectangleF(ox + (float)(place.X + fxRect2.X * (double)k), oy + (float)(place.Y + fxRect2.Y * (double)k), (float)(fxRect2.Width * (double)k), (float)(fxRect2.Height * (double)k));
					if (artwork != null)
					{
						WallpaperPicture.Fill(ctx, artwork, rect);
					}
					else
					{
						using ID2D1SolidColorBrush brush4 = ctx.CreateSolidColorBrush(LockPainter.Gray(0.2));
						ctx.FillRectangle(r, brush4);
					}
					if (m.Covered)
					{
						Precip weather = look.Weather;
						if ((object)weather != null && weather.Kind != PrecipKind.None)
						{
							float num4 = MathF.Min((float)(m.Bounds.Width / m.Scale), r.Width * 1.6f);
							float num5 = num4 * r.Height / r.Width;
							ctx.Transform = Matrix3x2.CreateScale(r.Width / num4, r.Height / num5) * At(r.X, r.Y, at);
							WeatherPaint.Draw(ctx, weather, num4, num5, 3.2, i + 1);
							ctx.Transform = at;
						}
					}
				});
				if (many)
				{
					using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White(m.Main ? 0.55 : 0.25));
					ctx.DrawGeometry(iD2D1RoundedRectangleGeometry, brush, m.Main ? 1.2f : 0.8f);
				}
			}
			if (look.Parallax && monitors.Any((FxMonitor fxMonitor) => fxMonitor.Covered))
			{
				Vector2 point = new Vector2(ox + (float)((fx - box.X) * (double)k), oy + (float)((fy - box.Y) * (double)k));
				float num3 = MathF.Max(5f, MathF.Min(pw, ph) * 0.028f);
				using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.Black(0.45));
				using ID2D1SolidColorBrush brush3 = ctx.CreateSolidColorBrush(LockPainter.White(0.92));
				ctx.DrawEllipse(new Ellipse(in point, num3, num3), brush2, 3.5f);
				ctx.DrawEllipse(new Ellipse(in point, num3, num3), brush3, 1.6f);
			}
		});
	}
}
