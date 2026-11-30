using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Glow;
using Melora.Island;
using Melora.Localization;
using Melora.Lyrics;
using Melora.Media;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Rendering.Glow;
using Melora.Rendering.Lyrics;
using Melora.Settings;

namespace Melora.App.Desktop;

internal static class SceneRenders
{
	private sealed class Polygon : IslandOutline.ISink
	{
		public readonly List<Vector2> Points = new List<Vector2>();

		public void Begin(Vector2 p)
		{
			Points.Add(p);
		}

		public void Line(Vector2 p)
		{
			Points.Add(p);
		}

		public void Cubic(Vector2 c1, Vector2 c2, Vector2 end)
		{
			List<Vector2> points = Points;
			Vector2 vector = points[points.Count - 1];
			for (int i = 1; i <= 16; i++)
			{
				float num = (float)i / 16f;
				float num2 = 1f - num;
				Points.Add(num2 * num2 * num2 * vector + 3f * num2 * num2 * num * c1 + 3f * num2 * num * num * c2 + num * num * num * end);
			}
		}

		public void End()
		{
		}
	}

	public static readonly string[] Flags = new string[8] { "--render-desktop", "--render-glow", "--render-rim", "--render-clock", "--render-clock-live", "--render-aura-motion", "--render-aura-frames", "--render-arrange" };

	private const int ScreenW = 1470;

	private const int ScreenH = 956;

	public static async Task Run(Graphics g, string flag, string folder, bool demo)
	{
		if (flag == null)
		{
			return;
		}
		switch (flag.Length)
		{
		case 16:
			switch (flag[9])
			{
			case 'd':
				if (flag == "--render-desktop")
				{
					await DesktopScene(g, folder, demo);
				}
				break;
			case 'a':
				if (flag == "--render-arrange")
				{
					await ArrangeRenders.Run(g, folder);
				}
				break;
			}
			break;
		case 20:
			switch (flag[14])
			{
			case 'm':
				if (flag == "--render-aura-motion")
				{
					await AuraMotionRender.Run(g, folder);
				}
				break;
			case 'f':
				if (flag == "--render-aura-frames")
				{
					await AuraFramesRender.Run(g, folder);
				}
				break;
			}
			break;
		case 13:
			if (flag == "--render-glow")
			{
				await Glow(g, folder);
			}
			break;
		case 12:
			if (flag == "--render-rim")
			{
				await Rim(g, folder);
			}
			break;
		case 14:
			if (flag == "--render-clock")
			{
				await ClockRenders.Run(g, folder);
			}
			break;
		case 19:
			if (flag == "--render-clock-live")
			{
				await ClockRenders.Live(g, folder);
			}
			break;
		case 15:
		case 17:
		case 18:
			break;
		}
	}

