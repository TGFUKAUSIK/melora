using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Lock;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Rendering.WallpaperFx;
using Melora.Weather;
using Vortice;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal static class WallpaperFxRender
{
	public const string Flag = "--render-wallpaper-fx";

	private const int ScreenW = 1470;

	private const int ScreenH = 956;

	public static async Task Run(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		Artwork art = await Picture(g);
		FxRect screen = new FxRect(0.0, 0.0, 1470.0, 956.0);
		(string, double, double)[] array = new(string, double, double)[3]
		{
			("left", -1.0, 0.0),
			("middle", 0.0, 0.0),
			("bottom-right", 1.0, 1.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, double, double) tuple = array[i];
			string item = tuple.Item1;
			double item2 = tuple.Item2;
			double item3 = tuple.Item3;
			double x = 735.0 * (1.0 + item2);
			double y = 478.0 * (1.0 + item3);
			FxRect placed = Parallax.Aim(screen, screen, 1.0, x, y);
			await Save(SceneStill.Draw(g, 1470, 956, 1.0, delegate(ID2D1DeviceContext ctx)
			{
				WallpaperPicture.Fill(ctx, art, R(placed));
				Marks(ctx, placed, x, y);
			}), 1470, 956, folder, "parallax-" + item + ".png");
		}
		FxRect a = new FxRect(0.0, 0.0, 960.0, 600.0);
		FxRect b = new FxRect(960.0, 120.0, 640.0, 480.0);
		FxRect box = FxRect.Around(new global::_003C_003Ez__ReadOnlyArray<FxRect>(new FxRect[2] { a, b }));
		double x2 = box.Right - 1.0;
		double y2 = box.Bottom - 1.0;
		await Save(SceneStill.Draw(g, (int)box.Width + 24, (int)box.Height, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.12f, 0.12f, 0.13f));
			ctx.FillRectangle(new RectangleF(0f, 0f, (float)box.Width + 24f, (float)box.Height), brush);
			(FxRect, int)[] array4 = new(FxRect, int)[2]
			{
				(a, 0),
				(b, 24)
			};
			for (int j = 0; j < array4.Length; j++)
			{
				(FxRect, int) tuple4 = array4[j];
				FxRect item4 = tuple4.Item1;
				int item5 = tuple4.Item2;
				FxRect fxRect = Parallax.Aim(box, item4, 1.0, x2, y2);
				RectangleF value2 = new RectangleF((float)(item4.X + (double)item5), (float)item4.Y, (float)item4.Width, (float)item4.Height);
				ctx.PushAxisAlignedClip(value2, AntialiasMode.Aliased);
				WallpaperPicture.Fill(ctx, art, new RectangleF(value2.X + (float)fxRect.X, value2.Y + (float)fxRect.Y, (float)fxRect.Width, (float)fxRect.Height));
				ctx.PopAxisAlignedClip();
			}
		}), (int)box.Width + 24, (int)box.Height, folder, "parallax-span.png");
		await SpanStill(g, art, folder, "span-owner.png", new FxRect[2]
		{
			new FxRect(-1920.0, 0.0, 1920.0, 1080.0),
			new FxRect(0.0, 0.0, 1920.0, 1080.0)
		});
		await SpanStill(g, art, folder, "span-three.png", new FxRect[3]
		{
			new FxRect(-1280.0, 200.0, 1280.0, 1024.0),
			new FxRect(0.0, 0.0, 2560.0, 1440.0),
			new FxRect(2560.0, -300.0, 1080.0, 1920.0)
		});
		await OwnerDesk(g, art, folder);
		(string Name, Precip P)[] weathers = new(string, Precip)[4]
		{
			("rain", new Precip(PrecipKind.Rain, 0.7, Thunder: false)),
			("heavy-rain", new Precip(PrecipKind.Rain, 1.0, Thunder: true)),
			("snow", new Precip(PrecipKind.Snow, 0.7, Thunder: false)),
			("sleet", new Precip(PrecipKind.Sleet, 0.45, Thunder: false))
		};
		(string Name, Precip P)[] array2 = weathers;
		for (int i = 0; i < array2.Length; i++)
		{
			var (text, p) = array2[i];
			await Save(SceneStill.Draw(g, 1470, 956, 1.0, delegate(ID2D1DeviceContext ctx)
			{
				WallpaperPicture.Fill(ctx, art, new RectangleF(0f, 0f, 1470f, 956f));
				WeatherPaint.Draw(ctx, p, 1470f, 956f, 3.2);
			}), 1470, 956, folder, "weather-" + text + ".png");
		}
		LockPainter painter = new LockPainter(g, fonts);
		try
		{
			ID2D1Bitmap1 backdrop = painter.Backdrop(art, 1470f, 956f, 1f, 70.0, 1.0);
			try
			{
				DateTime now = new DateTime(2026, 7, 31, 22, 10, 0);
				await Save(SceneStill.Draw(g, 1470, 956, 1.0, delegate(ID2D1DeviceContext ctx)
				{
					LockPainter.DrawBackdrop(ctx, backdrop, 1470f, 956f, 0.12);
					painter.LockFace(ctx, 1470f, now, LockClockFont.Rounded, glass: false, dark: false);
					WeatherPaint.Draw(ctx, new Precip(PrecipKind.Rain, 0.7, Thunder: false), 1470f, 956f, 7.5);
				}), 1470, 956, folder, "lock-rain.png");
			}
			finally
			{
				if ((object)backdrop != null)
				{
					((IDisposable)backdrop).Dispose();
				}
			}
		}
		finally
		{
			if (painter != null)
			{
				((IDisposable)painter).Dispose();
			}
		}
		ContainerVisual containerVisual = g.Compositor.CreateContainerVisual();
		(string, Precip)[] array3 = weathers;
		for (int num = 0; num < array3.Length; num++)
		{
			var (value, precip) = array3[num];
			using WeatherField weatherField = new WeatherField(g, containerVisual, new Vector2(1470f, 956f), precip);
			weatherField.Run(on: false);
			weatherField.Run(on: true);
			Console.WriteLine($"weather field ({value}): {weatherField.Root.Children.Count} visuals, its animations accepted");
		}
		containerVisual.Dispose();
	}

	private static async Task SpanStill(Graphics g, Artwork art, string folder, string name, FxRect[] monitors)
	{
		FxRect box = FxRect.Around(monitors);
		FxRect[] order = monitors.OrderBy((FxRect m) => m.X).ToArray();
		double a = box.Width * 0.25 + (double)(16 * (order.Length - 1));
		double rowH = box.Height * 0.25;
		int w = (int)Math.Ceiling(a);
		int h = (int)Math.Ceiling(rowH * 2.0 + 16.0);
		Artwork[] slices = order.Select(delegate(FxRect m)
		{
			(int, int, int, int)? tuple = SpanSlice.Pixels(art.Width, art.Height, box, m);
			if (!tuple.HasValue)
			{
				return (Artwork)null;
			}
			(int, int, int, int) valueOrDefault = tuple.GetValueOrDefault();
			return ArtworkCut.Cut(art, valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3, valueOrDefault.Item4);
		}).ToArray();
		await Save(SceneStill.Draw(g, w, h, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.12f, 0.12f, 0.13f));
			ctx.FillRectangle(new RectangleF(0f, 0f, w, h), brush);
			for (int i = 0; i < order.Length; i++)
			{
				FxRect monitor = order[i];
				float x = (float)((monitor.X - box.X) * 0.25 + (double)(16 * i));
				float y = (float)((monitor.Y - box.Y) * 0.25);
				RectangleF value = new RectangleF(x, y, (float)(monitor.Width * 0.25), (float)(monitor.Height * 0.25));
				FxRect fxRect = Parallax.Aim(box, monitor, 0.0, box.X + box.Width / 2.0, box.Y + box.Height / 2.0);
				ctx.PushAxisAlignedClip(value, AntialiasMode.Aliased);
				WallpaperPicture.Fill(ctx, art, new RectangleF(value.X + (float)(fxRect.X * 0.25), value.Y + (float)(fxRect.Y * 0.25), (float)(fxRect.Width * 0.25), (float)(fxRect.Height * 0.25)));
				ctx.PopAxisAlignedClip();
				RectangleF rect = new RectangleF(value.X, value.Y + (float)rowH + 16f, value.Width, value.Height);
				Artwork artwork = slices[i];
				if (artwork != null)
				{
					WallpaperPicture.Fill(ctx, artwork, rect);
				}
			}
		}), w, h, folder, name);
	}

	private static async Task OwnerDesk(Graphics g, Artwork art, string folder)
	{
		FxRect fxRect = new FxRect(-1920.0, 0.0, 1920.0, 1080.0);
		FxRect fxRect2 = new FxRect(0.0, 0.0, 1920.0, 1080.0);
		FxRect[] monitors = new FxRect[2] { fxRect, fxRect2 };
		FxRect box = FxRect.Around(monitors);
		(string, FxRect)[] array = new(string, FxRect)[2]
		{
			("left", fxRect),
			("main", fxRect2)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (value, fxRect3) = array[i];
			var (value2, value3) = DesktopLayerPlace.InParent((int)fxRect3.X, (int)fxRect3.Y, (int)box.X, (int)box.Y);
			Console.WriteLine($"owner's desk: the {value} monitor ({fxRect3.X},{fxRect3.Y}) has its window at {value2},{value3} in explorer's desktop window ({box.X},{box.Y} {box.Width}×{box.Height})");
		}
		Precip rain = new Precip(PrecipKind.Rain, 0.7, Thunder: false);
		bool[][] shows = new bool[3][]
		{
			new bool[2] { false, true },
			new bool[2] { true, false },
			new bool[2] { true, true }
		};
		int w = (int)Math.Ceiling(box.Width * 0.2) + 12;
		int rowH = (int)Math.Ceiling(box.Height * 0.2);
		int h = rowH * shows.Length + 14 * (shows.Length - 1);
		bool[] array2 = new bool[2] { false, true };
		foreach (bool span in array2)
		{
			double[] array3 = new double[2] { 0.0, 0.5 };
			foreach (double amount in array3)
			{
				await Save(SceneStill.Draw(g, w, h, 1.0, delegate(ID2D1DeviceContext ctx)
				{
					using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.12f, 0.12f, 0.13f));
					ctx.FillRectangle(new RectangleF(0f, 0f, w, h), brush);
					using ID2D1SolidColorBrush iD2D1SolidColorBrush = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 0.9f));
					using ID2D1SolidColorBrush iD2D1SolidColorBrush2 = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 0.25f));
					using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 0.45f));
					for (int l = 0; l < shows.Length; l++)
					{
						float num = l * (rowH + 14);
						IReadOnlyList<(bool, FxRect)> readOnlyList = FxMonitors.Desk(monitors, shows[l], span, parallax: true, amount, 1500.0, 860.0);
						for (int m = 0; m < monitors.Length; m++)
						{
							FxRect fxRect4 = monitors[m];
							RectangleF value4 = new RectangleF((float)((fxRect4.X - box.X) * 0.2 + (double)(12 * m)), num + (float)((fxRect4.Y - box.Y) * 0.2), (float)(fxRect4.Width * 0.2), (float)(fxRect4.Height * 0.2));
							var (flag, fxRect5) = readOnlyList[m];
							ctx.PushAxisAlignedClip(value4, AntialiasMode.Aliased);
							WallpaperPicture.Fill(ctx, art, new RectangleF(value4.X + (float)(fxRect5.X * 0.2), value4.Y + (float)(fxRect5.Y * 0.2), (float)(fxRect5.Width * 0.2), (float)(fxRect5.Height * 0.2)));
							if (flag)
							{
								float num2 = (float)(fxRect4.Width / 3.0);
								float num3 = num2 * value4.Height / value4.Width;
								ctx.Transform = Matrix3x2.CreateScale(value4.Width / num2, value4.Height / num3) * Matrix3x2.CreateTranslation(value4.X, value4.Y);
								WeatherPaint.Draw(ctx, rain, num2, num3, 3.2, m + 1);
								ctx.Transform = Matrix3x2.Identity;
							}
							ctx.PopAxisAlignedClip();
							ctx.DrawRectangle((RawRectF)value4, flag ? iD2D1SolidColorBrush : iD2D1SolidColorBrush2, flag ? 1.5f : 1f);
						}
						Vector2 point = new Vector2((float)((1500.0 - box.X) * 0.2 + 12.0), num + (float)((860.0 - box.Y) * 0.2));
						ctx.DrawEllipse(new Ellipse(in point, 7f, 7f), brush2, 3.5f);
						ctx.DrawEllipse(new Ellipse(in point, 7f, 7f), iD2D1SolidColorBrush, 1.6f);
					}
				}), w, h, folder, $"owner-{(span ? "span" : "own")}-{amount * 100.0:0}.png");
			}
		}
	}

	private static void Marks(ID2D1DeviceContext ctx, FxRect placed, double x, double y)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 0.9f));
		using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 0.45f));
		Vector2 point = new Vector2((float)Math.Clamp(x, 14.0, 1456.0), (float)Math.Clamp(y, 14.0, 942.0));
		ctx.DrawEllipse(new Ellipse(in point, 11f, 11f), brush2, 4f);
		ctx.DrawEllipse(new Ellipse(in point, 11f, 11f), brush, 2f);
		Vector2 vector = new Vector2((float)(placed.X + placed.Width / 2.0), (float)(placed.Y + placed.Height / 2.0));
		ctx.DrawLine(vector - new Vector2(16f, 0f), vector + new Vector2(16f, 0f), brush, 1.5f);
		ctx.DrawLine(vector - new Vector2(0f, 16f), vector + new Vector2(0f, 16f), brush, 1.5f);
	}

	private static RectangleF R(FxRect r)
	{
		return new RectangleF((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height);
	}

	private static async Task Save(byte[] pixels, int w, int h, string folder, string name)
	{
		string path = Path.Combine(folder, name);
		await VisualCapture.WritePngAsync(pixels, w, h, path);
		Console.WriteLine("wrote " + path);
	}

	private static async Task<Artwork> Picture(Graphics g)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int num = Array.IndexOf(commandLineArgs, "--picture");
		bool flag = num >= 0 && num + 1 < commandLineArgs.Length && File.Exists(commandLineArgs[num + 1]);
		Artwork artwork = default(Artwork);
		if (flag)
		{
			artwork = await WallpaperPicture.DecodeFillAsync(commandLineArgs[num + 1], 2400, 1500);
			flag = artwork != null;
		}
		if (flag)
		{
			return artwork;
		}
		byte[] pixels = SceneStill.Draw(g, 2400, 1500, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[3]
			{
				new GradientStop(0f, new Color4(0.1f, 0.13f, 0.3f)),
				new GradientStop(0.55f, new Color4(0.62f, 0.38f, 0.52f)),
				new GradientStop(0.8f, new Color4(0.98f, 0.66f, 0.42f))
			});
			using ID2D1LinearGradientBrush brush = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(0f, 0f), new Vector2(0f, 1080f)), gradientStopCollection);
			ctx.FillRectangle(new RectangleF(0f, 0f, 2400f, 1500f), brush);
			using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(new Color4(1f, 0.88f, 0.62f));
			ctx.FillEllipse(new Ellipse(new Vector2(1632f, 825f), 110f, 110f), brush2);
			Ridge(ctx, 780f, 140f, 0.0021f, 1.3f, new Color4(0.36f, 0.27f, 0.42f));
			Ridge(ctx, 900.00006f, 110f, 0.0034f, 0.4f, new Color4(0.22f, 0.17f, 0.3f));
			Ridge(ctx, 1020f, 80f, 0.0052f, 2.1f, new Color4(0.12f, 0.1f, 0.18f));
			using ID2D1GradientStopCollection gradientStopCollection2 = ctx.CreateGradientStopCollection(new GradientStop[2]
			{
				new GradientStop(0f, new Color4(0.55f, 0.36f, 0.45f)),
				new GradientStop(1f, new Color4(0.06f, 0.07f, 0.14f))
			});
			using ID2D1LinearGradientBrush brush3 = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(new Vector2(0f, 1110f), new Vector2(0f, 1500f)), gradientStopCollection2);
			ctx.FillRectangle(new RectangleF(0f, 1110f, 2400f, 390f), brush3);
			using ID2D1SolidColorBrush brush4 = ctx.CreateSolidColorBrush(new Color4(1f, 0.85f, 0.6f, 0.35f));
			for (int i = 0; i < 9; i++)
			{
				ctx.FillRectangle(new RectangleF(1512f + (float)(i * 7 % 60), 1155f + (float)(i * 28), 240 - i * 22, 4f), brush4);
			}
			using ID2D1SolidColorBrush brush5 = ctx.CreateSolidColorBrush(new Color4(0.05f, 0.05f, 0.09f));
			for (int j = 0; j < 13; j++)
			{
				ctx.FillRectangle(new RectangleF(40 + j * 190, 1050f, 10f, 90 - j % 3 * 20), brush5);
			}
		});
		return new Artwork
		{
			Key = "render:landscape",
			Width = 2400,
			Height = 1500,
			Pixels = pixels
		};
	}

	private static void Ridge(ID2D1DeviceContext ctx, float baseY, float height, float freq, float phase, Color4 colour)
	{
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(new Vector2(0f, 1500f), FigureBegin.Filled);
			for (int i = 0; i <= 2400; i += 24)
			{
				float y = baseY - height * (0.55f + 0.3f * MathF.Sin((float)i * freq + phase) + 0.15f * MathF.Sin((float)i * freq * 3.1f + phase * 2f));
				iD2D1GeometrySink.AddLine(new Vector2(i, y));
			}
			iD2D1GeometrySink.AddLine(new Vector2(2400f, 1500f));
			iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
			iD2D1GeometrySink.Close();
		}
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(colour);
		ctx.FillGeometry(iD2D1PathGeometry, brush);
	}
}
