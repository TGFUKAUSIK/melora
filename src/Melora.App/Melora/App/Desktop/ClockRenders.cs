using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Localization;
using Melora.Media;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal static class ClockRenders
{
	internal enum Back
	{
		City,
		Fog,
		Sky,
		Hills,
		Lilac
	}

	private sealed record Pose(string Name, Back Back, DateTime When, Func<ClockLook, ClockLook>? Change = null, string Region = "en-GB", ClockPlace? Place = null, DesktopStyle? Scene = null, double Scale = 1.0);

	public const string Flag = "--render-clock";

	internal const int W = 1920;

	internal const int H = 1080;

	internal const int Taskbar = 48;

	public const string LiveFlag = "--render-clock-live";

	public static async Task Run(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		using LockPainter painter = new LockPainter(g, fonts);
		Artwork cover = DemoCover.Make(g, fonts);
		DateTime when = new DateTime(2025, 9, 8, 1, 45, 0);
		DateTime when2 = new DateTime(2023, 11, 17, 15, 28, 0);
		DateTime wednesday = new DateTime(2026, 4, 22, 19, 35, 0);
		DateTime when3 = new DateTime(2026, 7, 13, 23, 20, 0);
		DateTime sunday = new DateTime(2026, 11, 15, 9, 41, 0);
		DateTime when4 = new DateTime(2026, 7, 31, 22, 10, 0);
		List<Pose> list = new List<Pose>();
		list.Add(new Pose("photo", Back.Lilac, when4));
		list.Add(new Pose("city", Back.City, when));
		list.Add(new Pose("fog", Back.Fog, when2));
		list.Add(new Pose("sky-black", Back.Sky, wednesday, (ClockLook l) => l with
		{
			Ink = ClockInk.Black
		}));
		list.Add(new Pose("hills", Back.Hills, when3));
		list.Add(new Pose("no-date", Back.City, sunday, (ClockLook l) => l with
		{
			Date = false
		}));
		list.Add(new Pose("no-time", Back.City, sunday, (ClockLook l) => l with
		{
			Time = false
		}));
		list.Add(new Pose("day-only", Back.Hills, sunday, (ClockLook l) => l with
		{
			Date = false,
			Time = false
		}));
		list.Add(new Pose("black-fog", Back.Fog, sunday, (ClockLook l) => l with
		{
			Ink = ClockInk.Black
		}));
		list.Add(new Pose("cover", Back.City, sunday, (ClockLook l) => l with
		{
			Ink = ClockInk.Cover
		}));
		list.Add(new Pose("custom", Back.Hills, sunday, (ClockLook l) => l with
		{
			Ink = ClockInk.Custom,
			Custom = new Rgb(0.55, 0.95, 0.85)
		}));
		list.Add(new Pose("small", Back.City, sunday, (ClockLook l) => l with
		{
			Size = 0.5
		}));
		list.Add(new Pose("large", Back.City, wednesday, (ClockLook l) => l with
		{
			Size = 1.6
		}));
		list.Add(new Pose("glow-off", Back.City, sunday, (ClockLook l) => l with
		{
			Glow = false
		}));
		list.Add(new Pose("transparent", Back.Hills, sunday, (ClockLook l) => l with
		{
			Transparent = true
		}));
		list.Add(new Pose("transparent-fog", Back.Fog, sunday, (ClockLook l) => l with
		{
			Transparent = true
		}));
		list.Add(new Pose("12h", Back.City, sunday, null, "en-US"));
		DateTime when5 = sunday;
		DesktopStyle? scene = DesktopStyle.Turntable;
		list.Add(new Pose("scene-turntable", Back.City, when5, null, "en-GB", null, scene));
		DateTime when6 = sunday;
		scene = DesktopStyle.Sleeve;
		list.Add(new Pose("scene-sleeve", Back.Fog, when6, null, "en-GB", null, scene));
		list.Add(new Pose("4k", Back.City, wednesday, null, "en-GB", null, null, 2.0));
		list.AddRange(ClockPositions.All.Select((ClockPosition p) => new Pose("position-" + ClockPositions.Key(p), Back.City, sunday, null, "en-GB", ClockPositions.Place(p))));
		list.AddRange(ClockPositions.All.Select((ClockPosition p) => new Pose("position-" + ClockPositions.Key(p) + "-small", Back.Hills, sunday, (ClockLook l) => l with
		{
			Size = 0.5
		}, "en-GB", ClockPositions.Place(p))));
		list.AddRange(ClockPositions.All.Select((ClockPosition p) => new Pose("position-" + ClockPositions.Key(p) + "-large", Back.Fog, wednesday, (ClockLook l) => l with
		{
			Size = 1.6
		}, "en-GB", ClockPositions.Place(p))));
		list.Add(new Pose("position-top-scene", Back.City, sunday, null, "en-GB", ClockPositions.Place(ClockPosition.Top), DesktopStyle.Turntable));
		list.Add(new Pose("position-center-scene", Back.City, wednesday, null, "en-GB", ClockPositions.Place(ClockPosition.Center), DesktopStyle.Turntable));
		list.Add(new Pose("position-center-small-scene", Back.City, sunday, (ClockLook l) => l with
		{
			Size = 0.5
		}, "en-GB", ClockPositions.Place(ClockPosition.Center), DesktopStyle.Turntable));
		list.Add(new Pose("position-center-large-scene", Back.City, wednesday, (ClockLook l) => l with
		{
			Size = 1.6
		}, "en-GB", ClockPositions.Place(ClockPosition.Center), DesktopStyle.Turntable));
		list.Add(new Pose("position-bottom-scene", Back.City, sunday, null, "en-GB", ClockPositions.Place(ClockPosition.Bottom), DesktopStyle.Turntable));
		list.Add(new Pose("position-bottom-sleeve", Back.Fog, sunday, null, "en-GB", ClockPositions.Place(ClockPosition.Bottom), DesktopStyle.Sleeve));
		list.Add(new Pose("position-bottom-aura", Back.Hills, sunday, null, "en-GB", ClockPositions.Place(ClockPosition.Bottom), DesktopStyle.Aura));
		list.Add(new Pose("free-place", Back.City, sunday, null, "en-GB", new ClockPlace(0.25, 0.3)));
		list.Add(new Pose("free-place-large", Back.Hills, wednesday, (ClockLook l) => l with
		{
			Size = 1.6
		}, "en-GB", new ClockPlace(0.72, 0.68)));
		list.Add(new Pose("free-place-corner", Back.Fog, sunday, (ClockLook l) => l with
		{
			Ink = ClockInk.Black
		}, "en-GB", new ClockPlace(1.0, 1.0)));
		list.AddRange(new Back[5]
		{
			Back.City,
			Back.Fog,
			Back.Sky,
			Back.Hills,
			Back.Lilac
		}.Select((Back b) => new Pose("wallpaper-" + b.ToString().ToLowerInvariant(), b, sunday, (ClockLook l) => l with
		{
			Ink = ClockInk.Wallpaper
		})));
		list.Add(new Pose("wallpaper-sky-free", Back.Sky, wednesday, (ClockLook l) => l with
		{
			Ink = ClockInk.Wallpaper
		}, "en-GB", new ClockPlace(0.3, 0.75)));
		Pose[] array = list.ToArray();
		Dictionary<(Back, double), byte[]> backs = new Dictionary<(Back, double), byte[]>();
		Pose[] array2 = array;
		foreach (Pose pose in array2)
		{
			ClockLook clockLook = ClockLook.Default;
			if (pose.Change != null)
			{
				clockLook = pose.Change(clockLook);
			}
			if (!backs.TryGetValue((pose.Back, pose.Scale), out byte[] value))
			{
				value = (backs[(pose.Back, pose.Scale)] = Wallpaper(g, pose.Back, pose.Scale));
			}
			int num2 = (int)Math.Round(1920.0 * pose.Scale);
			int num3 = (int)Math.Round(1080.0 * pose.Scale);
			ClockState s = new ClockState
			{
				Look = clockLook,
				Width = 1920.0,
				Height = 1080.0,
				Work = new SceneRect(0.0, 0.0, 1920.0, 1032.0),
				Now = pose.When,
				Region = CultureInfo.GetCultureInfo(pose.Region),
				Art = cover,
				Place = (pose.Place ?? ClockPlace.Default),
				Wallpaper = ((clockLook.Ink == ClockInk.Wallpaper) ? WallpaperInk.Slice(value, num2, num3, new FxRect(0.0, 0.0, num2, num3), new FxRect(0.0, 0.0, num2, num3)) : null)
			};
			ClockFrame frame = ClockPieces.For(s, painter);
			byte[] top = SceneStill.Draw(g, 1920, 1080, pose.Scale, delegate(ID2D1DeviceContext ctx)
			{
				ctx.TextAntialiasMode = TextAntialiasMode.Grayscale;
				ClockPieces.Still(ctx, frame.Pieces);
			});
			byte[] array4 = (byte[])value.Clone();
			scene = pose.Scene;
			if (scene.HasValue)
			{
				DesktopStyle valueOrDefault = scene.GetValueOrDefault();
				Track demo = Track.Demo;
				SceneState sceneState = new SceneState
				{
					Width = 1920.0,
					Height = 1080.0,
					Settled = true,
					Style = valueOrDefault,
					Track = demo,
					Position = demo.Position,
					Art = cover
				};
				sceneState.Lyrics = SceneLyrics.Placeholder(sceneState.Position);
				Over(array4, SceneStill.Scene(g, fonts, sceneState, pose.Scale, (string key) => Strings.Get(key), frame.SceneTop(1920.0, 1080.0), frame.SceneBottom(1920.0, 1080.0)));
			}
			Over(array4, top);
			string path = Path.Combine(folder, "clock-" + pose.Name + ".png");
			await VisualCapture.WritePngAsync(array4, num2, num3, path);
			Console.WriteLine("wrote " + path);
		}
		await Letters(g, painter, folder);
	}

	private static async Task Letters(Graphics g, LockPainter painter, string folder)
	{
		List<string> days = (from i in Enumerable.Range(0, 7)
			select ClockText.Day(new DateTime(2026, 11, 16).AddDays(i))).ToList();
		byte[] bgraPremultiplied = SceneStill.Draw(g, 1600, 1300, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(C(0.07, 0.07, 0.09)))
			{
				ctx.FillRectangle(new RectangleF(0f, 0f, 1600f, 1300f), brush);
			}
			float num = 70f;
			foreach (string item in days)
			{
				float num2 = (float)(ClockPieces.Letters.Width(item, ClockPieces.OtherWidth) * 100.0);
				ClockPieces.Word(ctx, painter, item, new Vector2((1600f - num2) / 2f, num), 100f, C(1.0, 1.0, 1.0));
				num += 180f;
			}
		});
		string path = Path.Combine(folder, "clock-letters.png");
		await VisualCapture.WritePngAsync(bgraPremultiplied, 1600, 1300, path);
		Console.WriteLine("wrote " + path);
	}

	public static async Task Live(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		DispatcherQueue queue = DispatcherQueue.GetForCurrentThread();
		(string, double, bool)[] array = new(string, double, bool)[3]
		{
			("100", 1.0, false),
			("150", 1.5, false),
			("moved", 1.0, true)
		};
		(string Name, double Scale, bool Moved)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(string Name, double Scale, bool Moved) pose = array2[i];
			Compositor compositor = g.Compositor;
			ContainerVisual stage = compositor.CreateContainerVisual();
			stage.Size = new Vector2(1100f, 700f);
			CompositionLinearGradientBrush compositionLinearGradientBrush = compositor.CreateLinearGradientBrush();
			compositionLinearGradientBrush.StartPoint = new Vector2(0f, 0f);
			compositionLinearGradientBrush.EndPoint = new Vector2(0f, 1f);
			compositionLinearGradientBrush.ColorStops.Add(compositor.CreateColorGradientStop(0f, Windows.UI.Color.FromArgb(byte.MaxValue, 60, 52, 112)));
			compositionLinearGradientBrush.ColorStops.Add(compositor.CreateColorGradientStop(1f, Windows.UI.Color.FromArgb(byte.MaxValue, 40, 58, 128)));
			SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
			spriteVisual.Size = stage.Size;
			spriteVisual.Brush = compositionLinearGradientBrush;
			stage.Children.InsertAtBottom(spriteVisual);
			Native.RECT rECT = new Native.RECT
			{
				Left = 0,
				Top = 0,
				Right = 1100,
				Bottom = 700
			};
			Native.RECT rECT2 = rECT;
			rECT2.Bottom = 700 - (int)(40.0 * pose.Scale);
			Native.RECT work = rECT2;
			MonitorInfo monitor = new MonitorInfo(0, "render", rECT, work, pose.Scale, Primary: true, 0);
			DateTime t = new DateTime(2026, 11, 15, 9, 41, 0);
			using DesktopClockController clock = new DesktopClockController(g, fonts, queue, stage, monitor, () => t);
			clock.Update(ClockLook.Default, null, allowed: true, ClockPlace.Default);
			if (pose.Moved)
			{
				clock.Update(ClockLook.Default with
				{
					Size = 0.7
				}, null, allowed: true, ClockPositions.Place(ClockPosition.Top));
				await Task.Delay(1800);
			}
			string path = Path.Combine(folder, "clock-live-" + pose.Name + ".png");
			await VisualCapture.SavePngAsync(g, stage, 1100, 700, path);
			Console.WriteLine("wrote " + path);
		}
	}

	private static void Over(byte[] under, byte[] top)
	{
		for (int i = 0; i < under.Length; i += 4)
		{
			int num = top[i + 3];
			if (num != 0)
			{
				for (int j = 0; j < 3; j++)
				{
					under[i + j] = (byte)Math.Min(255, top[i + j] + under[i + j] * (255 - num) / 255);
				}
			}
		}
	}

	private static Color4 C(double r, double g, double b, double a = 1.0)
	{
		return new Color4((float)r, (float)g, (float)b, (float)a);
	}

	internal static byte[] Wallpaper(Graphics g, Back back, double scale)
	{
		return SceneStill.Draw(g, 1920, 1080, scale, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF value = new RectangleF(0f, 0f, 1920f, 1080f);
			Random random = new Random((int)(7 + back));
			switch (back)
			{
			case Back.City:
			{
				using (ID2D1LinearGradientBrush brush2 = LockPainter.UnitGradient(ctx, value, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), (0f, C(0.03, 0.03, 0.04)), (0.6f, C(0.06, 0.06, 0.07)), (1f, C(0.1, 0.09, 0.09))))
				{
					ctx.FillRectangle(value, brush2);
				}
				Skyline(ctx, random, 928.8f, C(0.02, 0.02, 0.025));
				for (int k = 0; k < 70; k++)
				{
					Vector2 at = new Vector2(random.NextSingle() * 1920f, 1080f * (0.62f + random.NextSingle() * 0.36f));
					float r = 3f + random.NextSingle() * 9f;
					Color4 colour = ((random.NextDouble() < 0.7) ? C(1.0, 0.78, 0.45, 0.25 + random.NextDouble() * 0.5) : C(0.8, 0.9, 1.0, 0.2 + random.NextDouble() * 0.4));
					Soft(ctx, at, r, colour);
				}
				Grain(ctx, random, 2400, 0.12);
				break;
			}
			case Back.Fog:
			{
				using (ID2D1LinearGradientBrush brush5 = LockPainter.UnitGradient(ctx, value, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), (0f, C(0.6, 0.6, 0.66)), (0.7f, C(0.66, 0.66, 0.7)), (1f, C(0.6, 0.62, 0.64))))
				{
					ctx.FillRectangle(value, brush5);
				}
				Pines(ctx, random, 1058.4f, 26, 150f, C(0.48, 0.5, 0.54, 0.55));
				Pines(ctx, random, 1101.6f, 14, 260f, C(0.28, 0.31, 0.33, 0.85));
				for (int n = 0; n < 160; n++)
				{
					Soft(ctx, new Vector2(random.NextSingle() * 1920f, random.NextSingle() * 1080f), 1.5f + random.NextSingle() * 2.5f, C(1.0, 1.0, 1.0, 0.25 + random.NextDouble() * 0.35));
				}
				break;
			}
			case Back.Sky:
			{
				using (ID2D1LinearGradientBrush brush4 = LockPainter.UnitGradient(ctx, value, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), (0f, C(0.5, 0.6, 0.94)), (0.65f, C(0.64, 0.72, 0.98)), (1f, C(0.56, 0.64, 0.9))))
				{
					ctx.FillRectangle(value, brush4);
				}
				Hills(ctx, 777.60004f, 110f, C(0.44, 0.52, 0.84), 0.4f);
				Hills(ctx, 907.19995f, 90f, C(0.32, 0.4, 0.72), 1.9f);
				for (int m = 0; m < 420; m++)
				{
					Vector2 vector = new Vector2(random.NextSingle() * 1920f, 1080f * (0.35f + random.NextSingle() * 0.65f));
					float num = 1.2f + random.NextSingle() * 2.8f;
					Soft(ctx, vector + new Vector2(0f, num * 0.4f), num, C(0.1, 0.14, 0.3, 0.22));
					Soft(ctx, vector, num * 0.8f, C(1.0, 1.0, 1.0, 0.35));
				}
				break;
			}
			case Back.Lilac:
			{
				using (ID2D1LinearGradientBrush brush3 = LockPainter.UnitGradient(ctx, value, new Vector2(0.3f, 0f), new Vector2(0.7f, 1f), (0f, C(0.42, 0.42, 0.66)), (0.5f, C(0.47, 0.47, 0.74)), (1f, C(0.4, 0.4, 0.66))))
				{
					ctx.FillRectangle(value, brush3);
				}
				for (int l = 0; l < 40; l++)
				{
					Vector2 at2 = new Vector2(random.NextSingle() * 1920f, random.NextSingle() * 1080f);
					float r2 = 80f + random.NextSingle() * 260f;
					Soft(ctx, at2, r2, (random.NextDouble() < 0.5) ? C(0.62, 0.62, 0.9, 0.18) : C(0.25, 0.22, 0.45, 0.16));
				}
				Grain(ctx, random, 3000, 0.05);
				break;
			}
			default:
			{
				using (ID2D1LinearGradientBrush brush = LockPainter.UnitGradient(ctx, value, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), (0f, C(0.36, 0.32, 0.62)), (0.55f, C(0.42, 0.38, 0.68)), (1f, C(0.3, 0.32, 0.62))))
				{
					ctx.FillRectangle(value, brush);
				}
				for (int i = 0; i < 90; i++)
				{
					Soft(ctx, new Vector2(random.NextSingle() * 1920f, random.NextSingle() * 1080f * 0.6f), 1f + random.NextSingle() * 2.2f, C(1.0, 1.0, 1.0, 0.4 + random.NextDouble() * 0.5));
				}
				for (int j = 0; j < 6; j++)
				{
					Soft(ctx, new Vector2(random.NextSingle() * 1920f, random.NextSingle() * 1080f * 0.5f), 7f, C(1.0, 1.0, 1.0, 0.5));
				}
				Hills(ctx, 669.6f, 200f, C(0.24, 0.3, 0.64), 0.9f);
				Hills(ctx, 864f, 120f, C(0.17, 0.23, 0.52), 2.6f);
				Hills(ctx, 1004.4f, 70f, C(0.12, 0.16, 0.4), 4.1f);
				break;
			}
			}
		});
	}

	private static void Soft(ID2D1DeviceContext ctx, Vector2 at, float r, Color4 colour)
	{
		Color4 color = new Color4(colour.R, colour.G, colour.B, colour.A * 0.6f);
		Color4 color2 = new Color4(colour.R, colour.G, colour.B, 0f);
		using ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[3]
		{
			new GradientStop(0f, in colour),
			new GradientStop(0.55f, in color),
			new GradientStop(1f, in color2)
		});
		using ID2D1RadialGradientBrush brush = ctx.CreateRadialGradientBrush(new RadialGradientBrushProperties(in at, Vector2.Zero, r, r), gradientStopCollection);
		ctx.FillEllipse(new Ellipse(in at, r, r), brush);
	}

	private static void Grain(ID2D1DeviceContext ctx, Random random, int count, double alpha)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(C(1.0, 1.0, 1.0, alpha));
		for (int i = 0; i < count; i++)
		{
			ctx.FillRectangle(new RectangleF(random.NextSingle() * 1920f, random.NextSingle() * 1080f, 1.2f, 1.2f), brush);
		}
	}

	private static void Skyline(ID2D1DeviceContext ctx, Random random, float level, Color4 colour)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(colour);
		float num2;
		for (float num = 0f; num < 1920f; num += num2 + random.NextSingle() * 12f)
		{
			num2 = 30f + random.NextSingle() * 90f;
			float num3 = 30f + random.NextSingle() * 160f;
			ctx.FillRectangle(new RectangleF(num, level - num3, num2, 1080f - level + num3), brush);
		}
	}

	private static void Pines(ID2D1DeviceContext ctx, Random random, float ground, int count, float tall, Color4 colour)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(colour);
		for (int i = 0; i < count; i++)
		{
			float num = random.NextSingle() * 1920f;
			float num2 = tall * (0.6f + random.NextSingle() * 0.6f);
			float num3 = num2 * 0.22f;
			using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
			using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
			{
				iD2D1GeometrySink.BeginFigure(new Vector2(num, ground - num2), FigureBegin.Filled);
				for (int j = 1; j <= 4; j++)
				{
					float num4 = ground - num2 + num2 * (float)j / 4.4f;
					iD2D1GeometrySink.AddLine(new Vector2(num + num3 * (float)j / 4f, num4));
					iD2D1GeometrySink.AddLine(new Vector2(num + num3 * (float)j / 8f, num4 - num2 * 0.04f));
				}
				iD2D1GeometrySink.AddLine(new Vector2(num + 3f, ground));
				iD2D1GeometrySink.AddLine(new Vector2(num - 3f, ground));
				for (int num5 = 4; num5 >= 1; num5--)
				{
					float num6 = ground - num2 + num2 * (float)num5 / 4.4f;
					iD2D1GeometrySink.AddLine(new Vector2(num - num3 * (float)num5 / 8f, num6 - num2 * 0.04f));
					iD2D1GeometrySink.AddLine(new Vector2(num - num3 * (float)num5 / 4f, num6));
				}
				iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
				iD2D1GeometrySink.Close();
			}
			ctx.FillGeometry(iD2D1PathGeometry, brush);
		}
	}

	private static void Hills(ID2D1DeviceContext ctx, float level, float height, Color4 colour, float phase)
	{
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(new Vector2(0f, 1080f), FigureBegin.Filled);
			for (int i = 0; i <= 1920; i += 16)
			{
				iD2D1GeometrySink.AddLine(new Vector2(i, level - height * (0.5f + 0.3f * MathF.Sin((float)i / 260f + phase) + 0.2f * MathF.Sin((float)i / 97f + 2f * phase))));
			}
			iD2D1GeometrySink.AddLine(new Vector2(1920f, 1080f));
			iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
			iD2D1GeometrySink.Close();
		}
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(colour);
		ctx.FillGeometry(iD2D1PathGeometry, brush);
	}
}