	private static async Task DesktopScene(Graphics g, string folder, bool demo)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		SceneState state = new SceneState
		{
			Width = 1470.0,
			Height = 956.0,
			Settled = true
		};
		if (demo)
		{
			state.Track = Track.Demo;
			state.Position = Track.Demo.Position;
			state.Art = DemoCover.Make(g, fonts);
		}
		state.Lyrics = SceneLyrics.Placeholder(state.Position);
		List<(DesktopStyle, bool)> list = new List<(DesktopStyle, bool)>();
		list.AddRange(DesktopStyles.All.Select((DesktopStyle s) => (s: s, false)));
		list.Add((DesktopStyle.Aura, true));
		(DesktopStyle, bool)[] array = list.ToArray();
		(DesktopStyle style, bool lyrics)[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			(DesktopStyle, bool) tuple = array2[num];
			DesktopStyle style = tuple.Item1;
			bool lyrics = tuple.Item2;
			state.Style = style;
			state.LyricsShown = lyrics;
			int[] array3 = new int[2] { 1, 2 };
			foreach (int num3 in array3)
			{
				byte[] bgraPremultiplied = ((style == DesktopStyle.Words) ? Words(fonts, state, num3) : SceneStill.Scene(g, fonts, state, num3, (string key) => Strings.Get(key)));
				string path = Path.Combine(folder, $"desktop-{DesktopStyles.Raw(style)}{(lyrics ? "-lyrics" : "")}@{num3}x.png");
				await VisualCapture.WritePngAsync(bgraPremultiplied, 1470 * num3, 956 * num3, path);
				Console.WriteLine("wrote " + path);
			}
		}
		state.Style = DesktopStyle.Words;
		state.LyricsShown = false;
		string linesPath = Path.Combine(folder, "desktop-words-lines@1x.png");
		await VisualCapture.WritePngAsync(Words(fonts, state, 1, "lines"), 1470, 956, linesPath);
		Console.WriteLine("wrote " + linesPath);
	}

	internal static byte[] Words(Fonts fonts, SceneState state, int scale, string? lyricsStyle = null, int width = 1470, int height = 956)
	{
		List<LyricLine> list = state.Lyrics.Lines.Select((SceneLyricLine l) => new LyricLine(l.Id, l.Time, l.Text)).ToList();
		MeloraSettings MeloraSettings = new MeloraSettings();
		if (lyricsStyle != null)
		{
			MeloraSettings.LyricsStyle = lyricsStyle;
		}
		double position = (list.LastOrDefault((LyricLine l) => l.Time <= state.Position)?.Time ?? state.Position) + 0.6 + MeloraSettings.LyricsSyncSeconds;
		LyricsScene scene = LyricsScene.From(MeloraSettings, WordTiming.Words(list), position, state.Art, 10.0, 0.5, DesktopLyricsWords.DesktopStyle(LyricsLook.Style(MeloraSettings.LyricsStyle)));
		using LyricsEngine lyricsEngine = new LyricsEngine(fonts);
		using LyricsViewState lyricsViewState = new LyricsViewState();
		lyricsViewState.Settle();
		return lyricsEngine.Picture(scene, lyricsViewState, width * scale, height * scale);
	}

	private static async Task Glow(Graphics g, string folder)
	{
		using GlowShader shader = new GlowShader(g.D3D);
		Rgb purple = Rgb.FromHsv(0.78, 0.8, 1.0);
		GlowStyle[] all = GlowStyles.All;
		foreach (GlowStyle glowStyle in all)
		{
			GlowDynamics glowDynamics = new GlowDynamics();
			for (int j = 0; j < 36; j++)
			{
				Tick(glowDynamics, glowStyle, purple);
			}
			glowDynamics.Beat(1.0);
			GlowFrame f = Tick(glowDynamics, glowStyle, purple);
			byte[] bgraPremultiplied = shader.Picture(2940, 1912, f, 2.0);
			string path = Path.Combine(folder, (glowStyle == GlowStyle.Edges) ? "glow.png" : ("glow-" + GlowStyles.Raw(glowStyle) + ".png"));
			await VisualCapture.WritePngAsync(bgraPremultiplied, 2940, 1912, path);
			Console.WriteLine("wrote " + path);
		}
	}

	private static GlowFrame Tick(GlowDynamics d, GlowStyle style, Rgb colour)
	{
		return d.Tick(style, GlowMotion.Music, 0.35, 0.6, colour, Rgb.White, NotchGeometry.ClassicNotch.Width, NotchGeometry.ClassicNotch.Height, 10.0);
	}

	private static async Task Rim(Graphics g, string folder)
	{
		GlowShader shader = new GlowShader(g.D3D);
		Rgb purple;
		Rgb orange;
		try
		{
			purple = Rgb.FromHsv(0.74, 0.75, 1.0);
			orange = Rgb.FromHsv(0.06, 0.8, 1.0);
			await Write("a-ribbon", 0.55, 0.0);
			await Write("b-ribbon", 0.5, 0.7);
			await Write("c-ribbon", 0.3, 2.1);
			await Write("d-ribbon", 0.05, 3.4, 0.48, 16.0, 22.0, 0.4);
			await RoundIsland(shader, folder, purple, orange);
		}
		finally
		{
			if (shader != null)
			{
				((IDisposable)shader).Dispose();
			}
		}
		async Task Write(string name, double phase, double time, double arc = 0.48, double stroke = 9.6, double reach = 22.0, double power = 0.78)
		{
			GlowRimLook rim = new GlowRimLook(purple, orange, stroke, reach, power, phase, arc, time, 10.0, 182.0, 32.0);
			GlowFrame f = new GlowFrame(GlowStyle.Rim, 0.0, 0.0, 0.0, rim, purple, orange);
			byte[] array = shader.Picture(1470, 956, f, 1.0);
			for (int i = 3; i < array.Length; i += 4)
			{
				array[i] = byte.MaxValue;
			}
			string path = Path.Combine(folder, name + ".png");
			await VisualCapture.WritePngAsync(array, 1470, 956, path);
			Console.WriteLine("wrote " + path);
		}
	}

	private static async Task RoundIsland(GlowShader shader, string folder, Rgb first, Rgb second)
	{
		(string, IslandMode)[] array = new(string, IslandMode)[5]
		{
			("closed", IslandMode.Closed),
			("peek", IslandMode.Peek),
			("player", IslandMode.Player),
			("big", IslandMode.Big),
			("lock", IslandMode.Lock)
		};
		(string Name, IslandMode Mode)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(string Name, IslandMode Mode) tuple = array2[i];
			string item = tuple.Name;
			IslandMode item2 = tuple.Mode;
			Size size = Melora.Island.Island.Size(NotchGeometry.ClassicNotch, item2);
			double num = Melora.Island.Island.Flare(item2, hasNotch: true);
			double num2 = Melora.Island.Island.Corner(item2, hasNotch: true, size.Height);
			GlowRimLook rim = new GlowRimLook(first, second, 9.6, 22.0, 0.78, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0).Dipping(GlowNotch.Island(size.Width, size.Height, num, num2));
			byte[] src = shader.Picture(3840, 2160, new GlowFrame(GlowStyle.Rim, 0.0, 0.0, 0.0, rim, first, second), 2.0);
			int num3 = 1920;
			int num4 = 520;
			int num5 = 960;
			byte[] array3 = new byte[num3 * num4 * 4];
			for (int j = 0; j < num4; j++)
			{
				Buffer.BlockCopy(src, (j * 1920 * 2 + num5) * 4, array3, j * num3 * 4, num3 * 4);
			}
			for (int k = 0; k < array3.Length; k += 4)
			{
				int num6 = 255 - array3[k + 3];
				for (int l = 0; l < 3; l++)
				{
					array3[k + l] = (byte)Math.Min(255, array3[k + l] + 64 * num6 / 255);
				}
				array3[k + 3] = byte.MaxValue;
			}
			Polygon polygon = new Polygon();
			IslandOutline.Classic(polygon, (size.Width + 2.0 * num) * 2.0, size.Height * 2.0, num * 2.0, num2 * 2.0);
			Fill(array3, num3, num4, polygon.Points, (480.0 - size.Width / 2.0 - num) * 2.0);
			string path = Path.Combine(folder, "island-" + item + ".png");
			await VisualCapture.WritePngAsync(array3, num3, num4, path);
			Console.WriteLine("wrote " + path);
		}
	}

	private static void Fill(byte[] pixels, int w, int h, List<Vector2> points, double dx)
	{
		List<double> list = new List<double>();
		for (int i = 0; i < h; i++)
		{
			double num = (double)i + 0.5;
			list.Clear();
			for (int j = 0; j < points.Count; j++)
			{
				Vector2 vector = points[j];
				Vector2 vector2 = points[(j + 1) % points.Count];
				if ((double)vector.Y <= num != (double)vector2.Y <= num)
				{
					list.Add(dx + (double)vector.X + (num - (double)vector.Y) / (double)(vector2.Y - vector.Y) * (double)(vector2.X - vector.X));
				}
			}
			list.Sort();
			for (int k = 0; k + 1 < list.Count; k += 2)
			{
				for (int l = Math.Max(0, (int)Math.Ceiling(list[k] - 0.5)); l < w && (double)l + 0.5 < list[k + 1]; l++)
				{
					int num2 = (i * w + l) * 4;
					pixels[num2] = (pixels[num2 + 1] = (pixels[num2 + 2] = 0));
				}
			}
		}
	}
}
