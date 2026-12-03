using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Melora.Lyrics;
using Melora.Rendering;
using Melora.Rendering.Lyrics;

namespace Melora.App;

internal static class LyricsRenders
{
	private const int Ink = 0;

	public static string? CoverArgument()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int num = Array.IndexOf(commandLineArgs, "--render-words");
		if (num < 0 || num + 2 >= commandLineArgs.Length || commandLineArgs[num + 2].StartsWith("--", StringComparison.Ordinal))
		{
			return null;
		}
		return commandLineArgs[num + 2];
	}

	public static async Task Words(string folder, string? coverPath, Fonts fonts)
	{
		Artwork image = null;
		if (coverPath != null && File.Exists(coverPath))
		{
			image = await Artwork.DecodeAsync(await File.ReadAllBytesAsync(coverPath), "cover:" + coverPath);
		}
		IReadOnlyList<LyricWord> words = WordDemo.Words;
		int value = WordPictures.Groups.Count(((string Symbol, string[] Words) g) => !LyricsEngine.HasPicture(g.Symbol));
		Console.WriteLine($"pictures: {WordPictures.Groups.Sum(((string Symbol, string[] Words) g) => g.Words.Length)} words, {WordPictures.Groups.Length} symbols, without a Windows picture: {value}");
		LyricsEngine engine = new LyricsEngine(fonts);
		LyricsViewState state;
		CoverPalette palette;
		try
		{
			state = new LyricsViewState();
			try
			{
				palette = LyricsScene.Palette(image);
				double lights = At("lights", 0.32);
				double Melora = At("Melora", 0.33);
				double song = At("song", 0.3);
				await Draw("s1-stars", LyricsStyle.Stars, LyricsBackdrop.Black, words[3].Start + 0.3);
				await Draw("s2-stars", LyricsStyle.Stars, LyricsBackdrop.Black, Melora);
				await Draw("s3-stars", LyricsStyle.Stars, LyricsBackdrop.Black, song);
				await Draw("s4-stars", LyricsStyle.Stars, LyricsBackdrop.Black, At("time", 0.3));
				await Draw("s5-stars", LyricsStyle.Stars, LyricsBackdrop.Black, At("morning", 0.3));
				await Draw("s6-stars", LyricsStyle.Stars, LyricsBackdrop.White, song);
				await Draw("a-lens-black", LyricsStyle.Lens, LyricsBackdrop.Black, lights);
				await Draw("b-lens-white", LyricsStyle.Lens, LyricsBackdrop.White, Melora);
				await Draw("c-lens-moving", LyricsStyle.Lens, LyricsBackdrop.Black, lights - 0.2);
				await Draw("d-big-cover", LyricsStyle.BigWords, LyricsBackdrop.Cover, song, fill: false, 0.0);
				await Draw("d2-big-cover", LyricsStyle.BigWords, LyricsBackdrop.Cover, song, fill: false, 7.0);
				await Draw("d3-big-cover", LyricsStyle.BigWords, LyricsBackdrop.Cover, song, fill: false, 14.0);
				await Draw("d4-big-cover", LyricsStyle.BigWords, LyricsBackdrop.Cover, song, fill: false, 21.0);
				await Draw("e-big-aura", LyricsStyle.BigWords, LyricsBackdrop.Aura, song);
				await Draw("f-big-inside", LyricsStyle.BigWords, LyricsBackdrop.Black, song, fill: true);
				await Draw("t-terminal", LyricsStyle.Terminal, LyricsBackdrop.Black, 9.0);
				await Draw("t2-terminal-white", LyricsStyle.Terminal, LyricsBackdrop.White, At("Melora", 0.1));
				await Draw("n-metro", LyricsStyle.Metro, LyricsBackdrop.Black, At("Melora", 0.35));
				await Draw("n2-metro-white", LyricsStyle.Metro, LyricsBackdrop.White, At("lights", 0.25));
				await Draw("n3-metro-long", LyricsStyle.Metro, LyricsBackdrop.Black, At("arrives", 0.2));
				await Draw("n4-metro-train", LyricsStyle.Metro, LyricsBackdrop.Black, At("find", -0.12));
				await Draw("n5-metro-turn", LyricsStyle.Metro, LyricsBackdrop.Black, At("Every", -0.1));
				await Draw("o-wave", LyricsStyle.Waveform, LyricsBackdrop.Black, At("Melora", 0.3));
				await Draw("o2-wave-white", LyricsStyle.Waveform, LyricsBackdrop.White, At("lights", 0.3));
				await Draw("p-collage", LyricsStyle.Collage, LyricsBackdrop.Black, At("Melora", 0.3));
				await Draw("p2-collage-white", LyricsStyle.Collage, LyricsBackdrop.White, At("song", 0.2));
				await Draw("l-lines", LyricsStyle.Lines, LyricsBackdrop.Black, Melora);
				await Draw("m-loading", LyricsStyle.BigWords, LyricsBackdrop.Black, 0.0, fill: false, 10.0, LyricsStatus.Loading);
				await Draw("m-unavailable", LyricsStyle.BigWords, LyricsBackdrop.Black, 0.0, fill: false, 10.0, LyricsStatus.Unavailable);
			}
			finally
			{
				if (state != null)
				{
					((IDisposable)state).Dispose();
				}
			}
		}
		finally
		{
			if (engine != null)
			{
				((IDisposable)engine).Dispose();
			}
		}
		double At(string text, double after)
		{
			return words.First((LyricWord w) => w.Text == text).Start + after;
		}
		async Task Draw(string name, LyricsStyle style, LyricsBackdrop backdrop, double position, bool fill = false, double time = 10.0, LyricsStatus status = LyricsStatus.Synced)
		{
			LyricsBackdrop lyricsBackdrop = LyricsLook.Effective(style, backdrop);
			LyricsScene scene = new LyricsScene(words, position, 0.56, style, WordInks.Current(palette, 0, lyricsBackdrop), Pictures: true, lyricsBackdrop, image, time, 0.35f, 0.15f, 0.55f, fill)
			{
				Status = status
			};
			state.Settle();
			byte[] bgraPremultiplied = engine.Picture(scene, state, 1470, 956);
			string path = Path.Combine(folder, name + ".png");
			await VisualCapture.WritePngAsync(bgraPremultiplied, 1470, 956, path);
			Console.WriteLine("wrote " + path);
		}
	}
}
