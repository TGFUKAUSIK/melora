using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Lock;
using Melora.Media;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Settings;
using Melora.Weather;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Melora.App.Preview;

internal static class PreviewRenders
{
	public const string Flag = "--render-previews";

	public const int Wide = 750;

	public const int GroupWide = 710;

	public const double GroupAspect = 2.2;

	public static async Task Run(Graphics g, string folder)
	{
		LockPainter painter;
		Artwork cover;
		DateTime now;
		Track song;
		int groupH;
		DateTime widest;
		using (Fonts fonts = new Fonts(g.DWrite))
		{
			painter = new LockPainter(g, fonts);
			try
			{
				cover = DemoCover.Make(g, fonts);
				Artwork landscape = Landscape(g, warm: true);
				Artwork own = Landscape(g, warm: false);
				now = new DateTime(2026, 11, 12, 9, 41, 0);
				song = Track.Demo;
				int wideH = (int)Math.Round(421.875);
				groupH = (int)Math.Round(322.7272727272727);
				LockLook cardLook = Lock();
				await SaveLock("lock.png", cardLook, null);
				string[] array = new string[3] { "background", "clock", "player" };
				foreach (string text in array)
				{
					await SaveLock("lock-" + text + ".png", cardLook, text);
				}
				await SaveLock("lock-picture-sharp.png", Lock(delegate(MeloraSettings s)
				{
					s.LockBlur = 0.0;
				}, LockBackdropKind.Picture, own), null);
				await SaveLock("lock-bare.png", Lock(Bare), null);
				await SaveLock("lock-bare-player.png", Lock(Bare), "player");
				await SaveLock("lock-weekday-glass.png", Lock(delegate(MeloraSettings s)
				{
					s.LockBlur = 0.4;
					s.LockClockFont = "mond";
					s.LockClockGlass = true;
					s.LockGlass = "dark";
				}, LockBackdropKind.Picture, landscape), null);
				await SaveLock("lock-ultrawide.png", cardLook, null, 3440f, 1440f);
				widest = new DateTime(2026, 11, 18, 10, 58, 0);
				(string, string)[] array2 = new(string, string)[2]
				{
					("rounded", "rounded"),
					("weekday", "mond")
				};
				double[] array3;
				for (int i = 0; i < array2.Length; i++)
				{
					(string, string) tuple = array2[i];
					string face = tuple.Item1;
					string key = tuple.Item2;
					array3 = new double[3] { 0.5, 1.0, 1.5 };
					foreach (double size in array3)
					{
						await SaveLock($"lock-clocksize{Percent(size)}-{face}.png", Clock(key, size), null);
						await SaveLock($"lock-clock-size{Percent(size)}-{face}.png", Clock(key, size), "clock");
					}
				}
				foreach (LockClockFont item in LockClockFonts.All.Where(delegate(LockClockFont f)
				{
					bool flag = ((f == LockClockFont.Rounded || f == LockClockFont.Mond) ? true : false);
					return !flag;
				}))
				{
					await SaveLock("lock-clock-size150-" + LockClockFonts.Key(item) + ".png", Clock(LockClockFonts.Key(item), 1.5), "clock");
				}
				await SaveLock("lock-clock-size150-weekday-ultrawide.png", Clock("mond", 1.5), "clock", 3440f, 1440f);
				array3 = new double[2] { 1.0, 1.5 };
				foreach (double clock in array3)
				{
					bool[] array4 = new bool[2] { true, false };
					foreach (bool record in array4)
					{
						double[] array5 = new double[3] { 0.6, 1.0, 1.6 };
						foreach (double size2 in array5)
						{
							await SaveLock($"lock-player-size{Percent(size2)}-{(record ? "record" : "bare")}{((clock == 1.0) ? "" : "-clock150")}.png", Lock(delegate(MeloraSettings s)
							{
								s.LockRecord = record;
								s.LockPlayerSize = size2;
								s.LockClockSize = clock;
							}), "player");
						}
					}
				}
				PreviewMonitor monitor = new PreviewMonitor(1920.0, 1080.0, new SceneRect(0.0, 0.0, 1920.0, 1032.0));
				DeskLook desk = new DeskLook(landscape, ClockLook.Default, ClockPositions.Place(ClockPosition.Center), ClockShown: true, ClockFaint: false, PlayerShown: true, PlayerFaint: false, PlayerUnderClock: true, DesktopPlaces.OfPosition(DesktopPlayerPlace.Center), 1.0, 0.0, song, cover, new DateTime(2026, 7, 31, 22, 10, 0), CultureInfo.GetCultureInfo("en-GB"));
				await Save("desktop-clock.png", 750, wideH, () => PreviewPainter.DesktopScreen(g, painter, desk, monitor, null, 750, wideH));
				await Save("desktop-player.png", 710, groupH, () => PreviewPainter.DesktopScreen(g, painter, desk, monitor, "player", 710, groupH));
				await Save("desktop-player-card.png", 710, groupH, () => PreviewPainter.DesktopScreen(g, painter, desk with
				{
					PlayerOpacity = 1.0,
					PlayerSize = 1.4,
					PlayerUnderClock = false,
					PlayerAt = DesktopPlaces.OfPosition(DesktopPlayerPlace.Bottom)
				}, monitor, "player", 710, groupH));
				await Save("desktop-clock-off.png", 750, wideH, () => PreviewPainter.DesktopScreen(g, painter, desk with
				{
					ClockFaint = true,
					PlayerShown = false
				}, monitor, null, 750, wideH));
				Precip rain = new Precip(PrecipKind.Rain, 0.7, Thunder: false);
				FxLook one = new FxLook(new global::_003C_003Ez__ReadOnlySingleElementList<FxMonitor>(new FxMonitor(new FxRect(0.0, 0.0, 1920.0, 1080.0), 1.0, Main: true, landscape)), null, Span: false, Parallax: true, 1.0, rain);
				await Save("wallpaperFx.png", 750, wideH, () => PreviewPainter.WallpaperFx(g, one, 750, wideH));
				FxMonitor[] owners = new FxMonitor[2]
				{
					new FxMonitor(new FxRect(-1920.0, 0.0, 1920.0, 1080.0), 1.0, Main: false, null),
					new FxMonitor(new FxRect(0.0, 0.0, 2560.0, 1440.0), 1.0, Main: true, null)
				};
				List<SceneRect> list = new List<SceneRect>();
				list.AddRange(owners.Select((FxMonitor m) => new SceneRect(m.Bounds.X, m.Bounds.Y, m.Bounds.Width, m.Bounds.Height)));
				int spanH = (int)Math.Round(750.0 / DeskLayout.Aspect(new global::_003C_003Ez__ReadOnlyList<SceneRect>(list)));
				await Save("wallpaperFx-span.png", 750, spanH, () => PreviewPainter.WallpaperFx(g, new FxLook(owners, landscape, Span: true, Parallax: true, 0.5, null), 750, spanH));
				FxMonitor[] three = new FxMonitor[3]
				{
					new FxMonitor(new FxRect(-2560.0, 0.0, 2560.0, 1440.0), 1.25, Main: false, null),
					new FxMonitor(new FxRect(0.0, 0.0, 2560.0, 1440.0), 1.0, Main: true, null),
					new FxMonitor(new FxRect(2560.0, -260.0, 1080.0, 1920.0), 1.0, Main: false, null)
				};
				List<SceneRect> list2 = new List<SceneRect>();
				list2.AddRange(three.Select((FxMonitor m) => new SceneRect(m.Bounds.X, m.Bounds.Y, m.Bounds.Width, m.Bounds.Height)));
				int threeH = (int)Math.Round(750.0 / DeskLayout.Aspect(new global::_003C_003Ez__ReadOnlyList<SceneRect>(list2)));
				await Save("wallpaperFx-span3.png", 750, threeH, () => PreviewPainter.WallpaperFx(g, new FxLook(three, landscape, Span: true, Parallax: false, 0.5, new Precip(PrecipKind.Snow, 0.7, Thunder: false)), 750, threeH));
				FxMonitor[] left = new FxMonitor[2]
				{
					owners[0],
					owners[1]with
					{
						Covered = false
					}
				};
				await Save("wallpaperFx-span-one.png", 750, spanH, () => PreviewPainter.WallpaperFx(g, new FxLook(left, landscape, Span: true, Parallax: true, 0.5, rain), 750, spanH));
			}
			finally
			{
				if (painter != null)
				{
					((IDisposable)painter).Dispose();
				}
			}
		}
		static void Bare(MeloraSettings s)
		{
			s.LockRecord = false;
			s.LockPlayerOpacity = 0.5;
			s.LockPlayerSize = 1.3;
			s.LockGlass = "frosted";
		}
		LockLook Clock(string lockClockFont, double lockClockSize)
		{
			return Lock(delegate(MeloraSettings s)
			{
				s.LockClockFont = lockClockFont;
				s.LockClockSize = lockClockSize;
			})with
			{
				Now = widest
			};
		}
		LockLook Lock(Action<MeloraSettings>? set = null, LockBackdropKind kind = LockBackdropKind.Cover, Artwork? picture = null)
		{
			MeloraSettings MeloraSettings = new MeloraSettings();
			set?.Invoke(MeloraSettings);
			return LockLook.From(MeloraSettings, kind, picture ?? cover, song, cover, now);
		}
		static string Percent(double num3)
		{
			return $"{(int)Math.Round(num3 * 100.0)}";
		}
		async Task Save(string name, int w, int h, Func<byte[]> draw)
		{
			draw();
			Stopwatch stopwatch = Stopwatch.StartNew();
			byte[] bgraPremultiplied = draw();
			long ms = stopwatch.ElapsedMilliseconds;
			string path = Path.Combine(folder, name);
			await VisualCapture.WritePngAsync(bgraPremultiplied, w, h, path);
			Console.WriteLine($"wrote {path} ({w}x{h}, drawn in {ms} ms)");
		}
		Task SaveLock(string name, LockLook look, string? part, float screenW = 1920f, float screenH = 1080f)
		{
			int h;
			int w;
			if (part != null)
			{
				int num3 = groupH;
				h = num3;
				w = 710;
			}
			else
			{
				int num3 = (int)Math.Round(750f * screenH / screenW);
				h = num3;
				w = 750;
			}
			return Save(name, w, h, () => PreviewPainter.LockScreen(g, painter, look, screenW, screenH, part, w, h));
		}
	}

