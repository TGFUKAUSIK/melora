using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Melora.Animation;
using Melora.Desktop;
using Melora.Media;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Settings;
using Vortice;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;

namespace Melora.App.Desktop;

internal static class AuraFramesRender
{
	private sealed record Event(string Name, double From, double To, int Line, string What, double Chain = 0.0);

	private sealed class Frame
	{
		public long Time;

		public double Y = double.NaN;

		public double Clock = double.NaN;

		public float[] Energy = Array.Empty<float>();

		public double Fill = double.NaN;

		public int CalibrationError;

		public bool Covered;
	}

	private struct DEVMODEW
	{
		public unsafe fixed char dmDeviceName[32];

		public ushort dmSpecVersion;

		public ushort dmDriverVersion;

		public ushort dmSize;

		public ushort dmDriverExtra;

		public uint dmFields;

		public int dmPositionX;

		public int dmPositionY;

		public uint dmDisplayOrientation;

		public uint dmDisplayFixedOutput;

		public short dmColor;

		public short dmDuplex;

		public short dmYResolution;

		public short dmTTOption;

		public short dmCollate;

		public unsafe fixed char dmFormName[32];

		public ushort dmLogPixels;

		public uint dmBitsPerPel;

		public uint dmPelsWidth;

		public uint dmPelsHeight;

		public uint dmDisplayFlags;

		public uint dmDisplayFrequency;

		public uint dmICMMethod;

		public uint dmICMIntent;

		public uint dmMediaType;

		public uint dmDitherType;

		public uint dmReserved1;

		public uint dmReserved2;

		public uint dmPanningWidth;

		public uint dmPanningHeight;
	}

	private sealed class FramesStage : NativeWindow
	{
		public FramesStage(int w, int h)
		{
			Create("Melora.AuraFramesStage", 136315016u, 2147483648u, 0, 0, w, h);
		}

		protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
		{
			return null;
		}
	}

	public const string Flag = "--render-aura-frames";

	private const int Strip = 8;

	private const int ProbeSide = 6;

	private const int Pad = 2;

	private static readonly (byte R, byte G, byte B) Sentinel = (R: 232, G: 8, B: 240);

