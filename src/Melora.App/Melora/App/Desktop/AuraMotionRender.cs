using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Melora.Desktop;
using Melora.Media;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Settings;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.System;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal static class AuraMotionRender
{
	public const string Flag = "--render-aura-motion";

	public static async Task Run(Graphics g, string folder)
	{
		List<string> report;
		using (Fonts fonts = new Fonts(g.DWrite))
		{
			DispatcherQueue queue = DispatcherQueue.GetForCurrentThread();
			report = new List<string>();
			double[] array = new double[2] { 1.0, 1.25 };
			foreach (double scale in array)
			{
				Native.RECT rECT = new Native.RECT
				{
					Left = 0,
					Top = 0,
					Right = 1470,
					Bottom = 956
				};
				MonitorInfo monitor = new MonitorInfo(0, "aura", rECT, rECT, scale, Primary: true, 0);
				ContainerVisual host = g.Compositor.CreateContainerVisual();
				host.Size = new Vector2(1470f, 956f);
				host.Scale = new Vector3((float)scale, (float)scale, 1f);
				DesktopSceneController scene = new DesktopSceneController(g, fonts, queue, host, monitor, lyricsShown: true)
				{
					HostStyle = DesktopStyle.Aura,
					HostOn = true
				};
				double position = 100.0;
				Track track = Track.Demo;
				MeloraSettings settings = new MeloraSettings();
				scene.SetArtwork(DemoCover.Make(g, fonts));
				scene.SetLyrics(SceneLyrics.Placeholder(100.0));
				string tag = ((scale == 1.0) ? "" : $"@{scale:0.##}x");
				Seek(position);
				await Task.Delay(1800);
				await Shot("1-line5");
				long timestamp = Stopwatch.GetTimestamp();
				Seek(104.2);
				double first = Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds;
				await Shot("2-line6-moving");
				await Task.Delay(1200);
				await Shot("3-line6");
				List<double> times = new List<double>();
				for (int j = 2; j <= 9; j++)
				{
					timestamp = Stopwatch.GetTimestamp();
					Seek(100.2 + (double)(4 * j));
					times.Add(Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds);
					await Task.Delay(250);
				}
				Say($"{scale:0.##}x: a new line, UI thread: first {first:F2} ms, then average {times.Average():F2} ms, most {times.Max():F2} ms");
				SceneRect r = DesktopLayout.AuraLyrics((double)monitor.Bounds.Width / scale, (double)monitor.Bounds.Height / scale);
				double k = DesktopLayout.Scale((double)monitor.Bounds.Width / scale, (double)monitor.Bounds.Height / scale);
				double m = 12.0 * k;
				ScenePaint paint = new ScenePaint(g, fonts);
				SceneLyrics lines = SceneLyrics.Placeholder(100.0);
				List<double> list = new List<double>();
				int l;
				for (l = 0; l < 5; l++)
				{
					timestamp = Stopwatch.GetTimestamp();
					Vector2 pixels = new Vector2((float)Math.Ceiling((r.Width + 2.0 * m) * scale), (float)Math.Ceiling((r.Height + 2.0 * m) * scale));
					using (g.Surface(pixels, delegate(ID2D1DeviceContext ctx)
					{
						Vector2 position2 = ctx.Transform.Translation / (float)scale;
						ctx.Dpi = new Size((float)(96.0 * scale), (float)(96.0 * scale));
						ctx.Transform = Matrix3x2.CreateTranslation(position2);
						paint.Lyrics(ctx, new Vector2((float)m, (float)m), r.Width, r.Height, k, lines, 4 + l, (string key) => key);
					}, "aura-motion"))
					{
						list.Add(Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds);
					}
				}
				Say($"{scale:0.##}x: before (the column drawn again at each line), UI thread: average {list.Skip(1).Average():F2} ms, most {list.Max():F2} ms");
				timestamp = Stopwatch.GetTimestamp();
				Seek(144.2);
				Say($"{scale:0.##}x: a seek 2 lines on (a glide), UI thread {Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds:F2} ms");
				await Task.Delay(1200);
				timestamp = Stopwatch.GetTimestamp();
				Seek(108.2);
				Say($"{scale:0.##}x: a seek 9 lines back (a dip), UI thread {Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds:F2} ms");
				await Task.Delay(1200);
				await Shot("4-after-seek");
				timestamp = Stopwatch.GetTimestamp();
				scene.ShowLyrics(on: false);
				Say($"{scale:0.##}x: lyrics taken away, UI thread {Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds:F2} ms");
				await Shot("5-lyrics-going");
				await Task.Delay(1500);
				await Shot("6-no-lyrics");
				timestamp = Stopwatch.GetTimestamp();
				scene.ShowLyrics(on: true);
				Say($"{scale:0.##}x: lyrics brought in, UI thread {Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds:F2} ms");
				await Shot("7-lyrics-coming");
				await Task.Delay(1500);
				await Shot("8-lyrics-back");
				scene.Dispose();
				host.Dispose();
				void Seek(double to)
				{
					position = to;
					scene.Update(settings, track, (DateTimeOffset _) => position, music: true, licenceAllowed: true);
				}
				async Task Shot(string name)
				{
					host.Parent?.Children.Remove(host);
					await VisualCapture.SavePngAsync(g, host, 1470, 956, Path.Combine(folder, "aura-" + name + tag + ".png"));
				}
			}
			await File.WriteAllLinesAsync(Path.Combine(folder, "aura-motion.txt"), report);
		}
		void Say(string line)
		{
			report.Add(line);
			Console.WriteLine(line);
		}
	}
}
