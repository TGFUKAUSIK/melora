using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Melora.App.Desktop;
using Melora.Audio;
using Melora.Desktop;
using Melora.Live;
using Melora.Localization;
using Melora.Lock;
using Melora.Media;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App.Lock;

internal static class LockRender
{
	private sealed class Placeholder : ILockLyrics
	{
		public LockLyricsStatus Status => LockLyricsStatus.Synced;

		public IReadOnlyList<LockLyricLine> Lines { get; } = (from i in Enumerable.Range(0, 12)
			select new LockLyricLine(i, 66 + i * 4, $"Placeholder lyric line {i + 1}")).ToList();

		public bool WordStyle => false;

		public bool WhiteBackdrop => false;

		public bool OpenOnLock => false;

		public bool KeepScreenOn => true;

		public event Action? Changed
		{
			add
			{
			}
			remove
			{
			}
		}
	}

	public const string Flag = "--render-lock";

	public const string BareFlag = "--render-bare-card";

	private static readonly Vector2 Screen = new Vector2(1470f, 956f);

	private static readonly Track NotPlaying = new Track("", "", "", Playing: false, 0.0, 0.0, "");

	private static DateTime Now => new DateTime(2026, 11, 12, 9, 41, 0);

	public static async Task Run(Graphics g, string flag, string folder, bool demo)
	{
		Fonts fonts = new Fonts(g.DWrite);
		LockPainter painter;
		Track song;
		Artwork art;
		double position;
		Placeholder lyrics;
		try
		{
			painter = new LockPainter(g, fonts);
			try
			{
				song = (demo ? Track.Demo : null);
				art = (demo ? DemoCover.Make(g, fonts) : null);
				if (flag == "--render-bare-card" && song == null)
				{
					song = new Track("Spotify", "VIBE", "Some Artist", Playing: true, 57.0, 260.0, "render:vibe", "", "", Video: false, "", Controls: true, false);
					byte[] array = new byte[360000];
					for (int i = 0; i < array.Length; i += 4)
					{
						array[i] = 26;
						array[i + 1] = 20;
						array[i + 2] = 158;
						array[i + 3] = byte.MaxValue;
					}
					art = new Artwork
					{
						Key = "render:vibe",
						Width = 300,
						Height = 300,
						Pixels = array
					};
				}
				position = song?.Position ?? 0.0;
				lyrics = new Placeholder();
				if (flag == "--render-bare-card")
				{
					Vector2 pro14 = new Vector2(1512f, 982f);
					using LockScene bare = Scene(pro14, 1f, LockMode.Normal, record: false);
					await Save(g, bare.Root, pro14, 1f, Path.Combine(folder, "bare-card-screen.png"));
					double item = LockLayout.Fit(pro14.X, pro14.Y).U;
					LockSize bareCardSize = LockLayout.BareCardSize;
					Vector2 vector = new Vector2((float)(bareCardSize.Width * item + 80.0), (float)(bareCardSize.Height * item + 80.0));
					using LockScene alone = Scene(pro14, 2f, LockMode.Normal, record: false);
					ContainerVisual containerVisual = g.Compositor.CreateContainerVisual();
					containerVisual.Size = vector;
					double item2 = LockLayout.Fit(pro14.X, pro14.Y).Top;
					alone.Root.Offset = new Vector3((0f - (pro14.X - vector.X)) / 2f, (float)(0.0 - (item2 + 273.0 * item) + 40.0), 0f);
					containerVisual.Children.InsertAtTop(alone.Root);
					await Save(g, containerVisual, vector, 2f, Path.Combine(folder, "bare-card.png"));
					return;
				}
				(string, LockMode)[] array2 = new(string, LockMode)[3]
				{
					("normal", LockMode.Normal),
					("enlarged", LockMode.Enlarged),
					("lyrics", LockMode.Lyrics)
				};
				for (int j = 0; j < array2.Length; j++)
				{
					var (text, mode) = array2[j];
					using LockScene alone = Scene(Screen, 1f, mode);
					await Save(g, alone.Root, Screen, 1f, Path.Combine(folder, "wallpaper-" + text + ".png"));
				}
				if (((ReadOnlySpan<string>)Environment.GetCommandLineArgs()).Contains("--clock"))
				{
					await ClockSizes(g, folder, (Vector2 size, float scale5, LockClockFont font, bool glassClock, double clockSize, DateTime? when) => Scene(size, scale5, LockMode.Normal, record: true, devices: false, font, glassClock, 1.0, 1.0, clockSize, when), (Vector2 size, float scale5, double clockSize) => DesktopView(size, scale5, DesktopStyle.Sleeve, auraLyrics: false, clockSize));
					return;
				}
				await Backgrounds(g, painter, folder, (Vector2 size, float scale5, LockMode mode3, bool record, bool devices2) => Scene(size, scale5, mode3, record, devices2));
				if (((ReadOnlySpan<string>)Environment.GetCommandLineArgs()).Contains("--backgrounds"))
				{
					return;
				}
				List<(DesktopStyle, bool)> list = new List<(DesktopStyle, bool)>();
				list.AddRange(DesktopStyles.All.Select((DesktopStyle s) => (s: s, false)));
				list.Add((DesktopStyle.Aura, true));
				(DesktopStyle, bool)[] array3 = list.ToArray();
				(DesktopStyle style, bool lyrics)[] array4 = array3;
				for (int j = 0; j < array4.Length; j++)
				{
					var (desktopStyle, flag2) = array4[j];
					using LockScene alone = DesktopView(Screen, 1f, desktopStyle, flag2);
					await Save(g, alone.Root, Screen, 1f, Path.Combine(folder, "wallpaper-desktop-" + DesktopStyles.Raw(desktopStyle) + (flag2 ? "-lyrics" : "") + ".png"));
				}
				await Save(g, Picture(painter, Screen, 1f, delegate(ID2D1DeviceContext ctx)
				{
					painter.LockFace(ctx, Screen.X, Now, LockClockFont.Rounded, glass: false, dark: false);
				}), Screen, 1f, Path.Combine(folder, "lockface.png"));
				(string, Vector2)[] array5 = new(string, Vector2)[8]
				{
					("1366x768", new Vector2(1366f, 768f)),
					("1536x864", new Vector2(1536f, 864f)),
					("1920x1080", new Vector2(1920f, 1080f)),
					("1707x960", new Vector2(1707f, 960f)),
					("2560x1440", new Vector2(2560f, 1440f)),
					("3072x1728", new Vector2(3072f, 1728f)),
					("3840x2160", new Vector2(3840f, 2160f)),
					("3440x1440", new Vector2(3440f, 1440f))
				};
				for (int j = 0; j < array5.Length; j++)
				{
					(string, Vector2) tuple3 = array5[j];
					string name = tuple3.Item1;
					Vector2 pro14 = tuple3.Item2;
					array2 = new(string, LockMode)[2]
					{
						("normal", LockMode.Normal),
						("lyrics", LockMode.Lyrics)
					};
					for (int num = 0; num < array2.Length; num++)
					{
						(string, LockMode) tuple4 = array2[num];
						string item3 = tuple4.Item1;
						LockMode item4 = tuple4.Item2;
						float scale = PictureScale(pro14);
						using LockScene alone = Scene(pro14, scale, item4);
						await Save(g, alone, pro14, scale, Path.Combine(folder, $"pc-{name}-{item3}.png"));
					}
				}
				array5 = new(string, Vector2)[2]
				{
					("1920x1080", new Vector2(1920f, 1080f)),
					("3440x1440", new Vector2(3440f, 1440f))
				};
				for (int j = 0; j < array5.Length; j++)
				{
					(string, Vector2) tuple3 = array5[j];
					string name = tuple3.Item1;
					Vector2 pro14 = tuple3.Item2;
					(string, LockMode, bool, double, double)[] array6 = new(string, LockMode, bool, double, double)[8]
					{
						("opacity0", LockMode.Normal, true, 1.0, 0.0),
						("opacity50", LockMode.Normal, true, 1.0, 0.5),
						("bare-opacity0", LockMode.Normal, false, 1.0, 0.0),
						("bare-opacity50", LockMode.Normal, false, 1.0, 0.5),
						("size60", LockMode.Normal, true, 0.6, 1.0),
						("size160", LockMode.Normal, true, 1.6, 1.0),
						("size160-lyrics", LockMode.Lyrics, true, 1.6, 1.0),
						("size60-opacity0", LockMode.Normal, false, 0.6, 0.0)
					};
					for (int num = 0; num < array6.Length; num++)
					{
						(string, LockMode, bool, double, double) tuple5 = array6[num];
						string item5 = tuple5.Item1;
						LockMode item6 = tuple5.Item2;
						bool item7 = tuple5.Item3;
						double item8 = tuple5.Item4;
						double item9 = tuple5.Item5;
						float scale2 = PictureScale(pro14);
						using LockScene alone = Scene(pro14, scale2, item6, item7, devices: false, LockClockFont.Rounded, glassClock: false, item8, item9);
						await Save(g, alone, pro14, scale2, Path.Combine(folder, $"pc-{name}-player-{item5}.png"));
					}
				}
				array5 = new(string, Vector2)[2]
				{
					("1366x768", new Vector2(1366f, 768f)),
					("3840x2160", new Vector2(3840f, 2160f))
				};
				for (int j = 0; j < array5.Length; j++)
				{
					(string, Vector2) tuple6 = array5[j];
					string item10 = tuple6.Item1;
					Vector2 item11 = tuple6.Item2;
					float scale3 = PictureScale(item11);
					using LockScene alone = DesktopView(item11, scale3, DesktopStyle.Sleeve, auraLyrics: false);
					await Save(g, alone, item11, scale3, Path.Combine(folder, "pc-" + item10 + "-desktop-sleeve.png"));
				}
				(string, Vector2, float)[] array7 = new(string, Vector2, float)[2]
				{
					("wallpaper-normal", Screen, 1f),
					("pc-1920x1080-normal", new Vector2(1920f, 1080f), 0.5f)
				};
				for (int j = 0; j < array7.Length; j++)
				{
					(string, Vector2, float) tuple7 = array7[j];
					string name = tuple7.Item1;
					Vector2 pro14 = tuple7.Item2;
					float scale4 = tuple7.Item3;
					bool[] array8 = new bool[2] { false, true };
					foreach (bool flag3 in array8)
					{
						using LockScene alone = Scene(pro14, scale4, LockMode.Normal, record: true, devices: false, LockClockFont.Mond, flag3);
						await Save(g, alone, pro14, scale4, Path.Combine(folder, name + "-mond" + (flag3 ? "-glass" : "") + ".png"));
					}
				}
				(string, LockClockFont)[] array9 = new(string, LockClockFont)[2]
				{
					("clockfont", LockClockFont.Rounded),
					("clockfont-mond", LockClockFont.Mond)
				};
				for (int j = 0; j < array9.Length; j++)
				{
					(string, LockClockFont) tuple8 = array9[j];
					string item12 = tuple8.Item1;
					LockClockFont item13 = tuple8.Item2;
					Vector2 vector2 = new Vector2((float)ClockFontCorner.Expanded.Width, (float)ClockFontCorner.Expanded.Height);
					using LockScene alone = Scene(Screen, 2f, LockMode.Normal, record: true, devices: false, item13);
					alone.ToggleFonts(true);
					ContainerVisual containerVisual2 = Gradient(g.Compositor, vector2, (r: 0.28, g: 0.2, b: 0.34), (r: 0.5, g: 0.28, b: 0.24));
					Visual visual = alone.Root.Children.Last();
					alone.Root.Children.Remove(visual);
					visual.Offset = Vector3.Zero;
					containerVisual2.Children.InsertAtTop(visual);
					await Save(g, containerVisual2, vector2, 2f, Path.Combine(folder, item12 + ".png"));
				}
				LockClockFont[] all = LockClockFonts.All;
				foreach (LockClockFont face in all)
				{
					Vector2 top = new Vector2(Screen.X, 300f);
					await Save(g, Picture(painter, top, 1f, delegate(ID2D1DeviceContext ctx)
					{
						using ID2D1Bitmap1 backdrop = painter.Backdrop(art, top.X, Screen.Y, 1f, 70.0, 1.0);
						LockPainter.DrawBackdrop(ctx, backdrop, top.X, Screen.Y, 0.0);
						painter.LockFace(ctx, top.X, Now, face, glass: true, dark: false);
					}), top, 1f, Path.Combine(folder, "glass-" + LockClockFonts.Key(face) + ".png"));
					await Save(g, Picture(painter, top, 1f, delegate(ID2D1DeviceContext ctx)
					{
						using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.3f, 0.22f, 0.32f));
						ctx.FillRectangle(new RectangleF(0f, 0f, top.X, top.Y), brush);
						painter.LockFace(ctx, top.X, Now, face, glass: false, dark: false);
					}), top, 1f, Path.Combine(folder, "clock-" + LockClockFonts.Key(face) + ".png"));
				}
				(string, LockMode, bool)[] array10 = new(string, LockMode, bool)[4]
				{
					("normal", LockMode.Normal, false),
					("enlarged", LockMode.Enlarged, false),
					("lyrics", LockMode.Lyrics, false),
					("devices", LockMode.Normal, true)
				};
				for (int j = 0; j < array10.Length; j++)
				{
					var (text2, mode2, devices) = array10[j];
					using LockScene alone = Scene(Screen, 1f, mode2, record: true, devices);
					double item14 = LockLayout.Fit(Screen.X, Screen.Y).U;
					Vector2 vector3 = new Vector2((float)(LockLayout.Window.Width * item14), (float)(LockLayout.Window.Height * item14));
					ContainerVisual containerVisual3 = Gradient(g.Compositor, vector3, (r: 0.25, g: 0.3, b: 0.2), (r: 0.35, g: 0.22, b: 0.15));
					Visual playerVisual = alone.PlayerVisual;
					alone.Root.Children.Remove(playerVisual);
					playerVisual.Offset = Vector3.Zero;
					containerVisual3.Children.InsertAtTop(playerVisual);
					await Save(g, containerVisual3, vector3, 1f, Path.Combine(folder, "lockview-" + text2 + ".png"));
				}
			}
			finally
			{
				if (painter != null)
				{
					((IDisposable)painter).Dispose();
				}
			}
		}
		finally
		{
			if (fonts != null)
			{
				((IDisposable)fonts).Dispose();
			}
		}
		LockScene DesktopView(Vector2 size, float scale5, DesktopStyle style, bool auraLyrics, double clockSize = 1.0)
		{
			LockScene lockScene = Scene(size, scale5, LockMode.Normal, record: true, devices: false, LockClockFont.Rounded, glassClock: false, 1.0, 1.0, clockSize);
			lockScene.ShowScene(style, animated: false);
			SceneState state = new SceneState
			{
				Width = size.X,
				Height = size.Y,
				Settled = true,
				Style = style,
				LyricsShown = auraLyrics,
				Track = song,
				Position = position,
				Art = art,
				Lyrics = SceneLyrics.Placeholder(position)
			};
			byte[] pixels = ((style == DesktopStyle.Words) ? SceneRenders.Words(fonts, state, 1) : SceneStill.Scene(g, fonts, state, 1.0, (string key) => Strings.Get(key), LockFace.At(lockScene.ClockSize).Below * (double)lockScene.Zoom));
			lockScene.SceneLayer.Children.InsertAtTop(Still(painter, pixels, size));
			return lockScene;
		}
		static float PictureScale(Vector2 size)
		{
			return MathF.Min(0.5f, 540f / size.Y);
		}
		LockScene Scene(Vector2 size, float monitorScale, LockMode lockMode, bool record = true, bool devices = false, LockClockFont font = LockClockFont.Rounded, bool glassClock = false, double playerSize = 1.0, double cardOpacity = 1.0, double clockSize = 1.0, DateTime? when = null)
		{
			LockScene lockScene = new LockScene(painter, size.X, size.Y, monitorScale, still: true, playerSize, cardOpacity, clockSize)
			{
				Position = () => position,
				Clock = () => when ?? Now
			};
			lockScene.SetOutputs(new global::_003C_003Ez__ReadOnlySingleElementList<OutputDevice>(new OutputDevice("speakers", "Speakers", OutputKind.Speakers)), "speakers", 0.375, laptop: true);
			lockScene.Set(song ?? NotPlaying, art, font, glassClock, record, "liquid", coverSeen: false, lyricsSeen: false, lyrics);
			if (lockMode != LockMode.Normal)
			{
				lockScene.Go(LockMode.Enlarged, animated: false);
			}
			if (lockMode == LockMode.Lyrics)
			{
				lockScene.Go(LockMode.Lyrics, animated: false);
			}
			if (devices)
			{
				lockScene.ToggleDevices(true);
			}
			return lockScene;
		}
	}

	private static async Task ClockSizes(Graphics g, string folder, Func<Vector2, float, LockClockFont, bool, double, DateTime?, LockScene> make, Func<Vector2, float, double, LockScene> sleeve)
	{
		DateTime wednesday = new DateTime(2026, 11, 18, 9, 41, 0);
		(string, Vector2)[] array = new(string, Vector2)[2]
		{
			("1920x1080", new Vector2(1920f, 1080f)),
			("3440x1440", new Vector2(3440f, 1440f))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, Vector2) tuple = array[i];
			string name = tuple.Item1;
			Vector2 size = tuple.Item2;
			double[] array2 = new double[3] { 0.5, 1.0, 1.5 };
			foreach (double num in array2)
			{
				await One($"clock-mond-{name}-{num * 100.0:0}.png", size, LockClockFont.Mond, glassClock: false, num, wednesday);
			}
		}
		await One("clock-mond-1920x1080-150-glass.png", new Vector2(1920f, 1080f), LockClockFont.Mond, glassClock: true, 1.5, wednesday);
		foreach (LockClockFont face in LockClockFonts.All.Where((LockClockFont f) => !LockClockFonts.Weekday(f)))
		{
			double[] array2 = new double[2] { 0.5, 1.5 };
			foreach (double num2 in array2)
			{
				await One($"clock-{LockClockFonts.Key(face)}-1920x1080-{num2 * 100.0:0}.png", new Vector2(1920f, 1080f), face, glassClock: false, num2);
			}
		}
		await One("clock-rounded-1920x1080-150-glass.png", new Vector2(1920f, 1080f), LockClockFont.Rounded, glassClock: true, 1.5);
		LockClockFont[] array3 = new LockClockFont[2]
		{
			LockClockFont.Rounded,
			LockClockFont.Mond
		};
		foreach (LockClockFont lockClockFont in array3)
		{
			await One("clock-" + LockClockFonts.Key(lockClockFont) + "-1366x768-150.png", new Vector2(1366f, 768f), lockClockFont, glassClock: false, 1.5, wednesday);
		}
		Vector2 vector = new Vector2(1920f, 1080f);
		using (LockScene scene = sleeve(vector, At(vector), 1.5))
		{
			await Save(g, scene, vector, At(vector), Path.Combine(folder, "clock-rounded-1920x1080-150-desktop-sleeve.png"));
		}
		static float At(Vector2 vector2)
		{
			return MathF.Min(0.5f, 540f / vector2.Y);
		}
		async Task One(string path, Vector2 vector2, LockClockFont font, bool glassClock, double clockSize, DateTime? when = null)
		{
			using LockScene scene2 = make(vector2, At(vector2), font, glassClock, clockSize, when);
			await Save(g, scene2, vector2, At(vector2), Path.Combine(folder, path));
		}
	}

	private static async Task Backgrounds(Graphics g, LockPainter painter, string folder, Func<Vector2, float, LockMode, bool, bool, LockScene> make)
	{
		Artwork picture = OwnPicture() ?? MadeUp(painter, 2560, 1600, warm: true);
		Artwork desktop = MadeUp(painter, 2560, 1600, warm: false);
		(string, double)[] array = new(string, double)[3]
		{
			("sharp", 0.0),
			("half", 0.5),
			("blurred", 1.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (text, blur) = array[i];
			using LockScene scene = With(LockBackdropKind.Picture, picture, blur);
			await Save(g, scene.Root, Screen, 1f, Path.Combine(folder, "background-picture-" + text + ".png"));
		}
		LockScene scene2 = new LockScene(painter, Screen.X, Screen.Y, 1f, still: true)
		{
			Clock = () => Now
		};
		scene2.SetBackdrop(LockBackdropKind.Picture, desktop, 0.25, fade: false);
		scene2.Set(null, null, LockClockFont.Rounded, glassClock: false, withRecord: true, "liquid", coverSeen: false, lyricsSeen: false, null);
		await Save(g, scene2.Root, Screen, 1f, Path.Combine(folder, "background-desktop.png"));
		scene2.Dispose();
		Artwork artwork = await Task.Run(() => LockLiveStill.Picture(LiveSceneKind.Aurora, (int)Screen.X, (int)Screen.Y, LivePalette.Plain));
		if (artwork == null)
		{
			Console.WriteLine("no live scene here (no Direct3D 11): background-live-*.png not drawn");
		}
		(string, double, Artwork)[] array2 = new(string, double, Artwork)[3]
		{
			("live-sharp", 0.0, artwork),
			("live-blurred", 1.0, artwork),
			("frost", 1.0, picture)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			var (text2, blur2, artwork2) = array2[i];
			if (artwork2 != null)
			{
				using LockScene scene = With(LockBackdropKind.Live, (text2 == "frost") ? null : desktop, blur2);
				scene.LiveLayer.Children.InsertAtTop(Still(painter, artwork2, Screen));
				await Save(g, scene.Root, Screen, 1f, Path.Combine(folder, "background-" + text2 + ".png"));
			}
		}
		using (LockScene scene = With(LockBackdropKind.Live, picture, 1.0))
		{
			await Save(g, scene.Root, Screen, 1f, Path.Combine(folder, "background-live-still.png"));
		}
		Vector2 small = new Vector2(760f, 480f);
		using (LockScene scene = With(LockBackdropKind.Picture, picture, 1.0, small, 2f))
		{
			await Save(g, scene, small, 2f, Path.Combine(folder, "background-picture-blurred@2x.png"));
		}
		using (LockScene scene = With(LockBackdropKind.Live, null, 1.0, small, 2f))
		{
			scene.LiveLayer.Children.InsertAtTop(Still(painter, picture, small));
			await Save(g, scene, small, 2f, Path.Combine(folder, "background-frost@2x.png"));
		}
		LockScene With(LockBackdropKind kind, Artwork? still, double blurAmount, Vector2? size = null, float scale = 1f)
		{
			LockScene lockScene = make(size ?? Screen, scale, LockMode.Normal, arg4: true, arg5: false);
			lockScene.SetBackdrop(kind, still, blurAmount, fade: false);
			return lockScene;
		}
	}

	private static Artwork? OwnPicture()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int num = Array.IndexOf(commandLineArgs, "--wallpaper");
		if (num < 0 || num + 1 >= commandLineArgs.Length || !File.Exists(commandLineArgs[num + 1]))
		{
			return null;
		}
		return Artwork.DecodeAsync(File.ReadAllBytes(commandLineArgs[num + 1]), "render:" + commandLineArgs[num + 1], 4096).GetAwaiter().GetResult();
	}

	private static Artwork MadeUp(LockPainter painter, int w, int h, bool warm)
	{
		byte[] pixels = painter.Snapshot(w, h, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF value = new RectangleF(0f, 0f, w, h);
			using (ID2D1LinearGradientBrush brush = LockPainter.UnitGradient(ctx, value, Vector2.Zero, new Vector2(0f, 1f), (0f, warm ? new Color4(0.1f, 0.12f, 0.32f) : new Color4(0.04f, 0.2f, 0.24f)), (0.6f, warm ? new Color4(0.85f, 0.42f, 0.3f) : new Color4(0.1f, 0.42f, 0.4f)), (1f, warm ? new Color4(0.25f, 0.1f, 0.18f) : new Color4(0.02f, 0.06f, 0.1f))))
			{
				ctx.FillRectangle(value, brush);
			}
			using (ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(warm ? new Color4(1f, 0.85f, 0.55f) : new Color4(0.85f, 0.95f, 0.9f)))
			{
				ctx.FillEllipse(new Ellipse(new Vector2((float)w * 0.68f, (float)h * 0.55f), (float)h * 0.09f, (float)h * 0.09f), brush2);
			}
			using ID2D1SolidColorBrush iD2D1SolidColorBrush = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 0.55f));
			using ID2D1SolidColorBrush iD2D1SolidColorBrush2 = ctx.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 0.45f));
			Vector2 point = new Vector2((float)w * 0.3f, (float)h * 2.1f);
			for (int i = 0; i < 70; i++)
			{
				float num = (float)h * 1.25f + (float)(i * h) * 0.012f;
				ctx.DrawEllipse(new Ellipse(in point, num * 1.3f, num), (i % 4 == 0) ? iD2D1SolidColorBrush : iD2D1SolidColorBrush2, (i % 4 == 0) ? 3.5f : 2f);
			}
		});
		return new Artwork
		{
			Key = (warm ? "render:picture" : "render:desktop"),
			Width = w,
			Height = h,
			Pixels = pixels
		};
	}

	private static ContainerVisual Picture(LockPainter painter, Vector2 size, float scale, Action<ID2D1DeviceContext> draw)
	{
		Compositor compositor = painter.Compositor;
		ContainerVisual containerVisual = compositor.CreateContainerVisual();
		containerVisual.Size = size;
		SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
		spriteVisual.Size = size;
		spriteVisual.Brush = painter.Brush(size, scale, draw);
		containerVisual.Children.InsertAtTop(spriteVisual);
		return containerVisual;
	}

	private static SpriteVisual Still(LockPainter painter, byte[] pixels, Vector2 size)
	{
		return Still(painter, new Artwork
		{
			Key = "render:desktop-view",
			Width = (int)size.X,
			Height = (int)size.Y,
			Pixels = pixels
		}, size);
	}

	private static SpriteVisual Still(LockPainter painter, Artwork picture, Vector2 size)
	{
		SpriteVisual spriteVisual = painter.Compositor.CreateSpriteVisual();
		spriteVisual.Size = size;
		spriteVisual.Brush = painter.Brush(size, 1f, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1Bitmap1 bitmap = CoverBitmaps.Upload(ctx, picture);
			LockPainter.DrawFill(ctx, bitmap, picture.Width, picture.Height, new RectangleF(0f, 0f, size.X, size.Y));
		});
		return spriteVisual;
	}

	private static ContainerVisual Gradient(Compositor c, Vector2 size, (double r, double g, double b) from, (double r, double g, double b) to)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = size;
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = size;
		CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
		compositionLinearGradientBrush.StartPoint = new Vector2(0f, 0f);
		compositionLinearGradientBrush.EndPoint = new Vector2(0f, 1f);
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Rgb(from)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Rgb(to)));
		spriteVisual.Brush = compositionLinearGradientBrush;
		containerVisual.Children.InsertAtTop(spriteVisual);
		return containerVisual;
	}

	private static Windows.UI.Color Rgb((double r, double g, double b) x)
	{
		return Windows.UI.Color.FromArgb(byte.MaxValue, (byte)Math.Round(x.r * 255.0), (byte)Math.Round(x.g * 255.0), (byte)Math.Round(x.b * 255.0));
	}

	private static Task Save(Graphics g, LockScene scene, Vector2 dips, float scale, string path)
	{
		return Save(g, scene.Root, dips, scale, path, scene.RootScale);
	}

	private static async Task Save(Graphics g, Visual scene, Vector2 dips, float scale, string path, float? rootScale = null)
	{
		ContainerVisual holder = g.Compositor.CreateContainerVisual();
		int num = (int)Math.Round(dips.X * scale);
		int num2 = (int)Math.Round(dips.Y * scale);
		holder.Size = new Vector2(num, num2);
		float num3 = rootScale ?? scale;
		scene.Scale = new Vector3(num3, num3, 1f);
		holder.Children.InsertAtTop(scene);
		await VisualCapture.SavePngAsync(g, holder, num, num2, path);
		holder.Children.RemoveAll();
		Console.WriteLine("wrote " + path);
	}
}