	private static Color4 C(double r, double g, double b, double a = 1.0)
	{
		return new Color4((float)r, (float)g, (float)b, (float)a);
	}

	private static Artwork Landscape(Graphics g, bool warm)
	{
		byte[] pixels = SceneStill.Draw(g, 2400, 1500, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF value = new RectangleF(0f, 0f, 2400f, 1500f);
			using (ID2D1LinearGradientBrush brush = LockPainter.UnitGradient(ctx, value, Vector2.Zero, new Vector2(0f, 0.75f), (0f, warm ? C(0.1, 0.13, 0.3) : C(0.03, 0.12, 0.16)), (0.6f, warm ? C(0.62, 0.38, 0.52) : C(0.1, 0.36, 0.4)), (1f, warm ? C(0.98, 0.66, 0.42) : C(0.55, 0.75, 0.7))))
			{
				ctx.FillRectangle(value, brush);
			}
			using (ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(warm ? C(1.0, 0.88, 0.62) : C(0.92, 0.96, 0.9)))
			{
				ctx.FillEllipse(new Ellipse(new Vector2(2400f * (warm ? 0.68f : 0.25f), 1500f * (warm ? 0.55f : 0.3f)), 110f, 110f), brush2);
			}
			Random random = new Random(warm ? 7 : 11);
			for (int i = 0; i < 3; i++)
			{
				float num = 1500f * (0.52f + (float)i * 0.08f);
				float num2 = 140 - i * 30;
				using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
				using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
				{
					iD2D1GeometrySink.BeginFigure(new Vector2(0f, 1500f), FigureBegin.Filled);
					float num3 = random.NextSingle() * 6f;
					float num4 = 0.002f + (float)i * 0.0015f;
					for (int j = 0; j <= 2400; j += 24)
					{
						iD2D1GeometrySink.AddLine(new Vector2(j, num - num2 * (0.55f + 0.3f * MathF.Sin((float)j * num4 + num3) + 0.15f * MathF.Sin((float)j * num4 * 3.1f + num3 * 2f))));
					}
					iD2D1GeometrySink.AddLine(new Vector2(2400f, 1500f));
					iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
					iD2D1GeometrySink.Close();
				}
				double num5 = (double)i / 2.0;
				using ID2D1SolidColorBrush brush3 = ctx.CreateSolidColorBrush(warm ? C(0.36 - 0.24 * num5, 0.27 - 0.17 * num5, 0.42 - 0.24 * num5) : C(0.06 + 0.02 * num5, 0.2 - 0.1 * num5, 0.22 - 0.1 * num5));
				ctx.FillGeometry(iD2D1PathGeometry, brush3);
			}
			using (ID2D1LinearGradientBrush brush4 = LockPainter.UnitGradient(ctx, new RectangleF(0f, 1140f, 2400f, 360f), Vector2.Zero, new Vector2(0f, 1f), (0f, warm ? C(0.55, 0.36, 0.45) : C(0.1, 0.3, 0.32)), (1f, warm ? C(0.06, 0.07, 0.14) : C(0.01, 0.04, 0.06))))
			{
				ctx.FillRectangle(new RectangleF(0f, 1140f, 2400f, 360f), brush4);
			}
			using ID2D1SolidColorBrush brush5 = ctx.CreateSolidColorBrush(C(0.05, 0.05, 0.09));
			for (int k = 0; k < 13; k++)
			{
				ctx.FillRectangle(new RectangleF(40 + k * 190, 1080f, 10f, 90 - k % 3 * 20), brush5);
			}
		});
		return new Artwork
		{
			Key = (warm ? "render:preview-landscape" : "render:preview-own"),
			Width = 2400,
			Height = 1500,
			Pixels = pixels
		};
	}
}