	public static async Task Run(Graphics g, string folder)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		(int, int) obj = SizeArg(commandLineArgs) ?? (1920, 1080);
		int item = obj.Item1;
		int item2 = obj.Item2;
		double scale = NumberArg(commandLineArgs, "--scale") ?? 1.0;
		double? num = NumberArg(commandLineArgs, "--hz");
		List<string> report;
		int cw;
		int ch;
		int sw;
		int sh;
		Track track;
		double anchorPos;
		long anchorAt;
		DesktopSceneController scene;
		MeloraSettings settings;
		long start;
		double lo;
		double hi;
		int probeTop;
		double pitch;
		double by;
		int eTop;
		int eRows;
		int tx0;
		int tx1;
		int gx0;
		int gx1;
		int capX0;
		int capX1;
		int capY0;
		int capY1;
		int lineRow;
		int lineLeft;
		int lineRight;
		long t0;
		List<Frame> frames;
		ConcurrentQueue<(long Due, string Name)> stills;
		ConcurrentDictionary<string, byte[]> stillPixels;
		List<long> offsets;
		long offset;
		using (Fonts fonts = new Fonts(g.DWrite))
		{
			DispatcherQueue forCurrentThread = DispatcherQueue.GetForCurrentThread();
			report = new List<string>();
			IReadOnlyList<MonitorInfo> readOnlyList = Monitors.All();
			MonitorInfo screen = readOnlyList.FirstOrDefault((MonitorInfo m) => m.Primary) ?? readOnlyList[0];
			if (num.HasValue)
			{
				double want = num.GetValueOrDefault();
				screen = (from m in readOnlyList
					orderby Math.Abs((double)RefreshOf(m.Device) - want), (!m.Primary) ? 1 : 0
					select m).First();
			}
			DisplayClock.Refresh? refresh = DisplayClock.Read();
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(68, 9);
			defaultInterpolatedStringHandler.AppendLiteral("aura frames: a ");
			defaultInterpolatedStringHandler.AppendFormatted(item);
			defaultInterpolatedStringHandler.AppendLiteral("×");
			defaultInterpolatedStringHandler.AppendFormatted(item2);
			defaultInterpolatedStringHandler.AppendLiteral(" monitor at ");
			defaultInterpolatedStringHandler.AppendFormatted(scale, "0.##");
			defaultInterpolatedStringHandler.AppendLiteral("x, staged on ");
			defaultInterpolatedStringHandler.AppendFormatted(screen.Device);
			defaultInterpolatedStringHandler.AppendLiteral(" (");
			defaultInterpolatedStringHandler.AppendFormatted(screen.Bounds.Width);
			defaultInterpolatedStringHandler.AppendLiteral("×");
			defaultInterpolatedStringHandler.AppendFormatted(screen.Bounds.Height);
			defaultInterpolatedStringHandler.AppendLiteral(", ");
			defaultInterpolatedStringHandler.AppendFormatted(RefreshOf(screen.Device));
			defaultInterpolatedStringHandler.AppendLiteral(" Hz");
			defaultInterpolatedStringHandler.AppendFormatted(screen.Primary ? ", main" : "");
			defaultInterpolatedStringHandler.AppendLiteral("); DWM composes at ");
			object value;
			if (refresh.HasValue)
			{
				DisplayClock.Refresh valueOrDefault = refresh.GetValueOrDefault();
				value = $"{valueOrDefault.Hz:F2} Hz";
			}
			else
			{
				value = "?";
			}
			defaultInterpolatedStringHandler.AppendFormatted((string?)value);
			Say(defaultInterpolatedStringHandler.ToStringAndClear());
			double num2 = (double)item / scale;
			double num3 = (double)item2 / scale;
			double k = DesktopLayout.Scale(num2, num3);
			SceneRect r = DesktopLayout.AuraLyrics(num2, num3);
			(Vector2, double) tuple = DesktopLayout.AuraCaption(num2, num3, lyrics: true);
			Vector2 capTop = tuple.Item1;
			double capScale = tuple.Item2;
			double capHalf = 230.0 * k * capScale;
			double num4 = Math.Min((double)capTop.X - capHalf, r.X) - 8.0 * k;
			double num5 = Math.Max((double)capTop.X + capHalf, r.X + r.Width) + 8.0 * k;
			double num6 = Math.Min(r.Y, (double)capTop.Y - 20.0 * k * capScale) - 8.0 * k;
			double num7 = Math.Max(r.Y + r.Height, (double)capTop.Y + 140.0 * k * capScale) + 8.0 * k;
			int cx = (int)Math.Floor(num4 * scale);
			int cy = (int)Math.Floor(num6 * scale);
			cw = (int)Math.Ceiling(num5 * scale) - cx;
			ch = (int)Math.Ceiling(num7 * scale) - cy;
			sw = cw + 4;
			sh = ch + 8 + 6;
			if (sw > screen.Bounds.Width || sh > screen.Bounds.Height)
			{
				throw new ArgumentException($"the stage ({sw}×{sh}) doesn't fit on {screen.Device}");
			}
			int sx = (screen.Bounds.Width - sw) / 2;
			int sy = Math.Max(0, screen.Work.Bottom - screen.Bounds.Top - sh - 4);
			double[] source = new double[22]
			{
				0.9, 2.2, 2.3, 5.5, 7.5, 7.85, 8.2, 8.55, 10.5, 25.0,
				29.5, 40.0, 45.0, 50.0, 55.0, 58.0, 60.0, 70.0, 75.0, 76.0,
				77.0, 78.0
			};
			SceneLyrics lyrics = new SceneLyrics(SceneLyricsStatus.Synced, source.Select((double time, int id) => new SceneLyricLine(id, time, "Placeholder lyric line")).ToList());
			track = new Track("Spotify", "Measured Song", "Melora", Playing: true, 2.5, 80.0, "");
			anchorPos = 2.5;
			anchorAt = Stopwatch.GetTimestamp();
			Compositor c = g.Compositor;
			using FramesStage stage = new FramesStage(sw, sh);
			ContainerVisual stageRoot = c.CreateContainerVisual();
			stageRoot.Size = new Vector2(sw, sh);
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			spriteVisual.Size = stageRoot.Size;
			spriteVisual.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(byte.MaxValue, Sentinel.R, Sentinel.G, Sentinel.B));
			stageRoot.Children.InsertAtTop(spriteVisual);
			SpriteVisual spriteVisual2 = c.CreateSpriteVisual();
			spriteVisual2.Size = new Vector2(cw, 8f);
			spriteVisual2.Offset = new Vector3(2f, ch + 4, 0f);
			spriteVisual2.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(byte.MaxValue, 0, 0, 0));
			stageRoot.Children.InsertAtTop(spriteVisual2);
			ContainerVisual containerVisual = c.CreateContainerVisual();
			containerVisual.Size = new Vector2(cw, ch);
			containerVisual.Offset = new Vector3(2f, 2f, 0f);
			containerVisual.Clip = c.CreateInsetClip();
			stageRoot.Children.InsertAtTop(containerVisual);
			ContainerVisual host = c.CreateContainerVisual();
			host.Size = new Vector2((float)num2, (float)num3);
			host.Offset = new Vector3(-cx, -cy, 0f);
			host.Scale = new Vector3((float)scale, (float)scale, 1f);
			containerVisual.Children.InsertAtTop(host);
			DesktopWindowTarget target = CompositionHost.Attach(c, stage.Handle, stageRoot);
			Native.ShowWindow(stage.Handle, 4);
			Native.SetWindowPos(stage.Handle, Native.HWND_TOPMOST, screen.Bounds.Left + sx, screen.Bounds.Top + sy, sw, sh, 16u);
			Native.RECT rECT = new Native.RECT
			{
				Left = 0,
				Top = 0,
				Right = item,
				Bottom = item2
			};
			scene = new DesktopSceneController(g, fonts, forCurrentThread, host, new MonitorInfo(0, "aura-frames", rECT, rECT, scale, Primary: true, 0), lyricsShown: true)
			{
				HostStyle = DesktopStyle.Aura,
				HostOn = true
			};
			settings = new MeloraSettings();
			scene.SetLyrics(lyrics);
			Seek(anchorPos);
			start = anchorAt;
			double num8 = 58.0 * k;
			lo = 0.42 * r.Height - 24.0 * num8;
			hi = 0.42 * r.Height + 2.0 * num8;
			probeTop = ch + 4 + 1;
			CompositionColorBrush probeY = Probe(c, stageRoot, 16, probeTop);
			Probe(c, stageRoot, 4, probeTop).Color = Windows.UI.Color.FromArgb(byte.MaxValue, 37, 200, 90);
			Probe(c, stageRoot, 28, probeTop).Color = Windows.UI.Color.FromArgb(byte.MaxValue, byte.MaxValue, 3, 128);
			for (int i = 0; i < 100; i++)
			{
				if (!(scene.AuraColumn?.Column == null))
				{
					break;
				}
				await Task.Delay(20);
			}
			Visual compositionObject = scene.AuraColumn?.Column ?? throw new InvalidOperationException("the aura's lyrics never showed");
			pitch = scene.AuraColumn.RowPitch;
			string value2 = $"Floor(Clamp((col.Offset.Y - {F(lo)}) / {F(hi - lo)}, 0, 1) * 16777215)";
			ExpressionAnimation expressionAnimation = c.CreateExpressionAnimation($"ColorRGB(255, Floor({value2} / 65536), Mod(Floor({value2} / 256), 256), Mod({value2}, 256))");
			expressionAnimation.SetReferenceParameter("col", compositionObject);
			probeY.StartAnimation("Color", expressionAnimation);
			CompositionPropertySet keyClock = c.CreatePropertySet();
			keyClock.InsertScalar("t", 0f);
			ScalarKeyFrameAnimation run = c.CreateScalarKeyFrameAnimation();
			run.InsertKeyFrame(0f, 0f, c.CreateLinearEasingFunction());
			run.InsertKeyFrame(1f, 1000f, c.CreateLinearEasingFunction());
			run.Duration = TimeSpan.FromSeconds(1000L);
			keyClock.StartAnimation("t", run);
			CompositionColorBrush compositionColorBrush = Probe(c, stageRoot, 40, probeTop);
			string value3 = "Floor(Clamp(clk.t / 1000, 0, 1) * 16777215)";
			ExpressionAnimation expressionAnimation2 = c.CreateExpressionAnimation($"ColorRGB(255, Floor({value3} / 65536), Mod(Floor({value3} / 256), 256), Mod({value3}, 256))");
			expressionAnimation2.SetReferenceParameter("clk", keyClock);
			compositionColorBrush.StartAnimation("Color", expressionAnimation2);
			double bx = r.X * scale - (double)cx;
			by = r.Y * scale - (double)cy;
			double bw = r.Width * scale;
			double num9 = r.Height * scale;
			eTop = (int)Math.Floor(by);
			eRows = (int)Math.Ceiling(by + num9) - eTop;
			tx0 = (int)Math.Round(bx);
			tx1 = (int)Math.Round(bx + 0.7 * bw);
			gx0 = (int)Math.Round(bx + 0.82 * bw);
			gx1 = (int)Math.Round(bx + 0.96 * bw);
			capX0 = Math.Max(0, (int)Math.Floor(((double)capTop.X - capHalf) * scale) - cx);
			capX1 = Math.Min(cw - 1, (int)Math.Ceiling(((double)capTop.X + capHalf) * scale) - cx);
			capY0 = Math.Max(0, (int)Math.Floor((double)capTop.Y * scale) - cy);
			capY1 = Math.Min(ch - 1, (int)Math.Ceiling(((double)capTop.Y + 140.0 * k * capScale) * scale) - cy);
			lineRow = -1;
			lineLeft = 0;
			lineRight = 0;
			t0 = Qpc100(Stopwatch.GetTimestamp());
			frames = new List<Frame>();
			stills = new ConcurrentQueue<(long, string)>();
			stillPixels = new ConcurrentDictionary<string, byte[]>();
			offsets = new List<long>();
			offset = 0L;
			using FrameRecorder recorder = new FrameRecorder(screen.Handle, sx, sy, sw, sh, OnFrame);
			recorder.Start();
			List<Event> events = new List<Event>
			{
				new Event("1-step", 2.6, 4.3, 2, "one line on, from rest (line 3 at 5.5 s)"),
				new Event("2-hurried", 4.6, 7.4, 3, "four lines 0.35 s apart: each move interrupted by the next", 5.9),
				new Event("3-back", 7.6, 10.6, 7, "a line on, sent back 0.25 s in (a seek), then on again", 8.85),
				new Event("4-seek-glide", 10.8, 12.4, 8, "a seek two lines on (a glide)"),
				new Event("5-seek-dip", 12.6, 14.4, 10, "a seek six lines on (the dip)"),
				new Event("6-intro", 15.0, 16.6, 1, "a seek back into the intro (no line sung yet), then the first line starts")
			};
			stills.Enqueue((Due(2.5), "rest"));
			stills.Enqueue((Due(2.91), "step-60ms"));
			stills.Enqueue((Due(2.99), "step-140ms"));
			stills.Enqueue((Due(3.15), "step-300ms"));
			stills.Enqueue((Due(4.2), "step-end"));
			await At(8.1);
			Seek(9.6);
			await At(11.0);
			Seek(30.0);
			await At(12.8);
			Seek(60.2);
			await At(14.6);
			Seek(0.0);
			stills.Enqueue((Due(15.2), "intro"));
			stills.Enqueue((Due(16.5), "first-line"));
			await At(16.6);
			recorder.Stop();
			int value4 = frames.Count((Frame x) => x.Covered);
			List<string> list = new List<string>();
			for (int num10 = 0; num10 < frames.Count; num10++)
			{
				if (frames[num10].Covered)
				{
					int num11;
					for (num11 = num10; num11 + 1 < frames.Count && frames[num11 + 1].Covered; num11++)
					{
					}
					list.Add(FormattableString.Invariant($"{(double)(frames[num10].Time + offset - Qpc100(start)) / 10000000.0:F2}–{(double)(frames[num11].Time + offset - Qpc100(start)) / 10000000.0:F2} s"));
					num10 = num11;
				}
			}
			Say($"frames captured: {frames.Count}, missed by the capture: {recorder.Dropped}, with something over the stage (left out): {value4}{((list.Count > 0) ? (" (" + string.Join(", ", list.Take(8)) + ")") : "")}; a frame reached the capture {(double)offset / 10000.0:F2} ms after its time");
			frames.RemoveAll((Frame x) => x.Covered);
			if (frames.Count > 0 && frames.Max((Frame x) => x.CalibrationError) > 0)
			{
				Say($"WARNING: the probe colours came back altered (up to {frames.Max((Frame x) => x.CalibrationError)} levels): the column's place below is not exact");
			}
			scene.Dispose();
			GC.KeepAlive(target);
			GC.KeepAlive(keyClock);
			GC.KeepAlive(run);
			host.Dispose();
			List<double> list2 = frames.Zip(frames.Skip(1), (Frame a, Frame b) => (double)(b.Time - a.Time) / 10000.0).ToList();
			if (list2.Count > 0)
			{
				List<double> list3 = list2.OrderBy((double x) => x).ToList();
				DefaultInterpolatedStringHandler defaultInterpolatedStringHandler2 = new DefaultInterpolatedStringHandler(61, 4);
				defaultInterpolatedStringHandler2.AppendLiteral("frame intervals: p50 ");
				defaultInterpolatedStringHandler2.AppendFormatted(list3[list3.Count / 2], "F2");
				defaultInterpolatedStringHandler2.AppendLiteral(" ms, p95 ");
				defaultInterpolatedStringHandler2.AppendFormatted(list3[(int)((double)list3.Count * 0.95)], "F2");
				defaultInterpolatedStringHandler2.AppendLiteral(" ms, max ");
				defaultInterpolatedStringHandler2.AppendFormatted(list3[list3.Count - 1], "F2");
				defaultInterpolatedStringHandler2.AppendLiteral(" ms (");
				defaultInterpolatedStringHandler2.AppendFormatted(1000.0 / list3[list3.Count / 2], "F1");
				defaultInterpolatedStringHandler2.AppendLiteral(" frames a second)");
				Say(defaultInterpolatedStringHandler2.ToStringAndClear());
			}
			List<Frame> list4 = frames.Where((Frame f) => f.Clock > 0.5).ToList();
			double keyRate = 1.0;
			if (list4.Count > 100)
			{
				double mt = list4.Average((Frame f) => (double)f.Time / 10000000.0);
				double mc = list4.Average((Frame f) => f.Clock);
				double rate = list4.Sum((Frame f) => ((double)f.Time / 10000000.0 - mt) * (f.Clock - mc)) / list4.Sum((Frame f) => ((double)f.Time / 10000000.0 - mt) * ((double)f.Time / 10000000.0 - mt));
				double num12 = list4.Max((Frame f) => Math.Abs(mc + rate * ((double)f.Time / 10000000.0 - mt) - f.Clock));
				List<double> list5 = (from x in list4.Zip(list4.Skip(1), (Frame a, Frame b) => (b.Clock - a.Clock) / ((double)(b.Time - a.Time) / 10000000.0))
					orderby x
					select x).ToList();
				keyRate = rate;
				object[] obj2 = new object[6]
				{
					rate,
					num12 * 1000.0,
					list5[0],
					null,
					null,
					null
				};
				obj2[3] = list5[list5.Count - 1];
				obj2[4] = list5[list5.Count / 20];
				obj2[5] = list5[list5.Count * 19 / 20];
				Say(FormattableString.Invariant(FormattableStringFactory.Create("the compositor's key-frame clock: {0:F4} s a second of the frames' time, within {1:F2} ms of a straight line; a frame's step from {2:F2} to {3:F2} of its interval (p5 {4:F2}, p95 {5:F2})", obj2)));
			}
			List<double> list6 = (from f in frames
				where T(f) <= 2.7 && T(f) > 2.0
				select RowLight(f, 2) into x
				where !double.IsNaN(x)
				orderby x
				select x).ToList();
			double reference = ((list6.Count > 0) ? list6[list6.Count / 2] : double.NaN);
			Say($"the line sung at rest: {reference:F0} (brightness above the background, summed); rows below are relative to it");
			StringBuilder table = new StringBuilder();
			Spring spring = DesktopLayout.LyricsGlide;
			foreach (Event e in events)
			{
				List<Frame> list7 = frames.Where((Frame f) => T(f) >= e.From && T(f) <= e.To && !double.IsNaN(f.Y)).ToList();
				if (list7.Count < 3)
				{
					Say(e.Name + ": too few frames");
					continue;
				}
				StringBuilder stringBuilder = table;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(4, 2, stringBuilder);
				handler.AppendLiteral("# ");
				handler.AppendFormatted(e.Name);
				handler.AppendLiteral(": ");
				handler.AppendFormatted(e.What);
				stringBuilder2.AppendLine(ref handler);
				stringBuilder = table;
				StringBuilder stringBuilder3 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(101, 2, stringBuilder);
				handler.AppendLiteral("# t ms   dt ms   column px   step px   speed px/s   fill px   rows ");
				handler.AppendFormatted(e.Line - 1);
				handler.AppendLiteral("…");
				handler.AppendFormatted(e.Line + 3);
				handler.AppendLiteral(" (light vs the line sung at rest)");
				stringBuilder3.AppendLine(ref handler);
				Frame frame = list7[0];
				foreach (Frame item3 in list7)
				{
					double num13 = (double)(item3.Time - frame.Time) / 10000.0;
					double num14 = (item3.Y - frame.Y) * scale;
					stringBuilder = table;
					StringBuilder stringBuilder4 = stringBuilder;
					IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
					IFormatProvider provider = invariantCulture;
					handler = new StringBuilder.AppendInterpolatedStringHandler(7, 6, stringBuilder, invariantCulture);
					handler.AppendFormatted((T(item3) - e.From) * 1000.0, 7, "F1");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(num13, 7, "F2");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(item3.Y * scale, 11, "F3");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(num14, 9, "F3");
					handler.AppendLiteral(" ");
					handler.AppendFormatted((num13 > 0.0) ? (num14 / num13 * 1000.0) : 0.0, 11, "F1");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(item3.Fill, 9, "F3");
					handler.AppendLiteral("  ");
					stringBuilder4.Append(provider, ref handler);
					for (int num15 = e.Line - 1; num15 <= e.Line + 3; num15++)
					{
						stringBuilder = table;
						StringBuilder stringBuilder5 = stringBuilder;
						invariantCulture = CultureInfo.InvariantCulture;
						IFormatProvider provider2 = invariantCulture;
						handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder, invariantCulture);
						handler.AppendLiteral(" ");
						handler.AppendFormatted(RowLight(item3, num15) / reference, 6, "F3");
						stringBuilder5.Append(provider2, ref handler);
					}
					table.AppendLine();
					frame = item3;
				}
				table.AppendLine();
				Say(e.Name + " (" + e.What + "):");
				Summarise(e, list7, T, scale, pitch, spring, keyRate, RowLight, reference, Say);
				if (e.Name == "6-intro")
				{
					List<Frame> source2 = list7.Where((Frame f) => T(f) < 15.3).ToList();
					List<Frame> source3 = list7.Where((Frame f) => T(f) > 16.4).ToList();
					double num16 = (list7.Max((Frame f) => f.Y) - list7.Min((Frame f) => f.Y)) * scale;
					Say(FormattableString.Invariant($"  the first line's row: {Mid(source2.Select((Frame f) => RowLight(f, 0))) / reference:F3} before it starts (the Mac: a line to come, 0.45 × 0.94² ≈ 0.40), {Mid(source3.Select((Frame f) => RowLight(f, 0))) / reference:F3} once it's sung; the second's {Mid(source2.Select((Frame f) => RowLight(f, 1))) / reference:F3} → {Mid(source3.Select((Frame f) => RowLight(f, 1))) / reference:F3}; the column moved {num16:F2} px meanwhile"));
				}
				await Plot(g, Path.Combine(folder, "plot-" + e.Name + ".png"), e, list7, T, scale, (Frame f) => (from i2 in Enumerable.Range(e.Line - 1, 5)
					select RowLight(f, i2) / reference).ToArray());
			}
			List<Frame> list8 = frames.Where((Frame f) => !double.IsNaN(f.Fill) && T(f) < 14.55).ToList();
			if (list8.Count > 10)
			{
				double num17 = 0.0;
				double num18 = 0.0;
				double num19 = 0.0;
				int num20 = 0;
				int num21 = 0;
				for (int num22 = 1; num22 < list8.Count; num22++)
				{
					double value5 = list8[num22].Fill - list8[num22 - 1].Fill;
					if (Math.Abs(value5) > 20.0)
					{
						num17 = 0.0;
						continue;
					}
					num21++;
					if (Math.Abs(value5) > 0.02)
					{
						num20++;
						num17 = 0.0;
						num19 = Math.Max(num19, Math.Abs(value5));
					}
					else
					{
						num17 += (double)(list8[num22].Time - list8[num22 - 1].Time) / 10000000.0;
						num18 = Math.Max(num18, num17);
					}
				}
				Say($"progress line: the filled end moved in {num20} of {num21} frames (by more than 0.02 px); it stood still for up to {num18 * 1000.0:F0} ms; its biggest step {num19:F2} px (seeks left out)");
				List<Frame> list9 = list8.Where((Frame f) => T(f) >= 3.0 && T(f) <= 8.0).ToList();
				if (list9.Count > 50)
				{
					double mt2 = ((IEnumerable<Frame>)list9).Average((Func<Frame, double>)T);
					double mf = list9.Average((Frame f) => f.Fill);
					double slope = list9.Sum((Frame f) => (T(f) - mt2) * (f.Fill - mf)) / list9.Sum((Frame f) => (T(f) - mt2) * (T(f) - mt2));
					double num23 = list9.Max((Frame f) => Math.Abs(mf + slope * (T(f) - mt2) - f.Fill));
					Say(FormattableString.Invariant($"progress line from 3 to 8 s: {slope:F2} px a second, within {num23:F2} px of a straight line"));
				}
				StringBuilder stringBuilder6 = new StringBuilder("# t s   filled end px\n");
				foreach (Frame item4 in list8)
				{
					StringBuilder stringBuilder = stringBuilder6;
					StringBuilder stringBuilder7 = stringBuilder;
					IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
					IFormatProvider provider3 = invariantCulture;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 3, stringBuilder, invariantCulture);
					handler.AppendFormatted(T(item4), 8, "F4");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(item4.Fill, 9, "F3");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(item4.Clock, 10, "F5");
					stringBuilder7.AppendLine(provider3, ref handler);
				}
				await File.WriteAllTextAsync(Path.Combine(folder, "fill.txt"), stringBuilder6.ToString());
			}
			else
			{
				Say("progress line: not found in the frames");
			}
			foreach (KeyValuePair<string, byte[]> item5 in stillPixels)
			{
				item5.Deconstruct(out var key, out var value6);
				string name = key;
				byte[] px = value6;
				await VisualCapture.WritePngAsync(px, cw, ch, Path.Combine(folder, "still-" + name + ".png"));
				int i = (int)Math.Round(by + (0.42 * r.Height - 0.5 * pitch) * scale) - 6;
				await Zoom(px, cw, ch, (int)bx - 4, i, (int)(0.55 * bw), (int)(pitch * scale) + 12, 4, Path.Combine(folder, "zoom-line-" + name + ".png"));
				if (lineRow >= 0)
				{
					await Zoom(px, cw, ch, lineLeft - 4, lineRow - 6, Math.Min(160, lineRight - lineLeft + 8), 13, 6, Path.Combine(folder, "zoom-progress-" + name + ".png"));
				}
				int titleH = (int)Math.Round(36.0 * k * capScale * scale);
				await Zoom(px, cw, ch, capX0, capY0, capX1 - capX0, titleH, 4, Path.Combine(folder, "zoom-title-" + name + ".png"));
				key = name;
				if ((key == "rest" || key == "step-end") ? true : false)
				{
					Say(FormattableString.Invariant($"sharpness at rest ({name}; the steepest 1 % of steps from pixel to pixel, against the contrast): the line sung {Sharpness(px, cw, (int)bx, i + 6, (int)(0.55 * bw), (int)(pitch * scale)):F3}, the caption's title {Sharpness(px, cw, capX0, capY0, capX1 - capX0, titleH):F3}"));
				}
			}
			await File.WriteAllTextAsync(Path.Combine(folder, "frames.txt"), table.ToString());
			await File.WriteAllLinesAsync(Path.Combine(folder, "summary.txt"), report);
		}
		async Task At(double seconds)
		{
			double num24 = seconds - Stopwatch.GetElapsedTime(start).TotalSeconds;
			if (num24 > 0.0)
			{
				await Task.Delay(TimeSpan.FromSeconds(num24));
			}
		}
		long Due(double seconds)
		{
			return Qpc100(start) + (long)(seconds * 10000000.0);
		}
		unsafe void FindLine(CapturedFrame f, ref int row, ref int left, ref int right)
		{
			int num24 = 0;
			int num25 = 0;
			for (int j = capY0; j <= capY1; j++)
			{
				byte* ptr = f.Row(j + 2) + 8;
				int num26 = 255;
				for (int l = capX0; l <= capX1; l++)
				{
					num26 = Math.Min(num26, ptr[l * 4] + 5 * ptr[l * 4 + 1] + 2 * ptr[l * 4 + 2] >> 3);
				}
				int num27 = 0;
				int num28 = 0;
				int num29 = 0;
				int num30 = 0;
				int num31 = 0;
				int num32 = 0;
				for (int m = capX0; m <= capX1; m++)
				{
					int num33 = ptr[m * 4] + 5 * ptr[m * 4 + 1] + 2 * ptr[m * 4 + 2] >> 3;
					if (num33 > num26 + 20)
					{
						if (num27 == 0)
						{
							num28 = m;
							num31 = 0;
						}
						num27++;
						num31 += num33;
						if (num27 > num29)
						{
							num29 = num27;
							num30 = num28;
							num32 = num31;
						}
					}
					else
					{
						num27 = 0;
					}
				}
				int num34 = ((num29 > 0) ? (num32 / num29) : 0);
				if (num29 > num24 + 2 || (Math.Abs(num29 - num24) <= 2 && num34 > num25))
				{
					num24 = num29;
					num25 = num34;
					row = j;
					left = num30;
					right = num30 + num29 - 1;
				}
			}
			if (num24 < (capX1 - capX0) / 3)
			{
				row = -1;
			}
		}
		unsafe static int L(byte* p)
		{
			return *p + 5 * p[1] + 2 * p[2] >> 3;
		}
		static double Mid(IEnumerable<double> xs)
		{
			List<double> list10 = (from x in xs
				where !double.IsNaN(x)
				orderby x
				select x).ToList();
			if (list10.Count <= 0)
			{
				return double.NaN;
			}
			return list10[list10.Count / 2];
		}
		unsafe void OnFrame(CapturedFrame f)
		{
			Frame frame2 = new Frame
			{
				Time = f.Time
			};
			if (offsets.Count < 64)
			{
				offsets.Add(Qpc100(Stopwatch.GetTimestamp()) - f.Time);
				offset = Median(offsets);
			}
			for (int j = 0; j < sw; j += 8)
			{
				if (frame2.Covered)
				{
					break;
				}
				frame2.Covered = !Whole(f.Row(0) + j * 4) || !Whole(f.Row(ch + 2) + j * 4) || !Whole(f.Row(sh - 1) + j * 4);
			}
			for (int l = 0; l < sh; l += 8)
			{
				if (frame2.Covered)
				{
					break;
				}
				frame2.Covered = !Whole(f.Row(l)) || !Whole(f.Row(l) + (sw - 1) * 4);
			}
			byte* ptr = f.Row(probeTop + 3) + 28;
			byte* ptr2 = f.Row(probeTop + 3) + 124;
			byte* ptr3 = f.Row(probeTop + 3) + 76;
			frame2.CalibrationError = Math.Abs(ptr[2] - 37) + Math.Abs(ptr[1] - 200) + Math.Abs(*ptr - 90) + Math.Abs(ptr2[2] - 255) + Math.Abs(ptr2[1] - 3) + Math.Abs(*ptr2 - 128);
			frame2.Y = lo + (double)(ptr3[2] * 65536 + ptr3[1] * 256 + *ptr3) / 16777215.0 * (hi - lo);
			byte* ptr4 = f.Row(probeTop + 3) + 172;
			frame2.Clock = (double)(ptr4[2] * 65536 + ptr4[1] * 256 + *ptr4) / 16777215.0 * 1000.0;
			frame2.Energy = new float[eRows];
			for (int m = 0; m < eRows; m++)
			{
				int num24 = eTop + m;
				if (num24 >= 0 && num24 < ch)
				{
					byte* ptr5 = f.Row(num24 + 2) + 8;
					int num25 = 0;
					for (int n = gx0; n < gx1; n++)
					{
						num25 += L(ptr5 + n * 4);
					}
					num25 /= Math.Max(1, gx1 - gx0);
					int num26 = 0;
					for (int num27 = tx0; num27 < tx1; num27++)
					{
						int num28 = L(ptr5 + num27 * 4) - num25;
						if (num28 > 0)
						{
							num26 += num28;
						}
					}
					frame2.Energy[m] = num26;
				}
			}
			if (lineRow < 0 && !frame2.Covered && f.Time + offset - t0 > 15000000)
			{
				FindLine(f, ref lineRow, ref lineLeft, ref lineRight);
			}
			if (lineRow >= 0)
			{
				frame2.Fill = FillEnd(f.Row(lineRow + 2) + 8, lineLeft, lineRight);
			}
			(long, string) result;
			while (!frame2.Covered && stills.TryPeek(out result) && result.Item1 <= f.Time + offset)
			{
				stills.TryDequeue(out (long, string) _);
				byte[] array = new byte[cw * ch * 4];
				fixed (byte* ptr6 = array)
				{
					for (int num29 = 0; num29 < ch; num29++)
					{
						Buffer.MemoryCopy(f.Row(num29 + 2) + 8, ptr6 + num29 * cw * 4, cw * 4, cw * 4);
					}
				}
				stillPixels[result.Item2] = array;
			}
			frames.Add(frame2);
		}
		double Position()
		{
			return anchorPos + Stopwatch.GetElapsedTime(anchorAt).TotalSeconds;
		}
		double RowLight(Frame f, int num25)
		{
			if (double.IsNaN(f.Y) || f.Energy.Length == 0)
			{
				return double.NaN;
			}
			double num24 = by + (f.Y + (double)num25 * pitch) * scale - (double)eTop;
			double num26 = num24 + pitch * scale;
			double num27 = 0.0;
			for (int j = Math.Max(0, (int)Math.Floor(num24)); j < Math.Min(f.Energy.Length, (int)Math.Ceiling(num26)); j++)
			{
				double num28 = Math.Min(j + 1, num26) - Math.Max(j, num24);
				if (num28 > 0.0)
				{
					num27 += (double)f.Energy[j] * num28;
				}
			}
			return num27;
		}
		void Say(string line)
		{
			report.Add(line);
			Console.WriteLine(line);
		}
		void Seek(double to)
		{
			anchorPos = to;
			anchorAt = Stopwatch.GetTimestamp();
			scene.Update(settings, track with
			{
				Position = to
			}, (DateTimeOffset _) => Position(), music: true, licenceAllowed: true);
		}
		double T(Frame f)
		{
			return (double)(f.Time + offset - Qpc100(start)) / 10000000.0;
		}
		unsafe static bool Whole(byte* p)
		{
			if (Math.Abs(p[2] - Sentinel.R) < 6 && Math.Abs(p[1] - Sentinel.G) < 6)
			{
				return Math.Abs(*p - Sentinel.B) < 6;
			}
			return false;
		}
	}

	private static void Summarise(Event e, List<Frame> f, Func<Frame, double> T, double scale, double pitch, Spring spring, double keyRate, Func<Frame, int, double> light, double reference, Action<string> say)
	{
		List<(double, double, double)> list = new List<(double, double, double)>();
		for (int i = 1; i < f.Count; i++)
		{
			double num = (double)(f[i].Time - f[i - 1].Time) / 10000000.0;
			double num2 = (f[i].Y - f[i - 1].Y) * scale;
			list.Add((T(f[i]), num2, (num > 0.0) ? (num2 / num) : 0.0));
		}
		List<(double, double, double)> list2 = list.Where<(double, double, double)>(((double T, double Step, double Speed) s) => Math.Abs(s.Step) > 0.005).ToList();
		if (list2.Count == 0)
		{
			say("  the column never moved");
			return;
		}
		double num3 = list2.Max<(double, double, double)>(((double T, double Step, double Speed) s) => Math.Abs(s.Speed));
		double num4 = 0.0;
		for (int num5 = 1; num5 < list.Count; num5++)
		{
			if (Math.Abs(list[num5].Item2) > 0.005 || Math.Abs(list[num5 - 1].Item2) > 0.005)
			{
				num4 = Math.Max(num4, Math.Abs(list[num5].Item3 - list[num5 - 1].Item3));
			}
		}
		double startT = list2[0].Item1;
		double item = list2[list2.Count - 1].Item1;
		say(FormattableString.Invariant($"  moving {startT - e.From:F3}…{item - e.From:F3} s, peak {num3:F0} px/s, biggest frame-to-frame change of speed {num4:F0} px/s ({num4 / num3 * 100.0:F0} % of the peak)"));
		double num6 = 0.0;
		for (int num7 = 1; num7 < list.Count; num7++)
		{
			if (Math.Abs(list[num7].Item2) < 20.0 && Math.Abs(list[num7 - 1].Item2) < 20.0)
			{
				num6 = Math.Max(num6, Math.Abs(list[num7].Item2 - list[num7 - 1].Item2));
			}
		}
		say(FormattableString.Invariant($"  the biggest change of a frame's step from the one before: {num6:F3} px"));
		if (e.Name != "5-seek-dip")
		{
			List<string> list3 = new List<string>();
			int[] array = new int[3] { 60, 144, 240 };
			foreach (int num9 in array)
			{
				double num10 = 0.0;
				double num11 = double.NaN;
				for (double num12 = startT - 0.05; num12 + 2.0 / (double)num9 <= Math.Min(e.To, item + 0.1); num12 += 1.0 / (double)num9)
				{
					double num13 = (Y(num12 + 1.0 / (double)num9) - Y(num12)) * scale;
					if (!double.IsNaN(num11))
					{
						num10 = Math.Max(num10, Math.Abs(num13 - num11));
					}
					num11 = num13;
				}
				list3.Add(FormattableString.Invariant($"{num9} Hz {num10:F2} px"));
			}
			say("  as a screen shows it, the biggest change of a frame's step: " + string.Join(", ", list3));
		}
		if (e.Chain > 0.0)
		{
			List<(double, double, double)> list4 = list.Where<(double, double, double)>(((double T, double Step, double Speed) s) => s.T > startT && s.T < e.Chain + 0.1).ToList();
			int num14 = list4.Count<(double, double, double)>(((double T, double Step, double Speed) s) => Math.Abs(s.Step) < 0.002);
			double num15 = ((list4.Count > 0) ? list4.Min<(double, double, double)>(((double T, double Step, double Speed) s) => Math.Abs(s.Speed)) : 0.0);
			say(FormattableString.Invariant($"  sent on mid-way: {num14} of {list4.Count} frames stood still before the last line's move; its slowest {num15:F0} px/s"));
		}
		double y = f[0].Y;
		List<Frame> list5 = f;
		double y2 = list5[list5.Count - 1].Y;
		if (Math.Abs(y2 - y) > 0.01)
		{
			int way = Math.Sign(y2 - y);
			double val = f.Max((Frame x) => (double)way * (x.Y - y2)) * scale;
			say(FormattableString.Invariant($"  from {y * scale:F2} to {y2 * scale:F2} px; past the end by {Math.Max(0.0, val):F2} px at most"));
		}
		if (!(e.Name == "1-step") || !(Math.Abs(y2 - y) > 0.01))
		{
			return;
		}
		(double, string)[] array2 = new(double, string)[2]
		{
			(1.0, "in real time"),
			(keyRate, FormattableString.Invariant($"on the key-frame clock ({keyRate:F3})"))
		};
		for (int num8 = 0; num8 < array2.Length; num8++)
		{
			(double, string) tuple = array2[num8];
			double item2 = tuple.Item1;
			string item3 = tuple.Item2;
			double num16 = 0.0;
			double num17 = double.MaxValue;
			for (double num18 = startT - 0.03; num18 <= startT + 0.005; num18 += 0.0001)
			{
				double num19 = 0.0;
				foreach (Frame item4 in f)
				{
					double num20 = AuraLyricsMotion.Progress(spring, (T(item4) - num18) * item2);
					double num21 = (y + (y2 - y) * num20 - item4.Y) * scale;
					num19 += num21 * num21;
				}
				if (num19 < num17)
				{
					num17 = num19;
					num16 = num18;
				}
			}
			double num22 = 0.0;
			double num23 = 0.0;
			for (int num24 = 0; num24 < f.Count; num24++)
			{
				double num25 = AuraLyricsMotion.Progress(spring, (T(f[num24]) - num16) * item2);
				num22 = Math.Max(num22, Math.Abs((y + (y2 - y) * num25 - f[num24].Y) * scale));
				if (num24 != 0)
				{
					double num26 = AuraLyricsMotion.Progress(spring, (T(f[num24 - 1]) - num16) * item2);
					double num27 = (y2 - y) * (num25 - num26) * scale;
					double num28 = (f[num24].Y - f[num24 - 1].Y) * scale;
					if (Math.Abs(num27) > 0.3)
					{
						num23 = Math.Max(num23, Math.Abs(num28 - num27) / Math.Abs(num27));
					}
				}
			}
			say(FormattableString.Invariant($"  against the Mac's spring (response {spring.Response}, damping {spring.DampingFraction}) {item3}: within {num22:F3} px; each frame's step within {num23 * 100.0:F1} %"));
		}
		int i2;
		for (i2 = e.Line + 2; i2 <= e.Line + 3; i2++)
		{
			double num29 = light(f[0], i2);
			double num30 = f.Min((Frame x) => light(x, i2));
			double num31 = f.Max((Frame x) => light(x, i2));
			say(FormattableString.Invariant($"  row {i2} (to come, {i2 - e.Line} → {i2 - e.Line - 1} lines away): its light on the way from {num30 / num29 * 100.0:F1} to {num31 / num29 * 100.0:F1} % of its light at rest"));
		}
		List<string> list6 = new List<string>();
		for (int num32 = e.Line - 1; num32 <= e.Line + 3; num32++)
		{
			double num33 = light(f[0], num32);
			Func<Frame, int, double> func = light;
			List<Frame> list7 = f;
			double num34 = func(list7[list7.Count - 1], num32);
			double num35 = 0.0;
			double num36 = 0.0;
			foreach (Frame item5 in f)
			{
				double num37 = Math.Clamp((item5.Y - y) / (y2 - y), 0.0, 1.0);
				double val2 = (light(item5, num32) - (num33 + (num34 - num33) * num37)) / reference;
				num35 = Math.Max(num35, val2);
				num36 = Math.Min(num36, val2);
			}
			list6.Add(FormattableString.Invariant($"row {num32} +{num35:F3}/{num36:F3}"));
		}
		say("  each row's light against a straight cross-fade (of the line sung's): " + string.Join(", ", list6));
		int num38 = e.Line + 1;
		double num39 = light(f[0], num38);
		Func<Frame, int, double> func2 = light;
		List<Frame> list8 = f;
		double num40 = func2(list8[list8.Count - 1], num38);
		double num41 = 0.0;
		foreach (Frame item6 in f)
		{
			double num42 = Math.Clamp((item6.Y - y) / (y2 - y), 0.0, 1.0);
			double num43 = num39 + (num40 - num39) * num42;
			num41 = Math.Max(num41, (num43 - light(item6, num38)) / num40);
		}
		say(FormattableString.Invariant($"  row {num38} (becoming the line sung): {num39 / reference:F3} → {num40 / reference:F3}; at most {num41 * 100.0:F1} % of its end light below a straight cross-fade"));
		double Y(double t)
		{
			int num44 = f.FindIndex((Frame x) => T(x) >= t);
			if (num44 <= 0)
			{
				return f[Math.Max(num44, 0)].Y;
			}
			double num45 = T(f[num44 - 1]);
			double num46 = T(f[num44]);
			return f[num44 - 1].Y + (f[num44].Y - f[num44 - 1].Y) * ((num46 > num45) ? ((t - num45) / (num46 - num45)) : 0.0);
		}
	}

	private static async Task Plot(Graphics g, string path, Event e, List<Frame> f, Func<Frame, double> T, double scale, Func<Frame, double[]> rows)
	{
		double t0 = e.From;
		double t1 = e.To;
		List<double> source = f.Select((Frame x) => x.Y * scale).ToList();
		double ymin = source.Min();
		double ymax = source.Max();
		if (ymax - ymin < 1.0)
		{
			ymin -= 1.0;
			ymax += 1.0;
		}
		List<(double T, double V)> speeds = new List<(double, double)>();
		for (int num = 1; num < f.Count; num++)
		{
			double num2 = (double)(f[num].Time - f[num - 1].Time) / 10000000.0;
			if (num2 > 0.0)
			{
				speeds.Add((T(f[num]), (f[num].Y - f[num - 1].Y) * scale / num2));
			}
		}
		double vmax = Math.Max(1.0, (speeds.Count > 0) ? speeds.Max(((double T, double V) s) => Math.Abs(s.V)) : 1.0);
		List<double[]> light = f.Select(rows).ToList();
		await VisualCapture.WritePngAsync(SceneStill.Draw(g, 900, 660, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.07f, 0.07f, 0.08f));
			ctx.FillRectangle(new RectangleF(0f, 0f, 900f, 660f), brush);
			ID2D1SolidColorBrush grid = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 0.15f));
			try
			{
				Panel(ctx, grid, 20, 200, (int i) => (T(f[i]), f[i].Y * scale), f.Count, ymin, ymax, new Color4(0.45f, 0.75f, 1f), dots: true);
				Panel(ctx, grid, 240, 180, (int i) => speeds[i], speeds.Count, 0.0 - vmax, vmax, new Color4(1f, 0.75f, 0.35f), dots: true);
				Color4[] array = new Color4[5]
				{
					new Color4(0.6f, 0.6f, 0.6f),
					new Color4(1f, 1f, 1f),
					new Color4(0.5f, 1f, 0.6f),
					new Color4(1f, 0.5f, 0.6f),
					new Color4(0.7f, 0.6f, 1f)
				};
				for (int num3 = 0; num3 < 5; num3++)
				{
					int jj = num3;
					Panel(ctx, grid, 440, 200, (int i) => (T(f[i]), light[i][jj]), f.Count, 0.0, 1.15, array[num3], dots: false);
				}
			}
			finally
			{
				if ((object)grid != null)
				{
					((IDisposable)grid).Dispose();
				}
			}
		}), 900, 660, path);
		void Panel(ID2D1DeviceContext ctx, ID2D1SolidColorBrush grid, int top, int h, Func<int, (double T, double V)?> point, int count, double lo, double hi, Color4 colour, bool dots)
		{
			ctx.DrawRectangle((RawRectF)new RectangleF(40f, top, 840f, h), grid, 1f);
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(colour);
			Vector2? vector = null;
			for (int i = 0; i < count; i++)
			{
				(double, double)? tuple = point(i);
				if (tuple.HasValue)
				{
					(double, double) valueOrDefault = tuple.GetValueOrDefault();
					if (!double.IsNaN(valueOrDefault.Item2))
					{
						Vector2 point2 = new Vector2(X(valueOrDefault.Item1), (float)((double)(top + h) - Math.Clamp((valueOrDefault.Item2 - lo) / (hi - lo), 0.0, 1.0) * (double)h));
						if (vector.HasValue)
						{
							Vector2 point3 = vector.GetValueOrDefault();
							ctx.DrawLine(in point3, in point2, brush, 1.5f);
						}
						if (dots)
						{
							ctx.FillRectangle(new RectangleF(point2.X - 1f, point2.Y - 1f, 2f, 2f), brush);
						}
						vector = point2;
						continue;
					}
				}
				vector = null;
			}
		}
		float X(double num3)
		{
			return (float)(40.0 + (num3 - t0) / (t1 - t0) * 840.0);
		}
	}

	private static double Sharpness(byte[] px, int w, int x, int y, int zw, int zh)
	{
		int num = px.Length / 4 / w;
		int num2 = 255;
		int num3 = 0;
		List<int> list = new List<int>();
		for (int i = Math.Max(0, y); i < Math.Min(num - 1, y + zh); i++)
		{
			for (int j = Math.Max(0, x); j < Math.Min(w - 1, x + zw); j++)
			{
				int num4 = L(j, i);
				num2 = Math.Min(num2, num4);
				num3 = Math.Max(num3, num4);
				list.Add(Math.Abs(L(j + 1, i) - num4));
				list.Add(Math.Abs(L(j, i + 1) - num4));
			}
		}
		if (list.Count == 0 || num3 <= num2)
		{
			return 0.0;
		}
		list.Sort();
		return list.Skip(list.Count * 99 / 100).Average() / (double)(num3 - num2);
		int L(int num6, int num5)
		{
			return px[(num5 * w + num6) * 4] + 5 * px[(num5 * w + num6) * 4 + 1] + 2 * px[(num5 * w + num6) * 4 + 2] >> 3;
		}
	}

	private static async Task Zoom(byte[] px, int w, int h, int x, int y, int zw, int zh, int times, string path)
	{
		x = Math.Clamp(x, 0, w - 1);
		y = Math.Clamp(y, 0, h - 1);
		zw = Math.Max(1, Math.Min(zw, w - x));
		zh = Math.Max(1, Math.Min(zh, h - y));
		byte[] array = new byte[zw * times * zh * times * 4];
		for (int i = 0; i < zh * times; i++)
		{
			for (int j = 0; j < zw * times; j++)
			{
				Buffer.BlockCopy(px, ((y + i / times) * w + x + j / times) * 4, array, (i * zw * times + j) * 4, 4);
			}
		}
		await VisualCapture.WritePngAsync(array, zw * times, zh * times, path);
	}

	private unsafe static double FillEnd(byte* row, int left, int right)
	{
		if (right - left < 24)
		{
			return double.NaN;
		}
		int num = L(left + 3);
		int num2 = L(right - 3);
		if (num - num2 < 30)
		{
			return double.NaN;
		}
		double num3 = (double)(num + num2) / 2.0;
		for (int i = left + 1; i <= right; i++)
		{
			if ((double)L(i) < num3)
			{
				return (double)(i - 1) + ((double)L(i - 1) - num3) / (double)Math.Max(1, L(i - 1) - L(i)) - (double)left;
			}
		}
		return right - left;
		unsafe int L(int x)
		{
			return row[x * 4] + 5 * row[x * 4 + 1] + 2 * row[x * 4 + 2] >> 3;
		}
	}

	private static CompositionColorBrush Probe(Compositor c, ContainerVisual into, int x, int y)
	{
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(6f, 6f);
		spriteVisual.Offset = new Vector3(x, y, 0f);
		CompositionColorBrush result = (CompositionColorBrush)(spriteVisual.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(byte.MaxValue, 0, 0, 0)));
		into.Children.InsertAtTop(spriteVisual);
		return result;
	}

	private static string F(double x)
	{
		return x.ToString("R", CultureInfo.InvariantCulture);
	}

	private static long Qpc100(long timestamp)
	{
		return (long)((double)timestamp * (10000000.0 / (double)Stopwatch.Frequency));
	}

	private static long Median(List<long> xs)
	{
		if (xs.Count == 0)
		{
			return 0L;
		}
		long[] array = xs.ToArray();
		Array.Sort(array);
		return array[array.Length / 2];
	}

	private static (int, int)? SizeArg(string[] args)
	{
		int num = Array.IndexOf(args, "--size");
		if (num < 0 || num + 1 >= args.Length)
		{
			return null;
		}
		string[] array = args[num + 1].Split((ReadOnlySpan<char>)new char[3] { 'x', 'X', '×' });
		if (array.Length != 2 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2) || result < 640 || result2 < 480)
		{
			return null;
		}
		return (result, result2);
	}

	private static double? NumberArg(string[] args, string name)
	{
		int num = Array.IndexOf(args, name);
		if (num < 0 || num + 1 >= args.Length || !double.TryParse(args[num + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !(result > 0.0))
		{
			return null;
		}
		return result;
	}

	private unsafe static int RefreshOf(string device)
	{
		DEVMODEW devMode = new DEVMODEW
		{
			dmSize = (ushort)sizeof(DEVMODEW)
		};
		if (!EnumDisplaySettingsW(device, -1, ref devMode))
		{
			return 0;
		}
		return (int)devMode.dmDisplayFrequency;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool EnumDisplaySettingsW(string device, int mode, ref DEVMODEW devMode);
}
