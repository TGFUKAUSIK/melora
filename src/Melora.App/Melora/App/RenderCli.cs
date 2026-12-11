using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Melora.Animation;
using Melora.App.Desktop;
using Melora.App.Lock;
using Melora.App.Preview;
using Melora.Audio;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Glow;
using Melora.Hardware;
using Melora.Ipc;
using Melora.Island;
using Melora.Keys;
using Melora.Licence;
using Melora.Live;
using Melora.Lyrics;
using Melora.Media;
using Melora.Mirror;
using Melora.Platform;
using Melora.Platform.Audio;
using Melora.Platform.Hardware;
using Melora.Platform.Shell;
using Melora.Platform.Taskbar;
using Melora.Rendering;
using Melora.Rendering.Glow;
using Melora.Rendering.Live;
using Melora.Rendering.Lyrics;
using Melora.Rendering.M9;
using Melora.Settings;
using Melora.Symbols;
using Melora.Weather;
using Vortice;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Direct3D11;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.Graphics.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App;

public static class RenderCli
{
	private sealed record CheckSong(string Group, string Artist, string Title, string Album);

	private sealed class CheckRow
	{
		public required CheckSong Song;

		public readonly Dictionary<CoverSource, int> Nominated = new Dictionary<CoverSource, int>();

		public readonly HashSet<CoverSource> Silent = new HashSet<CoverSource>();

		public readonly Dictionary<CoverSource, List<(CoverCandidate Candidate, CoverFinder.Picture Picture)>> Tops = new Dictionary<CoverSource, List<(CoverCandidate, CoverFinder.Picture)>>();

		public readonly List<(CoverSource A, CoverSource B, double Difference)> Shared = new List<(CoverSource, CoverSource, double)>();

		public readonly List<(CoverSource A, CoverSource B, double Difference)> Firsts = new List<(CoverSource, CoverSource, double)>();

		public (CoverCandidate Candidate, CoverFinder.Picture Picture)? Reference;

		public double Closest = 1.0;

		public double Flatness;

		public (CoverSource Source, int Width, int Height)? Big;

		public readonly List<(CoverCandidate Candidate, double Difference)> Others = new List<(CoverCandidate, double)>();

		public bool Confirmed => Reference.HasValue;

		public bool BigEnough
		{
			get
			{
				(CoverSource, int, int)? big = Big;
				if (big.HasValue)
				{
					(CoverSource, int, int) valueOrDefault = big.GetValueOrDefault();
					return Math.Max(valueOrDefault.Item2, valueOrDefault.Item3) >= 1000;
				}
				return false;
			}
		}
	}

	private sealed record Pose(string Name, Action<IslandState> Set, bool Video = false, bool Floating = true, float Width = 560f, float Height = 220f, bool Glass = false, string? Hover = null, (Track? Track, Artwork? Art)? Playing = null);

	private sealed class TimingContext(SynchronizationContext inner) : SynchronizationContext()
	{
		private long stopAt = long.MaxValue;

		public double Busy { get; private set; }

		public void Add(double ms)
		{
			Busy += ms;
		}

		public void Stop()
		{
			stopAt = Stopwatch.GetTimestamp();
		}

		public override void Post(SendOrPostCallback d, object? state)
		{
			inner.Post(delegate
			{
				SynchronizationContext current = SynchronizationContext.Current;
				SynchronizationContext.SetSynchronizationContext(this);
				long timestamp = Stopwatch.GetTimestamp();
				try
				{
					d(state);
				}
				finally
				{
					double totalMilliseconds = Stopwatch.GetElapsedTime(timestamp, Math.Min(Stopwatch.GetTimestamp(), stopAt)).TotalMilliseconds;
					if (totalMilliseconds > 0.0)
					{
						Busy += totalMilliseconds;
					}
					SynchronizationContext.SetSynchronizationContext(current);
				}
			}, null);
		}
	}

	private sealed class PerfPacer : IDisposable
	{
		private readonly nint timer = CreateWaitableTimerExW(0, null, 2u, 2031619u);

		public void Sleep(double seconds)
		{
			long due = -(long)(seconds * 10000000.0);
			if (timer != 0 && SetWaitableTimer(timer, ref due, 0, 0, 0, resume: false))
			{
				WaitForSingleObject(timer, 1000u);
			}
			else
			{
				Thread.Sleep(Math.Max(1, (int)Math.Round(seconds * 1000.0)));
			}
		}

		public void Dispose()
		{
			if (timer != 0)
			{
				CloseHandle(timer);
			}
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
		private static extern nint CreateWaitableTimerExW(nint attributes, string? name, uint flags, uint access);

		[DllImport("kernel32.dll")]
		private static extern bool SetWaitableTimer(nint timer, ref long due, int period, nint routine, nint arg, bool resume);

		[DllImport("kernel32.dll")]
		private static extern uint WaitForSingleObject(nint handle, uint ms);

		[DllImport("kernel32.dll")]
		private static extern bool CloseHandle(nint handle);
	}

	public const string CoverCheckFlag = "--cover-check";

	private static readonly CoverSource[] CheckSources = new CoverSource[3]
	{
		CoverSource.Deezer,
		CoverSource.Apple,
		CoverSource.MusicBrainz
	};

	private const int CheckOthers = 6;

	private const string CoverDragFlag = "--render-cover-drag";

	public static readonly string[] Flags;

	private static float pictureScale;

	private const string EnlargeFlag = "--render-enlarge";

	public const string GlassFlag = "--render-glass";

	private const string HardwareFlag = "--render-hardware";

	private static readonly HardwareSnapshot DemoHardware;

	public const string LiveFlag = "--render-live";

	private static readonly Dictionary<string, Artwork?> leyStills;

	private static readonly Action<TypingSpeedModel>[] Moods;

	private const double StillClock = 100.0;

	public const string PerfFlag = "--render-perf";

	private const int PerfW = 1920;

	private const int PerfH = 1080;

	private static readonly TimeSpan PerfRun;

	private static readonly TimeSpan PerfWarm;

	private static Compositor? perfCompositor;

	public const string SmoothFlag = "--render-smooth";

	private const string TrayFlag = "--render-tray";

	private const string TrialNoticeFlag = "--render-trial-notice";

	private static string[] M9Flags => new string[2] { "--render-speed", "--render-michael" };

	public static int? CoverCheck(string[] args)
	{
		int num = Array.IndexOf(args, "--cover-check");
		if (num < 0)
		{
			return null;
		}
		Log.ConsoleOnly = true;
		if (num + 2 >= args.Length)
		{
			Console.Error.WriteLine("usage: Melora.exe --cover-check <list.tsv> <folder>");
			return 2;
		}
		try
		{
			return CoverCheckAsync(args[num + 1], args[num + 2]).GetAwaiter().GetResult();
		}
		catch (Exception value)
		{
			Console.Error.WriteLine($"cover check failed: {value}");
			return 1;
		}
	}

	private static async Task<int> CoverCheckAsync(string list, string folder)
	{
		Directory.CreateDirectory(folder);
		List<CheckSong> songs = (from l in File.ReadAllLines(list, Encoding.UTF8)
			where l.Length > 0 && !l.StartsWith('#')
			select l.Split('\t') into c
			where c.Length >= 3 && c[0] != "group"
			select new CheckSong(c[0].Trim(), c[1].Trim(), c[2].Trim(), (c.Length > 3) ? c[3].Trim() : "")).ToList();
		CoverFinder finder = ArtworkLookup.Finder(null);
		finder.Patient = true;
		List<CheckRow> rows = new List<CheckRow>();
		Stopwatch clock = Stopwatch.StartNew();
		int result;
		await using (StreamWriter progress = new StreamWriter(Path.Combine(folder, "progress.txt"), append: false, Encoding.UTF8)
		{
			AutoFlush = true
		})
		{
			await progress.WriteLineAsync($"{songs.Count} songs, Apple storefront {finder.Store}");
			foreach (CheckSong song in songs)
			{
				using CancellationTokenSource cancel = new CancellationTokenSource(TimeSpan.FromMinutes(3L));
				CheckRow row = new CheckRow
				{
					Song = song
				};
				try
				{
					await CheckSongAsync(finder, row, cancel.Token);
				}
				catch (OperationCanceledException)
				{
					row.Silent.UnionWith(CheckSources.Where((CoverSource s) => !row.Tops.ContainsKey(s)));
				}
				rows.Add(row);
				string[] obj = new string[5]
				{
					$"{rows.Count}/{songs.Count} {clock.Elapsed:mm\\:ss} {song.Artist} — {song.Title}: ",
					string.Join(", ", CheckSources.Select((CoverSource s) => $"{s} {(row.Tops.ContainsKey(s) ? "yes" : (row.Silent.Contains(s) ? "silent" : "no"))} ({row.Nominated.GetValueOrDefault(s)})")),
					row.Confirmed ? ("; confirmed " + Num(row.Closest) + ", flat " + Num(row.Flatness)) : "; not confirmed",
					null,
					null
				};
				(CoverSource, int, int)? big = row.Big;
				object obj2;
				if (big.HasValue)
				{
					(CoverSource, int, int) valueOrDefault = big.GetValueOrDefault();
					obj2 = $"; big {valueOrDefault.Item2}×{valueOrDefault.Item3} from {valueOrDefault.Item1}";
				}
				else
				{
					obj2 = "";
				}
				obj[3] = (string)obj2;
				obj[4] = ((row.Others.Count > 0) ? ("; others " + string.Join(' ', row.Others.Select<(CoverCandidate, double), string>(((CoverCandidate Candidate, double Difference) o) => Num(o.Difference)))) : "");
				await progress.WriteLineAsync(string.Concat(obj));
			}
			await File.WriteAllTextAsync(Path.Combine(folder, "report.md"), CheckReport(rows, finder.Store, clock.Elapsed), Encoding.UTF8);
			await File.WriteAllLinesAsync(Path.Combine(folder, "results.tsv"), rows.Select(delegate(CheckRow r)
			{
				List<string> list2 = new List<string>();
				list2.Add(r.Song.Group);
				list2.Add(r.Song.Artist);
				list2.Add(r.Song.Title);
				list2.Add(r.Song.Album);
				list2.AddRange(CheckSources.Select((CoverSource s) => (!r.Tops.ContainsKey(s)) ? ((!r.Silent.Contains(s)) ? "0" : "?") : "1"));
				list2.Add(r.Confirmed ? Num(r.Closest) : "");
				list2.Add(r.Confirmed ? Num(r.Flatness) : "");
				(CoverSource, int, int)? big2 = r.Big;
				object item;
				if (big2.HasValue)
				{
					(CoverSource, int, int) valueOrDefault2 = big2.GetValueOrDefault();
					item = $"{valueOrDefault2.Item2}x{valueOrDefault2.Item3} {valueOrDefault2.Item1}";
				}
				else
				{
					item = "";
				}
				list2.Add((string)item);
				list2.Add(string.Join(' ', r.Others.Select<(CoverCandidate, double), string>(((CoverCandidate Candidate, double Difference) o) => Num(o.Difference))));
				return string.Join('\t', new ReadOnlySpan<string>(list2.ToArray()));
			}), Encoding.UTF8);
			Console.WriteLine($"cover check: {rows.Count((CheckRow r) => r.Confirmed)} of {rows.Count} confirmed by two sources, {rows.Count((CheckRow r) => r.Confirmed && r.BigEnough)} of them big; report in {folder}");
			result = 0;
		}
		return result;
	}

	private static string Num(double d)
	{
		return d.ToString("0.000", CultureInfo.InvariantCulture);
	}

	private static async Task CheckSongAsync(CoverFinder finder, CheckRow row, CancellationToken cancel)
	{
		CheckSong song = row.Song;
		CoverFinder.SourceAnswer[] answers = await Task.WhenAll(CheckSources.Select((CoverSource s) => finder.NominateAsync(s, song.Artist, song.Title, song.Album, cancel)));
		CoverFinder.SourceAnswer byTitle = await finder.NominateByTitleAsync(song.Artist, song.Title, song.Album, cancel);
		CoverFinder.SourceAnswer[] array = answers;
		foreach (CoverFinder.SourceAnswer a in array)
		{
			row.Nominated[a.Source] = a.Found.Count;
			if (!a.Answered)
			{
				row.Silent.Add(a.Source);
			}
			List<(CoverCandidate, CoverFinder.Picture)> pictures = new List<(CoverCandidate, CoverFinder.Picture)>();
			foreach (CoverCandidate c in a.Found.Take(3))
			{
				(byte[], CoverFinder.Picture)? tuple = await finder.PictureAsync(c.ArtworkUrl, cancel);
				if (tuple.HasValue)
				{
					pictures.Add((c, tuple.GetValueOrDefault().Item2));
				}
			}
			if (pictures.Count > 0)
			{
				row.Tops[a.Source] = pictures;
			}
		}
		List<CoverSource> list = CheckSources.Where(row.Tops.ContainsKey).ToList();
		(CoverCandidate, CoverFinder.Picture)? tuple2 = null;
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			for (int num3 = num2 + 1; num3 < list.Count; num3++)
			{
				CoverSource num4 = list[num2];
				CoverSource coverSource = list[num3];
				CoverSource other = coverSource;
				CoverSource coverSource2 = num4;
				row.Firsts.Add((coverSource2, other, CoverMatch.Difference(row.Tops[coverSource2][0].Picture.Print, row.Tops[other][0].Picture.Print)));
				((CoverCandidate, CoverFinder.Picture), (CoverCandidate, CoverFinder.Picture), double) tuple3 = row.Tops[coverSource2].SelectMany<(CoverCandidate, CoverFinder.Picture), ((CoverCandidate, CoverFinder.Picture), (CoverCandidate, CoverFinder.Picture), double)>(((CoverCandidate Candidate, CoverFinder.Picture Picture) p) => row.Tops[other].Select<(CoverCandidate, CoverFinder.Picture), ((CoverCandidate, CoverFinder.Picture), (CoverCandidate, CoverFinder.Picture), double)>(((CoverCandidate Candidate, CoverFinder.Picture Picture) q) => (p: p, q: q, d: CoverMatch.Difference(p.Picture.Print, q.Picture.Print)))).MinBy<((CoverCandidate, CoverFinder.Picture), (CoverCandidate, CoverFinder.Picture), double), double>((((CoverCandidate Candidate, CoverFinder.Picture Picture) p, (CoverCandidate Candidate, CoverFinder.Picture Picture) q, double d) t) => t.d);
				row.Shared.Add((coverSource2, other, tuple3.Item3));
				if (tuple3.Item3 < row.Closest)
				{
					row.Closest = tuple3.Item3;
					tuple2 = tuple3.Item1;
				}
			}
		}
		if (!tuple2.HasValue)
		{
			return;
		}
		(CoverCandidate Candidate, CoverFinder.Picture Picture) reference = tuple2.GetValueOrDefault();
		if (row.Closest > 0.06)
		{
			return;
		}
		row.Reference = reference;
		row.Flatness = CoverMatch.Flatness(reference.Picture.Print);
		bool plain = CoverMatch.Plain(reference.Picture.Print);
		List<CoverCandidate> list2 = row.Tops.SelectMany((KeyValuePair<CoverSource, List<(CoverCandidate Candidate, CoverFinder.Picture Picture)>> t) => t.Value)
			.Where(((CoverCandidate Candidate, CoverFinder.Picture Picture) p) => (!plain || CoverMatch.Agree(song.Artist, song.Title, song.Album, p.Candidate).Strong) && CoverMatch.LooksAlike(reference.Picture.Print, p.Picture.Print, Limit(p.Candidate)))
			.Select(((CoverCandidate Candidate, CoverFinder.Picture Picture) p) => p.Candidate).OrderBy(CoverMatch.Compilation).ThenByDescending((CoverCandidate coverCandidate) => coverCandidate.BigSide).ToList();
		(byte[] Bytes, CoverFinder.Picture Picture) big = default((byte[] Bytes, CoverFinder.Picture Picture));
		foreach (CoverCandidate c in list2)
		{
			bool flag = c.BigUrl == null;
			if (!flag)
			{
				(byte[], CoverFinder.Picture)? tuple = await finder.PictureAsync(c.BigUrl, cancel);
				int num5;
				if (tuple.HasValue)
				{
					big = tuple.GetValueOrDefault();
					num5 = ((1 == 0) ? 1 : 0);
				}
				else
				{
					num5 = 1;
				}
				flag = (byte)num5 != 0;
			}
			if (flag || !CoverMatch.LooksAlike(reference.Picture.Print, big.Picture.Print, Limit(c)))
			{
				continue;
			}
			int num6 = Math.Max(big.Picture.Width, big.Picture.Height);
			(CoverSource, int, int)? big2 = row.Big;
			if (big2.HasValue)
			{
				(CoverSource, int, int) valueOrDefault = big2.GetValueOrDefault();
				if (num6 <= Math.Max(valueOrDefault.Item2, valueOrDefault.Item3))
				{
					goto IL_08cc;
				}
			}
			row.Big = (c.Source, big.Picture.Width, big.Picture.Height);
			goto IL_08cc;
			IL_08cc:
			if (num6 < 1000)
			{
				big = default((byte[], CoverFinder.Picture));
				continue;
			}
			break;
		}
		List<CoverCandidate> list3 = (from c2 in answers.SelectMany((CoverFinder.SourceAnswer sourceAnswer) => sourceAnswer.Found).Concat(byTitle.Found)
			where CoverMatch.Agree(song.Artist, song.Title, song.Album, c2).Artist == 0
			select c2).DistinctBy((CoverCandidate coverCandidate) => coverCandidate.ArtworkUrl).Take(6).ToList();
		foreach (CoverCandidate c in list3)
		{
			(byte[], CoverFinder.Picture)? tuple = await finder.PictureAsync(c.ArtworkUrl, cancel);
			if (tuple.HasValue)
			{
				(byte[], CoverFinder.Picture) valueOrDefault2 = tuple.GetValueOrDefault();
				row.Others.Add((c, CoverMatch.Difference(reference.Picture.Print, valueOrDefault2.Item2.Print)));
			}
		}
		double Limit(CoverCandidate c2)
		{
			return CoverMatch.Limit(CoverMatch.Agree(song.Artist, song.Title, song.Album, c2));
		}
	}

	private static string CheckReport(List<CheckRow> rows, string store, TimeSpan took)
	{
		CultureInfo inv = CultureInfo.InvariantCulture;
		List<CheckRow> list = rows.Where((CheckRow r) => r.Confirmed).ToList();
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# Cover check");
		stringBuilder.AppendLine();
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(77, 4, stringBuilder2);
		handler.AppendLiteral("`Melora.exe --cover-check` on ");
		handler.AppendFormatted(DateTime.Now, "dd.MM.yyyy HH:mm");
		handler.AppendLiteral(", ");
		handler.AppendFormatted(rows.Count);
		handler.AppendLiteral(" songs, Apple storefront `");
		handler.AppendFormatted(store);
		handler.AppendLiteral("` (and `us`), ");
		handler.AppendFormatted(took.TotalMinutes, "0");
		handler.AppendLiteral(" min.");
		stringBuilder3.AppendLine(ref handler);
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("The player's thumbnail isn't here. **Confirmed**: two sources' covers, of each one's first three by name, look alike");
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder4 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(95, 1, stringBuilder2);
		handler.AppendLiteral("(≤ ");
		handler.AppendFormatted(N(0.06));
		handler.AppendLiteral(") — the stand-in for the finder's picture check; that cover then stands in for the player's.");
		stringBuilder4.AppendLine(ref handler);
		stringBuilder.AppendLine("**Big**: the biggest big copy of a candidate that looks like it (the finder's own limit), checked against it again.");
		stringBuilder.AppendLine("**Put forward by names** (further down) has no picture check: an upper bound, not a result.");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Confirmed");
		stringBuilder.AppendLine();
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder5 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(84, 2, stringBuilder2);
		handler.AppendLiteral("| group | songs | confirmed | of them ≤ ");
		handler.AppendFormatted(N(0.02));
		handler.AppendLiteral(" (the same file) | confirmed and big ≥ ");
		handler.AppendFormatted(1000);
		handler.AppendLiteral(" px |");
		stringBuilder5.AppendLine(ref handler);
		stringBuilder.AppendLine("|---|---|---|---|---|");
		foreach (IGrouping<string, CheckRow> item in (from r in rows
			group r by r.Song.Group).Append((from _ in rows
			group _ by "all").First()))
		{
			int num = item.Count();
			int num2 = item.Count((CheckRow r) => r.Confirmed);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder6 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(22, 7, stringBuilder2);
			handler.AppendLiteral("| ");
			handler.AppendFormatted(item.Key);
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(num);
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(num2);
			handler.AppendLiteral(" (");
			handler.AppendFormatted(Pct(num2, num));
			handler.AppendLiteral(") | ");
			handler.AppendFormatted(item.Count((CheckRow r) => r.Confirmed && r.Closest <= 0.02));
			handler.AppendLiteral(" ");
			handler.AppendLiteral("| ");
			handler.AppendFormatted(item.Count((CheckRow r) => r.Confirmed && r.BigEnough));
			handler.AppendLiteral(" (");
			handler.AppendFormatted(Pct(item.Count((CheckRow r) => r.Confirmed && r.BigEnough), num));
			handler.AppendLiteral(") |");
			stringBuilder6.AppendLine(ref handler);
		}
		int num3 = rows.Count((CheckRow r) => r.Tops.Count >= 2);
		stringBuilder.AppendLine();
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder7 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(58, 4, stringBuilder2);
		handler.AppendLiteral("Found by two sources or more: ");
		handler.AppendFormatted(num3);
		handler.AppendLiteral(" of ");
		handler.AppendFormatted(rows.Count);
		handler.AppendLiteral("; of them confirmed ");
		handler.AppendFormatted(list.Count);
		handler.AppendLiteral(" (");
		handler.AppendFormatted(Pct(list.Count, num3));
		handler.AppendLiteral(").");
		stringBuilder7.AppendLine(ref handler);
		int num4 = rows.Sum((CheckRow r) => r.Silent.Count);
		if (num4 > 0)
		{
			stringBuilder.AppendLine($"Asks that got no answer (error, limit, timeout): {num4} — " + string.Join(", ", CheckSources.Select((CoverSource s) => $"{s} {rows.Count((CheckRow r) => r.Silent.Contains(s))}")));
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Plain covers");
		stringBuilder.AppendLine();
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder8 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(104, 1, stringBuilder2);
		handler.AppendLiteral("How far each confirmed cover is from a plain field of its colour (CoverMatch.Flatness). Up to ");
		handler.AppendFormatted(N(0.18));
		handler.AppendLiteral(" it counts");
		stringBuilder8.AppendLine(ref handler);
		stringBuilder.AppendLine("as plain: only candidates whose names agree are looked at. The last column: how many would pass were the same file");
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder9 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(23, 1, stringBuilder2);
		handler.AppendLiteral("(≤ ");
		handler.AppendFormatted(N(0.02));
		handler.AppendLiteral(") asked of them too.");
		stringBuilder9.AppendLine(ref handler);
		stringBuilder.AppendLine();
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder10 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(38, 1, stringBuilder2);
		handler.AppendLiteral("| flatness | covers | two sources ≤ ");
		handler.AppendFormatted(N(0.02));
		handler.AppendLiteral(" |");
		stringBuilder10.AppendLine(ref handler);
		stringBuilder.AppendLine("|---|---|---|");
		(double, double)[] array = new(double, double)[5]
		{
			(0.0, 0.06),
			(0.06, 0.12),
			(0.12, 0.18),
			(0.18, 0.25),
			(0.25, 1.01)
		};
		for (int num5 = 0; num5 < array.Length; num5++)
		{
			(double, double) tuple = array[num5];
			double from = tuple.Item1;
			double to = tuple.Item2;
			List<CheckRow> list2 = list.Where((CheckRow r) => r.Flatness >= from && r.Flatness < to).ToList();
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder11 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 4, stringBuilder2);
			handler.AppendLiteral("| ");
			handler.AppendFormatted(N(from));
			handler.AppendLiteral("–");
			handler.AppendFormatted(N(Math.Min(to, 1.0)));
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(list2.Count);
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(list2.Count((CheckRow r) => r.Closest <= 0.02));
			handler.AppendLiteral(" |");
			stringBuilder11.AppendLine(ref handler);
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Other artists' songs of the title");
		stringBuilder.AppendLine();
		List<(CheckRow Row, CoverCandidate Candidate, double Difference)> list3 = list.SelectMany((CheckRow r) => r.Others.Select(((CoverCandidate Candidate, double Difference) o) => (Row: r, Candidate: o.Candidate, Difference: o.Difference))).ToList();
		int value = list3.Count<(CheckRow, CoverCandidate, double)>(((CheckRow Row, CoverCandidate Candidate, double Difference) o) => o.Difference <= 0.06);
		int value2 = list3.Count<(CheckRow, CoverCandidate, double)>(((CheckRow Row, CoverCandidate Candidate, double Difference) o) => o.Difference <= 0.02);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder12 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(104, 1, stringBuilder2);
		handler.AppendFormatted(list3.Count);
		handler.AppendLiteral(" small covers of other artists' songs of the title (the sources' answers and Deezer by the title alone),");
		stringBuilder12.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder13 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(77, 4, stringBuilder2);
		handler.AppendLiteral("against the confirmed cover: ");
		handler.AppendFormatted(value);
		handler.AppendLiteral(" within ");
		handler.AppendFormatted(N(0.06));
		handler.AppendLiteral(" (the first version took them), ");
		handler.AppendFormatted(value2);
		handler.AppendLiteral(" within ");
		handler.AppendFormatted(N(0.02));
		stringBuilder13.AppendLine(ref handler);
		stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder14 = stringBuilder2;
		handler = new StringBuilder.AppendInterpolatedStringHandler(73, 1, stringBuilder2);
		handler.AppendLiteral("(taken now, unless the cover is plain). Those within ");
		handler.AppendFormatted(N(0.06));
		handler.AppendLiteral(", to look at by eye:");
		stringBuilder14.AppendLine(ref handler);
		foreach (var item2 in from o in list3
			where o.Difference <= 0.06
			orderby o.Difference
			select o)
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder15 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(27, 8, stringBuilder2);
			handler.AppendLiteral("- ");
			handler.AppendFormatted(item2.Item1.Song.Artist);
			handler.AppendLiteral(" — ");
			handler.AppendFormatted(item2.Item1.Song.Title);
			handler.AppendLiteral(": ");
			handler.AppendFormatted(item2.Item2.Artist);
			handler.AppendLiteral(" — ");
			handler.AppendFormatted(item2.Item2.Title);
			handler.AppendLiteral(" (");
			handler.AppendFormatted(item2.Item2.Album);
			handler.AppendLiteral(", ");
			handler.AppendFormatted(item2.Item2.Source);
			handler.AppendLiteral(") ");
			handler.AppendFormatted(item2.Item3.ToString("0.000", inv));
			handler.AppendLiteral(", flatness ");
			handler.AppendFormatted(item2.Item1.Flatness.ToString("0.000", inv));
			stringBuilder15.AppendLine(ref handler);
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Put forward by names (no picture check)");
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("| group | songs | Deezer | Apple | MusicBrainz | any |");
		stringBuilder.AppendLine("|---|---|---|---|---|---|");
		foreach (IGrouping<string, CheckRow> g in (from r in rows
			group r by r.Song.Group).Append((from _ in rows
			group _ by "all").First()))
		{
			int n = g.Count();
			stringBuilder.AppendLine($"| {g.Key} | {n} | " + string.Join(" | ", CheckSources.Select((CoverSource s) => Pct(g.Count((CheckRow r) => r.Tops.ContainsKey(s)), n))) + " | " + Pct(g.Count((CheckRow r) => r.Tops.Count > 0), n) + " |");
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Two sources' covers");
		stringBuilder.AppendLine();
		List<(CoverSource A, CoverSource B, double Difference)> source = rows.SelectMany((CheckRow r) => r.Shared).ToList();
		List<(CoverSource A, CoverSource B, double Difference)> source2 = rows.SelectMany((CheckRow r) => r.Firsts).ToList();
		stringBuilder.AppendLine("| sources | first three alike | first ones alike |");
		stringBuilder.AppendLine("|---|---|---|");
		foreach (IGrouping<string, (CoverSource, CoverSource, double)> kind in from p in source
			group p by $"{p.A}/{p.B}")
		{
			List<(CoverSource, CoverSource, double)> list4 = source2.Where<(CoverSource, CoverSource, double)>(((CoverSource A, CoverSource B, double Difference) p) => $"{p.A}/{p.B}" == kind.Key).ToList();
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder16 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(18, 5, stringBuilder2);
			handler.AppendLiteral("| ");
			handler.AppendFormatted(kind.Key);
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(kind.Count<(CoverSource, CoverSource, double)>(((CoverSource A, CoverSource B, double Difference) p) => p.Difference <= 0.06));
			handler.AppendLiteral(" of ");
			handler.AppendFormatted(kind.Count());
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(list4.Count<(CoverSource, CoverSource, double)>(((CoverSource A, CoverSource B, double Difference) p) => p.Difference <= 0.06));
			handler.AppendLiteral(" of ");
			handler.AppendFormatted(list4.Count);
			handler.AppendLiteral(" |");
			stringBuilder16.AppendLine(ref handler);
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("The closest of two sources' first three, per pair of sources:");
		stringBuilder.AppendLine();
		(double, double)[] obj = new(double, double)[7]
		{
			(0.0, 0.02),
			(0.02, 0.04),
			(0.04, 0.06),
			(0.06, 0.08),
			(0.08, 0.12),
			(0.12, 0.2),
			(0.2, 1.01)
		};
		stringBuilder.AppendLine("| difference | Deezer/Apple | with MusicBrainz |");
		stringBuilder.AppendLine("|---|---|---|");
		array = obj;
		for (int num5 = 0; num5 < array.Length; num5++)
		{
			(double, double) tuple = array[num5];
			double from2 = tuple.Item1;
			double to2 = tuple.Item2;
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder17 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(11, 4, stringBuilder2);
			handler.AppendLiteral("| ");
			handler.AppendFormatted(N(from2));
			handler.AppendLiteral("–");
			handler.AppendFormatted(N(Math.Min(to2, 1.0)));
			handler.AppendLiteral(" | ");
			handler.AppendFormatted(source.Count<(CoverSource, CoverSource, double)>(((CoverSource A, CoverSource B, double Difference) p) => In(p) && p.A != CoverSource.MusicBrainz && p.B != CoverSource.MusicBrainz));
			handler.AppendLiteral(" ");
			handler.AppendLiteral("| ");
			handler.AppendFormatted(source.Count<(CoverSource, CoverSource, double)>(((CoverSource A, CoverSource B, double Difference) p) => In(p) && (p.A == CoverSource.MusicBrainz || p.B == CoverSource.MusicBrainz)));
			handler.AppendLiteral(" |");
			stringBuilder17.AppendLine(ref handler);
			bool In((CoverSource A, CoverSource B, double Difference) p)
			{
				if (p.Difference >= from2)
				{
					return p.Difference < to2;
				}
				return false;
			}
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("## Not confirmed");
		stringBuilder.AppendLine();
		foreach (CheckRow item3 in rows.Where((CheckRow r) => !r.Confirmed))
		{
			stringBuilder.AppendLine($"- [{item3.Song.Group}] {item3.Song.Artist} — {item3.Song.Title}: " + ((item3.Tops.Count == 0) ? "no source" : ((item3.Tops.Count == 1) ? $"only {item3.Tops.Keys.First()}" : ("two sources differ (" + item3.Closest.ToString("0.000", inv) + ")"))) + ((item3.Silent.Count > 0) ? ("; no answer from " + string.Join(", ", item3.Silent)) : ""));
		}
		List<CheckRow> list5 = list.Where((CheckRow r) => !r.BigEnough).ToList();
		if (list5.Count > 0)
		{
			stringBuilder.AppendLine();
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder18 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(61, 1, stringBuilder2);
			handler.AppendLiteral("Confirmed, but no big copy of ");
			handler.AppendFormatted(1000);
			handler.AppendLiteral(" px or more that looks like it:");
			stringBuilder18.AppendLine(ref handler);
			foreach (CheckRow item4 in list5)
			{
				string obj2 = $"- [{item4.Song.Group}] {item4.Song.Artist} — {item4.Song.Title}";
				(CoverSource, int, int)? big = item4.Big;
				object obj3;
				if (big.HasValue)
				{
					(CoverSource, int, int) valueOrDefault = big.GetValueOrDefault();
					obj3 = $" ({valueOrDefault.Item2}×{valueOrDefault.Item3} from {valueOrDefault.Item1})";
				}
				else
				{
					obj3 = " (none)";
				}
				stringBuilder.AppendLine(obj2 + (string?)obj3);
			}
		}
		return stringBuilder.ToString();
		string N(double d)
		{
			return d.ToString("0.00", inv);
		}
		string Pct(int num6, int of)
		{
			if (of != 0)
			{
				return (100.0 * (double)num6 / (double)of).ToString("0.0", inv) + " %";
			}
			return "—";
		}
	}

	private static async Task CoverDragPictures(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		Artwork cover = DemoCover.Make(g, fonts);
		(string, bool, float, float, Vector2)[] array = new(string, bool, float, float, Vector2)[2]
		{
			("cover-drag", false, 560f, 340f, new Vector2(400f, 270f)),
			("cover-drag-big", true, 780f, 400f, new Vector2(560f, 320f))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, bool, float, float, Vector2) tuple = array[i];
			string item = tuple.Item1;
			bool item2 = tuple.Item2;
			float item3 = tuple.Item3;
			float item4 = tuple.Item4;
			Vector2 item5 = tuple.Item5;
			IslandState islandState = NewState();
			islandState.Hovered = true;
			islandState.Open = true;
			islandState.CoverLifted = true;
			if (item2)
			{
				islandState.BigStyle = true;
				islandState.Widget = BigWidget.Calendar;
				islandState.CalendarDay = new DateTime(2026, 11, 12);
				islandState.FixedToday = islandState.CalendarDay;
			}
			NotchGeometry geometry = NotchGeometry.For(item3, IslandShapeChoice.Classic);
			IslandView view = null;
			ContainerVisual containerVisual = Scene(g, fonts, item3, item4, geometry, islandState, Track.Demo, cover, 0f, glass: false, delegate(IslandView v)
			{
				view = v;
			});
			Melora.Island.Size size = Melora.Island.Island.Size(geometry.NotchSize, islandState.Mode, islandState.PickerRows, islandState.BigTab);
			Melora.Island.Rect area = view.Hits.First(delegate(Hit hit)
			{
				string name = hit.Name;
				return (name == "cover" || name == "bigcover") ? true : false;
			}).Area;
			double num = (double)(item3 / 2f) - size.Width / 2.0 + area.X + area.Width / 2.0;
			double num2 = geometry.Top + area.Y + area.Height / 2.0;
			double num3 = area.Width;
			int[] array2 = new int[6] { 0, 2, 5, 9, 15, 40 };
			for (int num4 = 0; num4 <= array2[^1]; num4++)
			{
				int num5 = Array.IndexOf(array2, num4);
				if (num5 >= 0)
				{
					SpriteVisual spriteVisual = g.Compositor.CreateSpriteVisual();
					spriteVisual.Size = new Vector2(120f, 120f);
					spriteVisual.CenterPoint = new Vector3(60f, 60f, 0f);
					spriteVisual.Brush = CoverDrag.Picture(g, cover, 2.0);
					float num6 = (float)(num3 / 80.0);
					spriteVisual.Scale = new Vector3(num6, num6, 1f);
					spriteVisual.Offset = new Vector3((float)(num - 60.0), (float)(num2 - 60.0), 0f);
					spriteVisual.Opacity = ((num5 == array2.Length - 1) ? 1f : (0.3f + 0.1f * (float)num5));
					containerVisual.Children.InsertAtTop(spriteVisual);
				}
				(double X, double Y, double Side) tuple2 = CoverLift.Glide(num, num2, num3, item5.X, item5.Y, 80.0, 1.0 / 60.0);
				num = tuple2.X;
				num2 = tuple2.Y;
				num3 = tuple2.Side;
			}
			ShapeVisual shapeVisual = g.Compositor.CreateShapeVisual();
			shapeVisual.Size = new Vector2(item3, item4);
			CompositionEllipseGeometry compositionEllipseGeometry = g.Compositor.CreateEllipseGeometry();
			compositionEllipseGeometry.Center = item5;
			compositionEllipseGeometry.Radius = new Vector2(4f, 4f);
			CompositionSpriteShape compositionSpriteShape = g.Compositor.CreateSpriteShape(compositionEllipseGeometry);
			compositionSpriteShape.StrokeBrush = g.Compositor.CreateColorBrush(Windows.UI.Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			compositionSpriteShape.StrokeThickness = 1.5f;
			shapeVisual.Shapes.Add(compositionSpriteShape);
			containerVisual.Children.InsertAtTop(shapeVisual);
			await Save(g, containerVisual, (int)item3, (int)item4, Path.Combine(folder, item + ".png"));
		}
	}

	public static int Run(string flag, string folder, bool demo = false)
	{
		Directory.CreateDirectory(folder);
		if (flag == "--render-enlarge")
		{
			return EnlargePictures(folder);
		}
		CompositionHost.EnsureDispatcherQueue();
		Compositor compositor = new Compositor();
		Graphics graphics = new Graphics(compositor);
		try
		{
			int result = 0;
			DispatcherQueue forCurrentThread = DispatcherQueue.GetForCurrentThread();
			SynchronizationContext.SetSynchronizationContext(new VisualCapture.QueueContext(forCurrentThread));
			forCurrentThread.TryEnqueue(async delegate
			{
				_ = 16;
				try
				{
					string text = flag;
					switch (text)
					{
					case "--render-notch":
						pictureScale = NotchScale();
						await Notch(graphics, folder, demo);
						break;
					case "--render-glass":
						pictureScale = NotchScale();
						await GlassPictures(graphics, folder);
						break;
					case "--render-type":
						await Type(graphics, folder);
						break;
					case "--render-cover-drag":
						await CoverDragPictures(graphics, folder);
						break;
					case "--render-perf":
						await Perf(graphics, folder);
						break;
					case "--render-jamtest":
						await JamTest(folder);
						break;
					case "--render-smooth":
						await Smooth(graphics, folder);
						break;
					case "--render-tray":
						await TrayIcons(graphics, folder);
						break;
					case "--render-hardware":
						await HardwareProbe(graphics, folder, demo);
						break;
					case "--render-trial-notice":
						await TrialNoticePictures(graphics, folder);
						break;
					case "--render-live":
						await LivePictures(folder);
						break;
					case "--render-lock":
					case "--render-bare-card":
						await LockRender.Run(graphics, flag, folder, demo);
						break;
					case "--render-wallpaper-fx":
						await WallpaperFxRender.Run(graphics, folder);
						break;
					case "--render-desktop-player":
						await PlayerRenders.Run(graphics, folder);
						break;
					case "--render-previews":
						await PreviewRenders.Run(graphics, folder);
						break;
					case "--render-words":
					{
						using (Fonts fonts = new Fonts(graphics.DWrite))
						{
							await LyricsRenders.Words(folder, LyricsRenders.CoverArgument(), fonts);
						}
						break;
					}
					default:
						if (((ReadOnlySpan<string>)SceneRenders.Flags).Contains(text))
						{
							await SceneRenders.Run(graphics, flag, folder, demo);
						}
						else
						{
							await M9(graphics, flag, folder);
						}
						break;
					}
				}
				catch (Exception value)
				{
					Console.Error.WriteLine($"render failed: {value}");
					result = 1;
				}
				Native.PostQuitMessage(0);
			});
			NativeWindow.RunLoop();
			return result;
		}
		finally
		{
			if (graphics != null)
			{
				((IDisposable)graphics).Dispose();
			}
		}
	}

	private static float NotchScale()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int num = Array.IndexOf(commandLineArgs, "--scale");
		if (num < 0 || num + 1 >= commandLineArgs.Length || !float.TryParse(commandLineArgs[num + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !(result >= 1f) || !(result <= 4f))
		{
			return 2f;
		}
		return result;
	}

	private static void HoverOn(IslandView view, string? name)
	{
		if (name != null)
		{
			Hit hit = view.Hits.FirstOrDefault((Hit h) => h.Name == name);
			if ((object)hit != null)
			{
				view.HoverAt(hit.Area.X + hit.Area.Width / 2.0, hit.Area.Y + hit.Area.Height / 2.0);
			}
		}
	}

	private static async Task Notch(Graphics g, string folder, bool demo)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		Track song = (demo ? Track.Demo : null);
		Artwork cover = (demo ? DemoCover.Make(g, fonts) : null);
		Track video = new Track("Chrome", "Attempting to Buy a Wrecked Supercar", "Some Channel", Playing: true, 754.0, 1992.0, "video:demo", "", "", Video: true, "YouTube");
		Artwork still = Still();
		Track item = new Track("TelegramDesktop", "сегодня в 0:36", "Anna", Playing: true, 12.0, 41.0, "tile:telegram", "", "", Video: false, "", Controls: true, null, NotMusic: true);
		(Track, Artwork) voice = (item, await NotMusicTile(folder, "Telegram.TelegramDesktop", "TelegramDesktop"));
		item = video with
		{
			ArtworkKey = "tile:chrome",
			NotMusic = true
		};
		(Track, Artwork) value = (item, await NotMusicTile(folder, "Chrome", "Chrome"));
		Pose[] array = new Pose[47]
		{
			new Pose("telegram-voice", delegate
			{
			}, Video: false, Floating: false, 560f, 220f, Glass: false, null, voice),
			new Pose("telegram-voice-peek", delegate(IslandState s)
			{
				s.Hovered = true;
			}, Video: false, Floating: false, 560f, 220f, Glass: false, null, voice),
			new Pose("telegram-voice-player", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
			}, Video: false, Floating: false, 560f, 220f, Glass: false, null, voice),
			new Pose("youtube-video", delegate
			{
			}, Video: true, Floating: false, 780f, 250f, Glass: false, null, value),
			new Pose("youtube-video-player", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
			}, Video: true, Floating: false, 780f, 250f, Glass: false, null, value),
			new Pose("youtube-video-big", delegate(IslandState s)
			{
				s.BigStyle = true;
				s.Hovered = true;
				s.Open = true;
				s.HasMusic = true;
				s.CalendarDay = new DateTime(2026, 11, 12);
				s.FixedToday = s.CalendarDay;
			}, Video: true, Floating: false, 780f, 250f, Glass: false, null, value),
			new Pose("closed", delegate
			{
			}),
			new Pose("peek", delegate(IslandState s)
			{
				s.Hovered = true;
			}),
			new Pose("idle", delegate(IslandState s)
			{
				s.HasMusic = false;
			}),
			new Pose("idle-peek", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.Hovered = true;
			}, Video: false, Floating: false),
			new Pose("big-idle", delegate(IslandState s)
			{
				s.BigStyle = true;
				s.HasMusic = false;
			}),
			new Pose("player", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
			}),
			new Pose("player-small-vinyl", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.BigVinyl = false;
			}, Video: false, Floating: false),
			new Pose("player-output", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.ShowDevices = true;
				s.Outputs = new global::_003C_003Ez__ReadOnlySingleElementList<OutputDevice>(new OutputDevice("speakers", "Speakers", OutputKind.Speakers));
				s.CurrentOutput = "speakers";
				s.OutputVolume = 0.375;
			}, Video: false, Floating: false),
			new Pose("player-output-none", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.ShowDevices = true;
				s.Outputs = Array.Empty<OutputDevice>();
				s.CurrentOutput = null;
			}, Video: false, Floating: false),
			new Pose("timer-done", delegate(IslandState s)
			{
				s.TimerNotice = TimeSpan.FromMinutes(5L);
			}),
			new Pose("timer-done-3s", delegate(IslandState s)
			{
				s.TimerNotice = TimeSpan.FromSeconds(3L);
			}, Video: false, Floating: true, 560f, 120f),
			new Pose("timer-done-long", delegate(IslandState s)
			{
				s.TimerNotice = new TimeSpan(23, 59, 59);
			}, Video: false, Floating: true, 560f, 120f),
			new Pose("timer-done-idle", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.TimerNotice = TimeSpan.FromSeconds(3L);
			}, Video: false, Floating: true, 560f, 120f),
			new Pose("timer-done-scale-120", delegate(IslandState s)
			{
				s.TimerNotice = TimeSpan.FromSeconds(3L);
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("glass-timer-done", delegate(IslandState s)
			{
				s.TimerNotice = TimeSpan.FromSeconds(3L);
			}, Video: false, Floating: true, 560f, 120f, Glass: true),
			new Pose("glass-timer-done-long-scale-120", delegate(IslandState s)
			{
				s.TimerNotice = new TimeSpan(23, 59, 59);
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 120f, Glass: true),
			new Pose("player-timer-done", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.TimerNotice = TimeSpan.FromSeconds(3L);
			}, Video: false, Floating: false),
			new Pose("video-closed", delegate
			{
			}, Video: true, Floating: false, 780f, 250f),
			new Pose("video-peek", delegate(IslandState s)
			{
				s.Hovered = true;
			}, Video: true, Floating: false, 780f, 250f),
			new Pose("video-player", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
			}, Video: true, Floating: false, 780f, 250f),
			new Pose("video-big", delegate(IslandState s)
			{
				s.BigStyle = true;
				s.Hovered = true;
				s.Open = true;
				s.HasMusic = true;
				s.CalendarDay = new DateTime(2026, 11, 12);
				s.FixedToday = s.CalendarDay;
			}, Video: true, Floating: false, 780f, 250f),
			new Pose("hud-volume-0", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 0.0, muted: true);
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("hud-volume-30", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 0.3);
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("hud-volume-70", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 0.7);
			}, Video: false, Floating: true, 560f, 120f),
			new Pose("hud-volume-100", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 1.0);
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("hud-volume-70-scale-120", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 0.7);
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("glass-hud-volume-70", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 0.7);
			}, Video: false, Floating: false, 560f, 120f, Glass: true),
			new Pose("glass-hud-volume-30-scale-120", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Volume, 0.3);
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 120f, Glass: true),
			new Pose("hud-volume-over-player", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Hud = Level(LevelKind.Volume, 0.55, muted: false, overOpen: true);
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("glass-closed", delegate
			{
			}, Video: false, Floating: false, 560f, 220f, Glass: true),
			new Pose("glass-player", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
			}, Video: false, Floating: false, 560f, 220f, Glass: true),
			new Pose("player-scale-085", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Scale = 0.85;
			}),
			new Pose("player-scale-120", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Scale = 1.2;
			}),
			new Pose("player-hover", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
			}, Video: false, Floating: false, 560f, 220f, Glass: false, "playpause"),
			new Pose("player-hover-next", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 220f, Glass: false, "next"),
			new Pose("glass-player-scale-120", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 240f, Glass: true),
			new Pose("big-hover", delegate(IslandState s)
			{
				s.BigStyle = true;
				s.Hovered = true;
				s.Open = true;
				s.CalendarDay = new DateTime(2026, 11, 12);
				s.FixedToday = s.CalendarDay;
			}, Video: false, Floating: false, 780f, 250f, Glass: false, "playpause"),
			new Pose("locked", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.Lock = LockIndicator.Locked;
			}),
			new Pose("hud-brightness", delegate(IslandState s)
			{
				s.BigStyle = true;
				s.HasMusic = false;
				s.Hud = Level(LevelKind.Brightness, 0.4);
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("hud-brightness-scale-120", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Brightness, 0.8);
				s.Scale = 1.2;
			}, Video: false, Floating: false, 560f, 120f),
			new Pose("glass-hud-brightness", delegate(IslandState s)
			{
				s.Hud = Level(LevelKind.Brightness, 0.8);
			}, Video: false, Floating: false, 560f, 120f, Glass: true)
		};
		Pose[] array2 = array;
		foreach (Pose pose in array2)
		{
			bool[] array3 = ((!pose.Floating) ? new bool[1] : new bool[2] { false, true });
			foreach (bool flag in array3)
			{
				IslandState islandState = NewState();
				pose.Set(islandState);
				IslandShapeChoice shape = (flag ? IslandShapeChoice.Floating : IslandShapeChoice.Classic);
				float width = pose.Width;
				float num3 = (flag ? 240f : pose.Height);
				(Track? Track, Artwork? Art) obj = pose.Playing ?? (pose.Video ? video : song, pose.Video ? still : cover);
				Track item2 = obj.Track;
				Artwork item3 = obj.Art;
				ContainerVisual scene = Scene(g, fonts, width, num3, NotchGeometry.For(width, shape), islandState, item2, item3, flag ? 24 : 0, pose.Glass, delegate(IslandView v)
				{
					HoverOn(v, pose.Hover);
				});
				await Save(g, scene, (int)width, (int)num3, Path.Combine(folder, (flag ? "floating" : "notch") + "-" + pose.Name + ".png"));
			}
		}
		await NotchM9(g, fonts, folder, song, cover);
		await NotchHardware(g, fonts, folder, song, cover);
		await NotchMirror(g, fonts, folder, song, cover);
		await GlassPictures(g, folder);
		Console.WriteLine("not drawn yet (no view yet, or no Windows twin): locked-quiet, unlocking, hud-focus-* (S10), glass-big, big-timer-lens, video-notice, nonotch-*, floating-notch-*");
	}

	private static async Task<Artwork?> NotMusicTile(string folder, string aumid, string app)
	{
		byte[] png = await AppIcons.TileAsync(aumid, app);
		if (png == null)
		{
			Console.WriteLine("no icon for " + aumid + " on this PC: its poses show the placeholder");
			return null;
		}
		await File.WriteAllBytesAsync(Path.Combine(folder, "tile-" + app.ToLowerInvariant() + ".png"), png);
		return await Artwork.DecodeCoverAsync(png, "tile:" + aumid);
	}

	private static LevelHud Level(LevelKind kind, double level, bool muted = false, bool overOpen = false)
	{
		return new LevelHud(kind, level, muted, LevelPanel.Symbol(kind, level, muted), overOpen);
	}

	private static Artwork Still()
	{
		byte[] array = new byte[518400];
		double num = Math.Cos(-Math.PI / 6.0);
		double num2 = 0.0 - Math.Sin(-Math.PI / 6.0);
		double num3 = Math.Min(0.0, num * 480.0) + Math.Min(0.0, num2 * 270.0);
		double num4 = Math.Max(0.0, num * 480.0) + Math.Max(0.0, num2 * 270.0);
		for (int i = 0; i < 270; i++)
		{
			for (int j = 0; j < 480; j++)
			{
				double num5 = ((double)j * num + (double)i * num2 - num3) / (num4 - num3);
				int num6 = (i * 480 + j) * 4;
				array[num6 + 2] = (byte)((0.85 + -0.7 * num5) * 255.0);
				array[num6 + 1] = (byte)((0.3 + -0.09999999999999998 * num5) * 255.0);
				array[num6] = (byte)((0.2 + 0.3 * num5) * 255.0);
				array[num6 + 3] = byte.MaxValue;
			}
		}
		Windows.UI.Color color = Artwork.FromHsv(0.0, 0.0, 0.5);
		return new Artwork
		{
			Key = "video:demo",
			Width = 480,
			Height = 270,
			Pixels = array,
			Average = color,
			Tint = Artwork.Lighten(color, 0.45)
		};
	}

	private static ContainerVisual Scene(Graphics g, Fonts fonts, float w, float h, NotchGeometry geometry, IslandState state, Track? track, Artwork? art, float bar, bool glass = false, Action<IslandView>? made = null, double tint = 0.3, bool lens = false, CompositionBrush? back = null)
	{
		Compositor c = g.Compositor;
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(w, h);
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = containerVisual.Size;
		CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
		compositionLinearGradientBrush.StartPoint = new Vector2(0f, 0f);
		compositionLinearGradientBrush.EndPoint = new Vector2(0f, 1f);
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Rgb(0.32, 0.36, ((object)track != null && track.Video) ? 0.4 : 0.3)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Rgb(0.22, 0.2, 0.18)));
		spriteVisual.Brush = back ?? compositionLinearGradientBrush;
		containerVisual.Children.InsertAtTop(spriteVisual);
		if (bar > 0f)
		{
			SpriteVisual spriteVisual2 = c.CreateSpriteVisual();
			spriteVisual2.Size = new Vector2(w, bar);
			spriteVisual2.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(45.9), byte.MaxValue, byte.MaxValue, byte.MaxValue));
			containerVisual.Children.InsertAtTop(spriteVisual2);
		}
		IslandMode mode = state.Mode;
		IslandVisual islandVisual = new IslandVisual(c, w, h, geometry, mode, pictureScale);
		if (glass)
		{
			islandVisual.SetLook(glass: true, tint);
		}
		if (glass && lens)
		{
			islandVisual.SetLens(() => c.CreateBackdropBrush());
		}
		Painter paint = new Painter(g, fonts)
		{
			Scale = pictureScale
		};
		double position = track?.Position ?? 0.0;
		IslandView islandView = new IslandView(islandVisual, paint, geometry, state, () => 0.0)
		{
			Glass = glass,
			PositionAt = (double _) => position,
			Still = true,
			LeyPicture = LeyStill
		};
		islandView.SetArtwork(art, animated: false);
		if ((object)track != null && track.Video)
		{
			AppIcons.Icon icon = AppIcons.ForBrowser(track.App, 64);
			if ((object)icon != null)
			{
				islandView.SetAppIcon(new Artwork
				{
					Key = "icon",
					Width = icon.Size,
					Height = icon.Size,
					Pixels = icon.Pixels
				});
			}
		}
		islandView.SetTrack(track);
		islandVisual.Set(islandView.Targets(mode, Melora.Island.Island.Size(geometry.NotchSize, mode, state.PickerRows, state.BigTab, state.Bare, state.Scale, islandView.CaptionRow())));
		islandView.ModeChanged(mode, animated: false);
		containerVisual.Children.InsertAtTop(islandVisual.Root);
		made?.Invoke(islandView);
		return containerVisual;
	}

	private static async Task Type(Graphics g, string folder)
	{
		Fonts fonts = new Fonts(g.DWrite);
		try
		{
			Console.WriteLine("families: " + string.Join(", ", fonts.Families));
			(string text, float size, Weight weight, FontDesign design)[] lines = new(string, float, Weight, FontDesign)[8]
			{
				("Golden Hour — Nova Lane  ·  0:74 / 3:34", 12f, Weight.Semibold, FontDesign.Default),
				("Nova Lane (.default 10.5 regular)", 10.5f, Weight.Regular, FontDesign.Default),
				("10:09  Thursday 12 November (.default 27.8 / 138)", 27.8f, Weight.Semibold, FontDesign.Default),
				("Rounded: Your Week in Music", 16f, Weight.Bold, FontDesign.Rounded),
				("Serif: Golden Hour", 20f, Weight.Regular, FontDesign.Serif),
				("Mono: 64 wpm  0123456789", 14f, Weight.Medium, FontDesign.Monospaced),
				("COMPRESSED: NOVA LANE (Inter Tight)", 22f, Weight.Bold, FontDesign.Compressed),
				("COMPRESSED: NOVA LANE (Barlow Condensed)", 22f, Weight.Bold, FontDesign.CompressedAlt)
			};
			CompositionDrawingSurface surface = g.Surface(new Vector2(1440f, 920f), delegate(ID2D1DeviceContext ctx)
			{
				ctx.Transform = Matrix3x2.CreateScale(2f) * ctx.Transform;
				using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f));
				float num = 16f;
				(string, float, Weight, FontDesign)[] array = lines;
				for (int i = 0; i < array.Length; i++)
				{
					var (text, size, weight, design) = array[i];
					using IDWriteTextFormat format = fonts.Format(size, weight, design);
					using IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, format);
					ctx.DrawTextLayout(new Vector2(16f, num), iDWriteTextLayout, defaultForegroundBrush);
					num += iDWriteTextLayout.Metrics.Height + 8f;
				}
				float num2 = 16f;
				num += 8f;
				foreach (string name in Icons.Names)
				{
					Glyph value = Icons.For(name).Value;
					using IDWriteTextFormat format2 = fonts.IconFormat(20f, value.Filled);
					using IDWriteTextLayout textLayout = fonts.Layout(value.Text, format2);
					ctx.DrawTextLayout(new Vector2(num2, num), textLayout, defaultForegroundBrush);
					num2 += 28f;
					if (num2 > 690f)
					{
						num2 = 16f;
						num += 28f;
					}
				}
			});
			Compositor compositor = g.Compositor;
			ContainerVisual containerVisual = compositor.CreateContainerVisual();
			containerVisual.Size = new Vector2(720f, 460f);
			SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
			spriteVisual.Size = containerVisual.Size;
			spriteVisual.Brush = compositor.CreateColorBrush(Rgb(0.1, 0.1, 0.11));
			containerVisual.Children.InsertAtTop(spriteVisual);
			SpriteVisual spriteVisual2 = compositor.CreateSpriteVisual();
			spriteVisual2.Size = new Vector2(720f, 460f);
			spriteVisual2.Brush = compositor.CreateSurfaceBrush(surface);
			containerVisual.Children.InsertAtTop(spriteVisual2);
			await Save(g, containerVisual, 720, 460, Path.Combine(folder, "type.png"));
		}
		finally
		{
			if (fonts != null)
			{
				((IDisposable)fonts).Dispose();
			}
		}
	}

	private static async Task Save(Graphics g, ContainerVisual scene, int w, int h, string path)
	{
		float num = pictureScale;
		int num2 = (int)Math.Ceiling((float)w * num);
		int num3 = (int)Math.Ceiling((float)h * num);
		ContainerVisual containerVisual = g.Compositor.CreateContainerVisual();
		containerVisual.Size = new Vector2(num2, num3);
		scene.Scale = new Vector3(num, num, 1f);
		containerVisual.Children.InsertAtTop(scene);
		await VisualCapture.SavePngAsync(g, containerVisual, num2, num3, path);
		Console.WriteLine("wrote " + path);
	}

	private static Windows.UI.Color Rgb(double r, double g, double b)
	{
		return Windows.UI.Color.FromArgb(byte.MaxValue, (byte)Math.Round(r * 255.0), (byte)Math.Round(g * 255.0), (byte)Math.Round(b * 255.0));
	}

	private static int EnlargePictures(string folder)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int at = Array.IndexOf(commandLineArgs, "--render-enlarge");
		bool cpu = ((ReadOnlySpan<string>)commandLineArgs).Contains("--cpu");
		bool helper = ((ReadOnlySpan<string>)commandLineArgs).Contains("--helper");
		int piece = 200;
		int pi = Array.IndexOf(commandLineArgs, "--piece");
		if (pi >= 0 && pi + 1 < commandLineArgs.Length && int.TryParse(commandLineArgs[pi + 1], out var result))
		{
			piece = result;
		}
		List<string> covers = commandLineArgs.Skip(at + 2).Where((string a, int i) => !a.StartsWith("--", StringComparison.Ordinal) && (pi < 0 || at + 2 + i != pi + 1)).ToList();
		if (covers.Count == 0)
		{
			Console.Error.WriteLine("usage: Melora.exe --render-enlarge <folder> <cover> [<cover> …] [--cpu | --helper] [--piece <px>]");
			return 2;
		}
		return Task.Run(() => Enlarge(folder, covers, cpu, helper, piece)).GetAwaiter().GetResult();
	}

	private static async Task<int> Enlarge(string folder, List<string> covers, bool cpu, bool helper, int piece)
	{
		List<string> lines = new List<string>();
		GC.Collect();
		Say($"{(helper ? "helper process" : (cpu ? "CPU" : "GPU"))}, pieces of {piece} px; before: {Memory()}");
		using (CoverEnlarger enlarger = new CoverEnlarger(null, !cpu)
		{
			Piece = piece
		})
		{
			int failed = 0;
			foreach (string path in covers)
			{
				byte[] bytes = await File.ReadAllBytesAsync(path);
				string name = Path.GetFileNameWithoutExtension(path);
				byte[] x4 = null;
				for (int run = 0; run < 2; run++)
				{
					Stopwatch watch = Stopwatch.StartNew();
					byte[] array = ((!helper) ? (await enlarger.EnlargeAsync(bytes)) : (await CoverEnlarger.EnlargeInHelperAsync(bytes, CancellationToken.None)));
					x4 = array;
					Say($"{name}: {((x4 == null) ? "nothing" : $"{x4.Length >> 10} KB")} in {watch.ElapsedMilliseconds} ms{(helper ? "" : (" — " + enlarger.LastRun))}");
				}
				if (x4 == null)
				{
					failed++;
					continue;
				}
				string suffix = (helper ? "-helper" : (cpu ? "-cpu" : ""));
				await File.WriteAllBytesAsync(Path.Combine(folder, name + "-x4" + suffix + ".jpg"), x4);
				string path2 = Path.Combine(folder, name + "-side" + suffix + ".png");
				await File.WriteAllBytesAsync(path2, await SideBySide(bytes, x4));
			}
			Say("with the model loaded: " + Memory());
			enlarger.Release();
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
			Say("after it's let go: " + Memory());
			await File.AppendAllLinesAsync(Path.Combine(folder, "enlarge.txt"), lines);
			return (failed != 0) ? 1 : 0;
		}
		static string Memory()
		{
			using Process process = Process.GetCurrentProcess();
			return $"private {process.PrivateMemorySize64 >> 20} MB, working set {process.WorkingSet64 >> 20} MB, peak {process.PeakWorkingSet64 >> 20} MB";
		}
		void Say(string line)
		{
			Console.WriteLine(line);
			lines.Add(line);
		}
	}

	private static async Task<byte[]> SideBySide(byte[] small, byte[] x4)
	{
		(byte[], int, int) tuple = await Pixels(x4, null, null);
		byte[] big = tuple.Item1;
		int w = tuple.Item2;
		int h = tuple.Item3;
		byte[] item = (await Pixels(small, (uint)w, (uint)h)).Item1;
		byte[] array = new byte[w * 2 * h * 4];
		for (int i = 0; i < h; i++)
		{
			System.Buffer.BlockCopy(item, i * w * 4, array, i * w * 8, w * 4);
			System.Buffer.BlockCopy(big, i * w * 4, array, i * w * 8 + w * 4, w * 4);
		}
		return await CoverEnlarger.Encode(array, w * 2, h, BitmapEncoder.PngEncoderId);
	}

	private static async Task<(byte[] Pixels, int W, int H)> Pixels(byte[] bytes, uint? w, uint? h)
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		await stream.WriteAsync(bytes.AsBuffer());
		stream.Seek(0uL);
		BitmapDecoder bitmapDecoder = await BitmapDecoder.CreateAsync(stream);
		BitmapTransform transform = new BitmapTransform
		{
			ScaledWidth = (w ?? bitmapDecoder.OrientedPixelWidth),
			ScaledHeight = (h ?? bitmapDecoder.OrientedPixelHeight),
			InterpolationMode = Windows.Graphics.Imaging.BitmapInterpolationMode.Cubic
		};
		return (Pixels: (await bitmapDecoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb)).DetachPixelData(), W: (int)transform.ScaledWidth, H: (int)transform.ScaledHeight);
	}

	private static async Task GlassPictures(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		Artwork cover = DemoCover.Make(g, fonts);
		(string, double, bool)[] array = new(string, double, bool)[6]
		{
			("clear", 0.0, true),
			("half", 0.5, true),
			("dark", 1.0, true),
			("default", 0.3, true),
			("clear-nolens", 0.0, false),
			("default-nolens", 0.3, false)
		};
		(string name, double tint, bool lens)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(string, double, bool) tuple = array2[i];
			string name = tuple.Item1;
			double tint = tuple.Item2;
			bool lens = tuple.Item3;
			bool[] array3 = new bool[2] { false, true };
			foreach (bool flag in array3)
			{
				IslandState islandState = NewState();
				islandState.Hovered = true;
				islandState.Open = true;
				IslandShapeChoice shape = (flag ? IslandShapeChoice.Floating : IslandShapeChoice.Classic);
				ContainerVisual scene = Scene(g, fonts, 560f, 240f, NotchGeometry.For(560.0, shape), islandState, Track.Demo, cover, 0f, glass: true, null, tint, lens, Stripes(g, 560f, 240f));
				await Save(g, scene, 560, 240, Path.Combine(folder, (flag ? "floating" : "notch") + "-glass-lens-" + name + ".png"));
			}
		}
	}

	private static CompositionSurfaceBrush Stripes(Graphics g, float w, float h)
	{
		float s = pictureScale;
		CompositionDrawingSurface surface = g.Surface(new Vector2(w * s, h * s), delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateScale(s) * ctx.Transform;
			ctx.Clear(new Color4(0.93f, 0.9f, 0.84f));
			using ID2D1SolidColorBrush iD2D1SolidColorBrush = ctx.CreateSolidColorBrush(new Color4(0.16f, 0.32f, 0.62f));
			using ID2D1SolidColorBrush iD2D1SolidColorBrush2 = ctx.CreateSolidColorBrush(new Color4(0.9f, 0.45f, 0.18f));
			Vector2 point = new Vector2(w * 0.35f, (0f - h) * 1.6f);
			for (int i = 0; i < 60; i++)
			{
				float num = h * 1.45f + (float)(i * 9);
				ctx.DrawEllipse(new Ellipse(in point, num * 1.25f, num), (i % 3 == 0) ? iD2D1SolidColorBrush2 : iD2D1SolidColorBrush, (i % 3 == 0) ? 3.5f : 2f);
			}
		});
		CompositionSurfaceBrush compositionSurfaceBrush = g.Compositor.CreateSurfaceBrush(surface);
		compositionSurfaceBrush.Stretch = CompositionStretch.Fill;
		return compositionSurfaceBrush;
	}

	private static async Task NotchHardware(Graphics g, Fonts fonts, string folder, Track? song, Artwork? cover)
	{
		HardwareSnapshot vm = DemoHardware with
		{
			Gpu = null,
			GpuTemperature = null
		};
		(string, Action<IslandState>, Action<IslandView>, bool)[] array = new(string, Action<IslandState>, Action<IslandView>, bool)[12]
		{
			("big-hw-waiting", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Cpu, null);
			}, null, false),
			("big-hw-cpu", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Cpu, DemoHardware);
			}, Sampled, false),
			("big-hw-gpu", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Gpu, DemoHardware);
			}, Sampled, false),
			("big-hw-ram", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Ram, DemoHardware);
			}, Sampled, false),
			("big-hw-disk", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Disk, DemoHardware);
			}, Sampled, false),
			("big-hw-network", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Network, DemoHardware);
			}, Sampled, false),
			("big-hw-cpu-glass", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Cpu, DemoHardware);
			}, Sampled, true),
			("big-hw-network-glass", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Network, DemoHardware);
			}, Sampled, true),
			("big-hw-vm", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Gpu, vm);
			}, Sampled, false),
			("big-hw-flip-60", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Cpu, DemoHardware);
			}, delegate(IslandView v)
			{
				Turned(v, 60.0);
			}, false),
			("big-hw-flip-120", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Cpu, DemoHardware);
			}, delegate(IslandView v)
			{
				Turned(v, 120.0);
			}, false),
			("big-hw-flip-120-glass", delegate(IslandState s)
			{
				Hw(s, HardwareReadout.Cpu, DemoHardware);
			}, delegate(IslandView v)
			{
				Turned(v, 120.0);
			}, true)
		};
		(string name, Action<IslandState> set, Action<IslandView>? made, bool glass)[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			(string name, Action<IslandState> set, Action<IslandView>? made, bool glass) tuple = array2[num];
			string item = tuple.name;
			Action<IslandState> item2 = tuple.set;
			Action<IslandView> item3 = tuple.made;
			bool item4 = tuple.glass;
			IslandState islandState = NewState();
			item2(islandState);
			IslandState islandState2 = islandState;
			if (islandState2.Timer == null)
			{
				islandState2.Timer = new IslandTimer(() => DateTimeOffset.Now);
			}
			ContainerVisual scene = Scene(g, fonts, 780f, 250f, NotchGeometry.For(780.0, IslandShapeChoice.Classic), islandState, song, cover, 0f, item4, item3);
			await Save(g, scene, 780, 250, Path.Combine(folder, "notch-" + item + ".png"));
		}
		static void Hw(IslandState s, HardwareReadout readout, HardwareSnapshot? snapshot)
		{
			s.BigStyle = true;
			s.Hovered = true;
			s.Open = true;
			s.Widget = BigWidget.Calendar;
			s.CalendarDay = new DateTime(2026, 11, 12);
			s.FixedToday = s.CalendarDay;
			s.Face = CircleFace.Hardware;
			s.Readout = readout;
			s.Hardware = snapshot;
		}
		static void Sampled(IslandView v)
		{
			v.CircleSample();
		}
		static void Turned(IslandView v, double angle)
		{
			v.HoldTurn(CircleFace.Mirror, angle);
			v.RebuildLayer();
			v.CircleSample();
		}
	}

	private static async Task HardwareProbe(Graphics g, string folder, bool demo)
	{
		using (Fonts fonts = new Fonts(g.DWrite))
		{
			List<(double At, HardwareSnapshot S, SampleCost Cost)> samples = new List<(double, HardwareSnapshot, SampleCost)>();
			TaskCompletionSource done = new TaskCompletionSource();
			Stopwatch clock = Stopwatch.StartNew();
			(double At, TimeSpan Cpu) steady = default((double, TimeSpan));
			(double At, TimeSpan Cpu) end = default((double, TimeSpan));
			using HardwareSampler sampler = new HardwareSampler();
			sampler.Start(delegate(HardwareSnapshot s, SampleCost cost)
			{
				lock (samples)
				{
					samples.Add((clock.Elapsed.TotalSeconds, s, cost));
					int count = samples.Count;
					if (count == 3)
					{
						steady = (At: clock.Elapsed.TotalSeconds, Cpu: Process.GetCurrentProcess().TotalProcessorTime);
					}
					else if (count == 20)
					{
						end = (At: clock.Elapsed.TotalSeconds, Cpu: Process.GetCurrentProcess().TotalProcessorTime);
					}
					if (samples.Count >= 20)
					{
						done.TrySetResult();
					}
				}
			});
			await Task.WhenAny(done.Task, Task.Delay(40000));
			sampler.Stop();
			double num = end.At - steady.At;
			double totalSeconds = (end.Cpu - steady.Cpu).TotalSeconds;
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			List<string> list = new List<string> { "t s\tCPU %\tGPU %\tGPU °C\tRAM %\tRAM used/total GB\tDisk %\tdown B/s\tup B/s\tsample ms\tsample Mcycles\tGPU instances" };
			HardwareSnapshot last = null;
			lock (samples)
			{
				foreach (var item4 in samples)
				{
					double item = item4.At;
					HardwareSnapshot item2 = item4.S;
					SampleCost item3 = item4.Cost;
					InlineArray12<string> buffer = default(InlineArray12<string>);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 0) = item.ToString("0.00", invariantCulture);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 1) = N(item2.Cpu);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 2) = N(item2.Gpu);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 3) = N(item2.GpuTemperature);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 4) = N(item2.Ram);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 5) = HardwareUnits.Gigabytes(item2.RamUsed, invariantCulture) + "/" + HardwareUnits.Gigabytes(item2.RamTotal, invariantCulture);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 6) = N(item2.Disk);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 7) = N(item2.Down);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 8) = N(item2.Up);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 9) = item3.WallMs.ToString("0.00", invariantCulture);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 10) = item3.Mcycles.ToString("0.0", invariantCulture);
					global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray12<string>, string>(ref buffer, 11) = item3.GpuInstances.ToString(invariantCulture);
					list.Add(string.Join('\t', global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray12<string>, string>(in buffer, 12)));
					last = item2;
				}
			}
			if (num > 0.0)
			{
				IFormatProvider formatProvider = invariantCulture;
				IFormatProvider provider = formatProvider;
				DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(112, 8, formatProvider);
				handler.AppendLiteral("process CPU from sample ");
				handler.AppendFormatted(3);
				handler.AppendLiteral(" to ");
				handler.AppendFormatted(20);
				handler.AppendLiteral(" (");
				handler.AppendFormatted(num, "0.0");
				handler.AppendLiteral(" s): ");
				handler.AppendFormatted(totalSeconds * 1000.0, "0");
				handler.AppendLiteral(" ms = ");
				handler.AppendFormatted(totalSeconds * 1000.0 / num, "0.0");
				handler.AppendLiteral(" ms a second = ");
				handler.AppendFormatted(100.0 * totalSeconds / num, "0.00");
				handler.AppendLiteral(" % of one logical CPU, ");
				handler.AppendFormatted(100.0 * totalSeconds / num / (double)Environment.ProcessorCount, "0.000");
				handler.AppendLiteral(" % of the machine (");
				handler.AppendFormatted(Environment.ProcessorCount);
				handler.AppendLiteral(" logical CPUs)");
				list.Add(string.Create(provider, ref handler));
			}
			List<NetRow> list2 = HardwareSampler.NetRows();
			HashSet<ulong> hashSet = (from r in NetInterfaces.Counted(list2)
				select r.Luid).ToHashSet();
			list.Add("interfaces (LUID, type, up, hardware, filter, in bytes, out bytes, counted):");
			foreach (NetRow item5 in list2.Where((NetRow r) => r.Up))
			{
				IFormatProvider formatProvider = invariantCulture;
				IFormatProvider provider2 = formatProvider;
				DefaultInterpolatedStringHandler handler2 = new DefaultInterpolatedStringHandler(11, 8, formatProvider);
				handler2.AppendLiteral("  0x");
				handler2.AppendFormatted(item5.Luid, "X16");
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(item5.Type);
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(item5.Up);
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(item5.Hardware);
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(item5.Filter);
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(item5.In);
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(item5.Out);
				handler2.AppendLiteral("\t");
				handler2.AppendFormatted(hashSet.Contains(item5.Luid));
				list.Add(string.Create(provider2, ref handler2));
			}
			string file = Path.Combine(folder, "hardware-samples.txt");
			await File.WriteAllLinesAsync(file, list);
			Console.WriteLine("wrote " + file);
			await NotchHardware(g, fonts, folder, demo ? Track.Demo : null, demo ? DemoCover.Make(g, fonts) : null);
			if (last == null)
			{
				return;
			}
			foreach (HardwareReadout item6 in Enum.GetValues<HardwareReadout>().Where(last.Has))
			{
				IslandState islandState = NewState();
				islandState.BigStyle = true;
				islandState.Hovered = true;
				islandState.Open = true;
				islandState.Face = CircleFace.Hardware;
				islandState.Readout = item6;
				islandState.Hardware = last;
				IslandState islandState2 = islandState;
				if (islandState2.Timer == null)
				{
					islandState2.Timer = new IslandTimer(() => DateTimeOffset.Now);
				}
				ContainerVisual scene = Scene(g, fonts, 780f, 250f, NotchGeometry.For(780.0, IslandShapeChoice.Classic), islandState, null, null, 0f, glass: false, delegate(IslandView v)
				{
					v.CircleSample();
				});
				await Save(g, scene, 780, 250, Path.Combine(folder, "live-hw-" + Readouts.Key(item6) + ".png"));
			}
		}
		static string N(double? v)
		{
			if (!v.HasValue)
			{
				return "n/a";
			}
			return v.GetValueOrDefault().ToString("0.0", CultureInfo.InvariantCulture);
		}
	}

	private static string? Argument(string name)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int num = Array.IndexOf(commandLineArgs, name);
		if (num < 0 || num + 1 >= commandLineArgs.Length)
		{
			return null;
		}
		return commandLineArgs[num + 1];
	}

	private static LiveLevels SongAt(float t, LiveLevels levels)
	{
		float num = t % 0.5f;
		bool num2 = t > 1f;
		float bass = (num2 ? MathF.Max(0.15f, 1.1f * MathF.Exp((0f - num) * 9f)) : 0f);
		float mid = (num2 ? (((t > 10f) ? 0.85f : 0.45f) + 0.1f * MathF.Sin(t * 3f)) : 0f);
		float treble = (num2 ? (0.5f + 0.4f * MathF.Sin(t * 11f)) : 0f);
		int num3 = levels.Beats;
		float beatStrength = levels.BeatStrength;
		if (num2 && num < 1f / 60f)
		{
			num3++;
			beatStrength = 0.8f;
		}
		return new LiveLevels(bass, mid, treble, num3, beatStrength);
	}

	private static async Task LivePictures(string folder)
	{
		int width = 1920;
		int height = 1080;
		string text = Argument("--size");
		if (text != null)
		{
			string[] array = text.Split('x');
			if (array != null && array.Length == 2)
			{
				string s = array[0];
				string s2 = array[1];
				if (int.TryParse(s, out var result) && int.TryParse(s2, out var result2))
				{
					int num = Math.Max(16, result);
					int num2 = Math.Max(16, result2);
					height = num2;
					width = num;
				}
			}
		}
		string text2 = Argument("--scene");
		LiveSceneKind[] kinds = ((text2 == null) ? LiveCatalog.All : new LiveSceneKind[1] { LiveCatalog.Parse(text2) });
		LivePalette palette = LivePalette.Plain;
		string coverPath = Argument("--cover");
		if (coverPath != null)
		{
			Artwork artwork = await Artwork.DecodeAsync(await File.ReadAllBytesAsync(coverPath), coverPath);
			if (artwork != null)
			{
				palette = LivePalette.Of(artwork.Pixels, artwork.Width, artwork.Height);
			}
			Console.WriteLine((artwork != null) ? $"cover {coverPath}: base {palette.Base}" : ("cover " + coverPath + " couldn't be read"));
		}
		using LiveGpu gpu = new LiveGpu();
		using ID3D11Texture2D output = gpu.Device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.ShaderResource | BindFlags.RenderTarget));
		ID3D11RenderTargetView outputView = gpu.Device.CreateRenderTargetView(output);
		try
		{
			using ID3D11Texture2D staging = gpu.Device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));
			(string Name, float Seconds, float Reaction)[] moments = new(string, float, float)[6]
			{
				("quiet", 0.3f, 1f),
				("kick", 6.05f, 1f),
				("between", 6.3f, 1f),
				("full", 14.05f, 1f),
				("strong", 14.05f, 1.6f),
				("gentle", 14.05f, 0.4f)
			};
			List<string> timing = new List<string> { $"# live wallpaper GPU time a frame, {width}x{height} monitor, average of 120 frames ({DateTime.Now:yyyy-MM-dd HH:mm})" };
			LiveSceneKind[] array2 = kinds;
			foreach (LiveSceneKind kind in array2)
			{
				string raw = LiveCatalog.Raw(kind);
				if (!LiveScenes.IsPorted(kind))
				{
					Console.WriteLine(raw + ": not ported yet (drawn as the dark backdrop)");
				}
				(string Name, float Seconds, float Reaction)[] array3 = moments;
				for (int j = 0; j < array3.Length; j++)
				{
					var (value, num3, reaction) = array3[j];
					using LiveScene scene = LiveScenes.Make(kind, gpu);
					using LiveFilm film = new LiveFilm(gpu);
					scene.Reaction = reaction;
					scene.SetPalette(palette);
					LiveLevels levels = LiveLevels.Silent;
					for (int k = 0; k < (int)(num3 * 60f); k++)
					{
						levels = SongAt((float)k / 60f, levels);
						scene.Step(levels, 1f / 60f);
					}
					var (drawWidth, drawHeight) = Performance.Best.LiveDrawSize(width, height, scene.Look.RenderScale);
					film.Frame(scene, outputView, width, height, drawWidth, drawHeight, Performance.Best.LiveSamples);
					byte[] bgraPremultiplied = Read(gpu, output, staging, width, height);
					string path = Path.Combine(folder, $"live-{raw}-{value}.png");
					await VisualCapture.WritePngAsync(bgraPremultiplied, width, height, path);
					Console.WriteLine("wrote " + path);
				}
				PerformanceStop[] stops = Performance.Stops;
				foreach (PerformanceStop stop in stops)
				{
					PerformanceBudget budget = Performance.For(stop);
					LiveScene scene2 = LiveScenes.Make(kind, gpu);
					try
					{
						LiveFilm film2 = new LiveFilm(gpu);
						try
						{
							scene2.SetPalette(palette);
							LiveLevels heard = LiveLevels.Silent;
							for (int l = 0; l < 840; l++)
							{
								heard = SongAt((float)l / 60f, heard);
								scene2.Step(heard, 1f / 60f);
							}
							(int, int) tuple3 = Performance.LiveCapped(width, height);
							int cw = tuple3.Item1;
							int ch = tuple3.Item2;
							tuple3 = budget.LiveDrawSize(width, height, scene2.Look.RenderScale);
							int dw = tuple3.Item1;
							int dh = tuple3.Item2;
							(double Gpu, double Cpu) tuple4 = GpuTime(gpu, 120, delegate(int frame)
							{
								heard = SongAt(14f + (float)frame / 60f, heard);
								scene2.Step(heard, 1f / 60f);
								film2.Frame(scene2, outputView, cw, ch, dw, dh, budget.LiveSamples);
							});
							double item = tuple4.Gpu;
							double item2 = tuple4.Cpu;
							int value2 = ((!scene2.UsesMultisampling) ? 1 : film2.Supported(budget.LiveSamples));
							IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
							IFormatProvider provider = invariantCulture;
							DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(32, 9, invariantCulture);
							handler.AppendFormatted<string>(raw, -7);
							handler.AppendLiteral(" ");
							handler.AppendFormatted<string>(Performance.Raw(stop), -9);
							handler.AppendLiteral(" ");
							handler.AppendFormatted(item, 6, "F2");
							handler.AppendLiteral(" ms  cpu ");
							handler.AppendFormatted(item2, 6, "F3");
							handler.AppendLiteral(" ms  drawn ");
							handler.AppendFormatted(dw);
							handler.AppendLiteral("x");
							handler.AppendFormatted(dh);
							handler.AppendLiteral(", ");
							handler.AppendFormatted(value2);
							handler.AppendLiteral("x, ");
							handler.AppendFormatted(budget.LiveFrameRate(onBattery: false));
							handler.AppendLiteral(" fps");
							handler.AppendFormatted(LiveScenes.IsPorted(kind) ? "" : "  (backdrop: not ported)");
							string text3 = string.Create(provider, ref handler);
							timing.Add(text3);
							Console.WriteLine(text3);
						}
						finally
						{
							if (film2 != null)
							{
								((IDisposable)film2).Dispose();
							}
						}
					}
					finally
					{
						if (scene2 != null)
						{
							((IDisposable)scene2).Dispose();
						}
					}
				}
			}
			string[] array = (Directory.Exists(LiveGpu.ModelsFolder) ? Directory.GetFiles(LiveGpu.ModelsFolder, "*.glb").Order().ToArray() : Array.Empty<string>());
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				string fileName = Path.GetFileName(array[num2]);
				LiveModel liveModel = gpu.Model(fileName);
				string text4;
				if (liveModel != null)
				{
					IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
					IFormatProvider provider2 = invariantCulture;
					DefaultInterpolatedStringHandler handler2 = new DefaultInterpolatedStringHandler(63, 6, invariantCulture);
					handler2.AppendLiteral("model ");
					handler2.AppendFormatted(fileName);
					handler2.AppendLiteral(": ");
					handler2.AppendFormatted(liveModel.IndexCount / 3);
					handler2.AppendLiteral(" triangles in ");
					handler2.AppendFormatted(liveModel.Parts.Count);
					handler2.AppendLiteral(" part(s), ");
					handler2.AppendFormatted(liveModel.Parts.Count((LiveModel.Part p) => p.Texture != null));
					handler2.AppendLiteral(" with a picture, centre ");
					handler2.AppendFormatted(liveModel.Centre);
					handler2.AppendLiteral(", size ");
					handler2.AppendFormatted(liveModel.Height, "F3");
					text4 = string.Create(provider2, ref handler2);
				}
				else
				{
					text4 = "model " + fileName + ": couldn't be read";
				}
				string text5 = text4;
				timing.Add("# " + text5);
				Console.WriteLine(text5);
			}
			TaskCompletionSource<LiveStageEnd?> ready = new TaskCompletionSource<LiveStageEnd?>(TaskCreationOptions.RunContinuationsAsynchronously);
			LiveStage stage = new LiveStage(() => SongAt(14f, LiveLevels.Silent), width, height, delegate
			{
				ready.TrySetResult(null);
			}, delegate(LiveStage _, LiveStageEnd why)
			{
				ready.TrySetResult(why);
			});
			string text6;
			if (await Task.WhenAny(ready.Task, Task.Delay(30000)) != ready.Task)
			{
				text6 = "stage: not ready after 30 s";
			}
			else
			{
				LiveStageEnd? result3 = ready.Task.Result;
				if (result3.HasValue)
				{
					LiveStageEnd valueOrDefault = result3.GetValueOrDefault();
					text6 = $"stage: ended ({valueOrDefault})";
				}
				else
				{
					stage.Set(kinds[0], 1.0, 1.0);
					stage.Visible = true;
					await Task.Delay(1000);
					stage.Visible = false;
					int i = stage.Presented;
					TimeSpan cpu = stage.Cpu;
					await Task.Delay(300);
					IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
					IFormatProvider provider3 = invariantCulture;
					DefaultInterpolatedStringHandler handler3 = new DefaultInterpolatedStringHandler(154, 4, invariantCulture);
					handler3.AppendLiteral("stage: ");
					handler3.AppendFormatted(i);
					handler3.AppendLiteral(" frames presented in 1 s with no compositor taking them, ");
					handler3.AppendFormatted(stage.Presented - i);
					handler3.AppendLiteral(" after it was hidden; its thread ");
					handler3.AppendFormatted(cpu.TotalMilliseconds, "F0");
					handler3.AppendLiteral(" ms of processor time (the scene's first making included)");
					handler3.AppendFormatted(stage.Software ? "; drawn by the processor" : "");
					text6 = string.Create(provider3, ref handler3);
				}
			}
			stage.Dispose();
			timing.Add("# " + text6);
			Console.WriteLine(text6);
			await File.WriteAllLinesAsync(Path.Combine(folder, "live-timing.txt"), timing);
		}
		finally
		{
			if ((object)outputView != null)
			{
				((IDisposable)outputView).Dispose();
			}
		}
	}

	private static byte[] Read(LiveGpu gpu, ID3D11Texture2D output, ID3D11Texture2D staging, int width, int height)
	{
		gpu.Context.CopyResource(staging, output);
		MappedSubresource mappedSubresource = gpu.Context.Map(staging, 0u);
		byte[] array = new byte[width * height * 4];
		for (int i = 0; i < height; i++)
		{
			Marshal.Copy(mappedSubresource.DataPointer + (nint)(i * mappedSubresource.RowPitch), array, i * width * 4, width * 4);
		}
		gpu.Context.Unmap(staging, 0u);
		return array;
	}

	private static (double Gpu, double Cpu) GpuTime(LiveGpu gpu, int frames, Action<int> draw)
	{
		ID3D11DeviceContext context = gpu.Context;
		draw(0);
		context.Flush();
		using ID3D11Query iD3D11Query = gpu.Device.CreateQuery(new QueryDescription(QueryType.TimestampDisjoint));
		List<(ID3D11Query, ID3D11Query)> list = new List<(ID3D11Query, ID3D11Query)>();
		long num = 0L;
		context.Begin(iD3D11Query);
		for (int i = 0; i < frames; i++)
		{
			ID3D11Query iD3D11Query2 = gpu.Device.CreateQuery(new QueryDescription(QueryType.Timestamp));
			ID3D11Query iD3D11Query3 = gpu.Device.CreateQuery(new QueryDescription(QueryType.Timestamp));
			context.End(iD3D11Query2);
			long timestamp = Stopwatch.GetTimestamp();
			draw(i + 1);
			num += Stopwatch.GetTimestamp() - timestamp;
			context.End(iD3D11Query3);
			list.Add((iD3D11Query2, iD3D11Query3));
		}
		context.End(iD3D11Query);
		QueryDataTimestampDisjoint result;
		while (!context.GetData((ID3D11Asynchronous)iD3D11Query, out result))
		{
			Thread.Sleep(1);
		}
		double num2 = 0.0;
		foreach (var (iD3D11Query4, iD3D11Query5) in list)
		{
			ulong result2;
			while (!context.GetData((ID3D11Asynchronous)iD3D11Query4, out result2))
			{
				Thread.Sleep(1);
			}
			ulong result3;
			while (!context.GetData((ID3D11Asynchronous)iD3D11Query5, out result3))
			{
				Thread.Sleep(1);
			}
			num2 += (double)(result3 - result2) * 1000.0 / (double)result.Frequency;
			iD3D11Query4.Dispose();
			iD3D11Query5.Dispose();
		}
		double item = (double)num * 1000.0 / (double)Stopwatch.Frequency / (double)frames;
		return (Gpu: result.Disjoint ? double.NaN : (num2 / (double)frames), Cpu: item);
	}

	private static async Task M9(Graphics g, string flag, string folder)
	{
		if (!(flag == "--render-speed"))
		{
			if (flag == "--render-michael")
			{
				await Michael(g, folder);
			}
		}
		else
		{
			await Speed(g, folder);
		}
	}

	private static async Task NotchM9(Graphics g, Fonts fonts, string folder, Track? song, Artwork? cover)
	{
		await AirPodsSheet.LoadAsync();
		DateTimeOffset now = DateTimeOffset.Now;
		Forecast forecast = Forecast.Demo(now);
		HeadphonesInfo airpods = new HeadphonesInfo("AirPods Pro", "airpodspro", 64, 64, 71, 88);
		(string, Action<IslandState>, bool, float, float)[] array = new(string, Action<IslandState>, bool, float, float)[42]
		{
			("weather", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.IdleWeather = true;
				s.Weather = forecast;
			}, true, 560f, 220f),
			("weather-peek", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.IdleWeather = true;
				s.Weather = forecast;
				s.Hovered = true;
			}, false, 560f, 220f),
			("weather-open", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.IdleWeather = true;
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
			}, true, 560f, 220f),
			("player-weather", delegate(IslandState s)
			{
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
			}, false, 560f, 220f),
			("player-weather-vinyl", delegate(IslandState s)
			{
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
				s.BigVinyl = false;
			}, false, 560f, 220f),
			("player-forecast", delegate(IslandState s)
			{
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Weather;
			}, false, 560f, 220f),
			("player-timer", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Timer;
			}, false, 560f, 220f),
			("player-timer-alarm", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Timer;
				Alarm(s);
			}, false, 560f, 220f),
			("player-timer-gear", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Timer;
				Sounds(s);
			}, false, 560f, 220f),
			("player-notes", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Notes;
			}, false, 560f, 220f),
			("player-forecast-scale-085", delegate(IslandState s)
			{
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Weather;
				s.Scale = 0.85;
			}, false, 560f, 220f),
			("player-forecast-scale-120", delegate(IslandState s)
			{
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Weather;
				s.Scale = 1.2;
			}, false, 560f, 240f),
			("player-timer-scale-120", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Timer;
				s.Scale = 1.2;
			}, false, 560f, 240f),
			("player-notes-scale-120", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Notes;
				s.Scale = 1.2;
			}, false, 560f, 240f),
			("headphones-pinned-open-scale-120", delegate(IslandState s)
			{
				s.IdleHeadphones = airpods;
				s.PinnedHeadphones = true;
				s.Hovered = true;
				s.Open = true;
				s.Scale = 1.2;
			}, false, 560f, 240f),
			("player-output-scale-120", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.ShowDevices = true;
				s.Scale = 1.2;
				s.Outputs = new global::_003C_003Ez__ReadOnlyArray<OutputDevice>(new OutputDevice[2]
				{
					new OutputDevice("sp", "Speakers", OutputKind.Speakers),
					new OutputDevice("hd", "Headphones", OutputKind.Headphones)
				});
				s.CurrentOutput = "sp";
			}, false, 560f, 240f),
			("airpods", delegate(IslandState s)
			{
				s.Headphones = airpods with
				{
					Battery = 76,
					Left = null,
					Right = null,
					Case = null
				};
			}, false, 560f, 220f),
			("headphones-other", delegate(IslandState s)
			{
				s.Headphones = new HeadphonesInfo("WH-1000XM4", "headphones", 80);
			}, false, 560f, 220f),
			("player-airpods", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.Outputs = new global::_003C_003Ez__ReadOnlySingleElementList<OutputDevice>(new OutputDevice("ap", "AirPods Pro", OutputKind.Bluetooth));
				s.CurrentOutput = "ap";
			}, false, 560f, 220f),
			("player-airpods-output", delegate(IslandState s)
			{
				s.Hovered = true;
				s.Open = true;
				s.ShowDevices = true;
				s.Outputs = new global::_003C_003Ez__ReadOnlyArray<OutputDevice>(new OutputDevice[2]
				{
					new OutputDevice("ap", "AirPods Pro", OutputKind.Bluetooth),
					new OutputDevice("sp", "Speakers", OutputKind.Speakers)
				});
				s.CurrentOutput = "ap";
			}, false, 560f, 220f),
			("headphones-pinned", delegate(IslandState s)
			{
				s.IdleHeadphones = airpods;
				s.PinnedHeadphones = true;
			}, false, 560f, 220f),
			("headphones-pinned-open", delegate(IslandState s)
			{
				s.IdleHeadphones = airpods;
				s.PinnedHeadphones = true;
				s.Hovered = true;
				s.Open = true;
			}, false, 560f, 220f),
			("headphones-idle-open", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.IdleHeadphones = airpods;
				s.ForceHeadphones = true;
				s.Hovered = true;
				s.Open = true;
			}, false, 560f, 220f),
			("headphones-idle-weather-open", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.IdleHeadphones = airpods;
				s.ForceHeadphones = true;
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
			}, false, 560f, 220f),
			("headphones-idle-forecast-open", delegate(IslandState s)
			{
				s.HasMusic = false;
				s.IdleHeadphones = airpods;
				s.ForceHeadphones = true;
				s.Weather = forecast;
				s.Hovered = true;
				s.Open = true;
				s.Page = IslandPage.Weather;
			}, false, 560f, 220f),
			("hud-charging", delegate(IslandState s)
			{
				s.Hud = new LevelHud(LevelKind.Charging, 0.84, Muted: false, "bolt.fill");
			}, false, 560f, 120f),
			("big-calendar", delegate(IslandState s)
			{
				Big(s, BigWidget.Calendar);
			}, false, 780f, 250f),
			("big-weather", delegate(IslandState s)
			{
				Big(s, BigWidget.Weather);
				s.Weather = forecast;
			}, false, 780f, 250f),
			("big-weather-nolocation", delegate(IslandState s)
			{
				Big(s, BigWidget.Weather);
				s.WeatherState = WeatherStatus.NoLocation;
			}, false, 780f, 250f),
			("big-weather-off", delegate(IslandState s)
			{
				Big(s, BigWidget.Weather);
			}, false, 780f, 250f),
			("big-notes", delegate(IslandState s)
			{
				Big(s, BigWidget.Notes);
			}, false, 780f, 250f),
			("big-timer", delegate(IslandState s)
			{
				Big(s, BigWidget.Timer);
			}, false, 780f, 250f),
			("big-timer-settings", delegate(IslandState s)
			{
				Big(s, BigWidget.Timer);
				Alarm(s);
			}, false, 780f, 250f),
			("big-timer-gear", delegate(IslandState s)
			{
				Big(s, BigWidget.Timer);
				Sounds(s);
			}, false, 780f, 250f),
			("big-tasks", delegate(IslandState s)
			{
				Big(s, BigWidget.Tasks);
				s.Tasks = new global::_003C_003Ez__ReadOnlyArray<IslandTaskItem>(new IslandTaskItem[3]
				{
					new IslandTaskItem
					{
						Id = "1",
						Title = "Call Mum"
					},
					new IslandTaskItem
					{
						Id = "2",
						Title = "Book the train",
						Ticked = now
					},
					new IslandTaskItem
					{
						Id = "3",
						Title = "Water the plants"
					}
				});
			}, false, 780f, 250f),
			("big-ley", delegate(IslandState s)
			{
				Ley(s, new string[3]
				{
					Own(new string[3] { "Assets", "M9", "airpods-spin.png" }),
					Own(new string[2] { "Assets", "WhatsNew.json" }),
					Own(new string[1] { "Melora.exe" })
				});
			}, false, 780f, 250f),
			("big-ley-many", delegate(IslandState s)
			{
				Ley(s, new string[7]
				{
					"Screenshot_2026-11-14-19-30-12-845_com.android.chrome.png",
					Own(new string[1] { "Melora.exe" }),
					"Melora-source-1.0.4",
					"U7ebf9a71c9e14fd2b2ad2b8a8f3c51e1.jpg",
					".env",
					"Set list.docx",
					"Invoice 0412.pdf"
				});
			}, false, 780f, 250f),
			("big-ley-empty", delegate(IslandState s)
			{
				Ley(s, Array.Empty<string>());
			}, false, 780f, 250f),
			("big-ley-drop", delegate(IslandState s)
			{
				Ley(s, new string[2]
				{
					Own(new string[1] { "Melora.exe" }),
					Own(new string[2] { "Assets", "WhatsNew.json" })
				});
				s.FileDrag = true;
			}, false, 780f, 250f),
			("big-ley-drop-keep", delegate(IslandState s)
			{
				Ley(s, new string[2]
				{
					Own(new string[1] { "Melora.exe" }),
					Own(new string[2] { "Assets", "WhatsNew.json" })
				});
				s.FileDrag = true;
				s.DropTarget = LeyZone.Keep;
			}, false, 780f, 250f),
			("big-ley-drop-glass", delegate(IslandState s)
			{
				Ley(s, new string[2]
				{
					Own(new string[1] { "Melora.exe" }),
					Own(new string[2] { "Assets", "WhatsNew.json" })
				});
				s.FileDrag = true;
				s.DropTarget = LeyZone.Keep;
			}, false, 780f, 250f),
			("big-ley-hover", delegate(IslandState s)
			{
				Ley(s, new string[3]
				{
					Own(new string[3] { "Assets", "M9", "airpods-spin.png" }),
					Own(new string[2] { "Assets", "WhatsNew.json" }),
					Own(new string[1] { "Melora.exe" })
				});
			}, false, 780f, 250f)
		};
		(string name, Action<IslandState> set, bool floating, float w, float h)[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			(string, Action<IslandState>, bool, float, float) tuple = array2[num];
			string name = tuple.Item1;
			Action<IslandState> set = tuple.Item2;
			bool item = tuple.Item3;
			float w0 = tuple.Item4;
			float h0 = tuple.Item5;
			bool[] array3 = ((!item) ? new bool[1] : new bool[2] { false, true });
			foreach (bool flag in array3)
			{
				IslandState state = NewState();
				set(state);
				IslandState islandState = state;
				if (islandState.Timer == null)
				{
					islandState.Timer = new IslandTimer(() => now);
				}
				bool flag2;
				switch (name)
				{
				case "player-timer":
				case "player-timer-scale-120":
				case "big-timer":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				if (flag2)
				{
					state.Timer.Set(45.0);
				}
				IslandShapeChoice shape = (flag ? IslandShapeChoice.Floating : IslandShapeChoice.Classic);
				float num3 = w0;
				float num4 = (flag ? 240f : h0);
				Action<IslandView> made = ((name == "big-ley-hover") ? ((Action<IslandView>)delegate(IslandView v)
				{
					v.LeyPointer(53.0, 90.0);
				}) : (name.EndsWith("-gear", StringComparison.Ordinal) ? ((Action<IslandView>)delegate(IslandView v)
				{
					PressGear(v, state);
				}) : null));
				ContainerVisual scene = Scene(g, fonts, num3, num4, NotchGeometry.For(num3, shape), state, song, cover, flag ? 24 : 0, name.EndsWith("-glass"), made);
				await Save(g, scene, (int)num3, (int)num4, Path.Combine(folder, (flag ? "floating" : "notch") + "-" + name + ".png"));
			}
		}
		static void Alarm(IslandState s)
		{
			s.AlarmOpen = true;
			Sounds(s);
		}
		static void Big(IslandState s, BigWidget widget)
		{
			s.BigStyle = true;
			s.Hovered = true;
			s.Open = true;
			s.Widget = widget;
			s.CalendarDay = new DateTime(2026, 11, 12);
			s.FixedToday = s.CalendarDay;
		}
		static void Ley(IslandState s, params string[] files)
		{
			Big(s, BigWidget.Calendar);
			s.BigTab = BigTab.Ley;
			s.Shelf = new LeyShelf(null, (string _) => true);
			s.Shelf.Add(files);
		}
		static string Own(params string[] parts)
		{
			string baseDirectory = AppContext.BaseDirectory;
			int num5 = 0;
			string[] array4 = new string[1 + parts.Length];
			array4[num5] = baseDirectory;
			num5++;
			ReadOnlySpan<string> readOnlySpan = new ReadOnlySpan<string>(parts);
			readOnlySpan.CopyTo(new Span<string>(array4).Slice(num5, readOnlySpan.Length));
			num5 += readOnlySpan.Length;
			return Path.Combine(new ReadOnlySpan<string>(array4));
		}
		static void PressGear(IslandView v, IslandState s)
		{
			Melora.Island.Rect area = v.Hits.First((Hit hit3) => hit3.Name == "timer.gear").Area;
			Hit hit = v.HitTest(area.X + area.Width / 2.0, area.Y + area.Height / 2.0);
			if (hit?.Name != "timer.gear")
			{
				throw new InvalidOperationException("the gear's middle takes " + (hit?.Name ?? "no button"));
			}
			v.OnM9 = delegate(string what)
			{
				if (what == "timer.gear")
				{
					s.AlarmOpen = true;
					v.RebuildLayer();
				}
			};
			hit.Tap?.Invoke();
			if (!s.AlarmOpen || !v.Hits.Any((Hit hit3) => hit3.Name == "alarm.done"))
			{
				throw new InvalidOperationException("the gear's click didn't open the alarm's settings");
			}
			foreach (Hit item2 in v.Hits.Where((Hit hit3) => hit3.Name.StartsWith("alarm.", StringComparison.Ordinal)))
			{
				Melora.Island.Rect area2 = item2.Area;
				Hit hit2 = v.HitTest(area2.X + area2.Width / 2.0, area2.Y + area2.Height / 2.0);
				if (hit2?.Name != item2.Name)
				{
					throw new InvalidOperationException(item2.Name + "'s middle takes " + (hit2?.Name ?? "no button"));
				}
			}
		}
		static void Sounds(IslandState s)
		{
			s.AlarmSoundsHere = AlarmSounds.Available((string n) => File.Exists(TimerAlarm.FileOf(n)));
			s.AlarmSound = "Alarm03";
			s.AlarmVolume = 0.6;
		}
	}

	private static Artwork? LeyStill(string path)
	{
		if (leyStills.TryGetValue(path, out Artwork value))
		{
			return value;
		}
		(int, int, byte[])? tuple = ShellFiles.Picture(path, 160);
		Artwork artwork;
		if (tuple.HasValue)
		{
			(int width, int height, byte[] pixels) = tuple.GetValueOrDefault();
			artwork = new Artwork
			{
				Key = "ley:" + path,
				Width = width,
				Height = height,
				Pixels = pixels
			};
		}
		else
		{
			artwork = null;
		}
		leyStills[path] = artwork;
		return artwork;
	}

	private static IslandState NewState()
	{
		return new IslandState
		{
			HasMusic = true,
			TimerPageOn = true,
			NotesPageOn = true,
			OutputVolume = 0.375
		};
	}

	private static async Task Speed(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		Sketch sketch = new Sketch(g, fonts)
		{
			Scale = 2f
		};
		Vector2 size = BuddyPainter.Size;
		int cols = Moods.Length;
		int rows = KeycapColor.All.Count;
		float w = 16f + (float)cols * size.X;
		float h = 16f + (float)rows * size.Y;
		(string, Color4, Color4)[] array = new(string, Color4, Color4)[2]
		{
			("dark", new Color4(0.12f, 0.14f, 0.22f), new Color4(0.32f, 0.18f, 0.3f)),
			("light", new Color4(0.86f, 0.9f, 0.95f), new Color4(0.96f, 0.88f, 0.82f))
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, Color4, Color4) tuple = array[i];
			string item = tuple.Item1;
			Color4 from = tuple.Item2;
			Color4 to = tuple.Item3;
			byte[] bgraPremultiplied = M9Art.Offscreen(g, (int)(w * 2f), (int)(h * 2f), delegate(ID2D1DeviceContext ctx)
			{
				ctx.Transform = Matrix3x2.CreateScale(2f);
				using (ID2D1GradientStopCollection gradientStopCollection = ctx.CreateGradientStopCollection(new GradientStop[2]
				{
					new GradientStop(0f, in from),
					new GradientStop(1f, in to)
				}))
				{
					using ID2D1LinearGradientBrush brush = ctx.CreateLinearGradientBrush(new LinearGradientBrushProperties(Vector2.Zero, new Vector2(w, h)), gradientStopCollection);
					ctx.FillRectangle(new RawRectF(0f, 0f, w, h), brush);
				}
				for (int j = 0; j < rows; j++)
				{
					for (int k = 0; k < cols; k++)
					{
						TypingSpeedModel typingSpeedModel = new TypingSpeedModel
						{
							ColorId = KeycapColor.All[j].Id
						};
						Moods[k](typingSpeedModel);
						ctx.Transform = Matrix3x2.CreateTranslation(8f + (float)k * size.X, 8f + (float)j * size.Y) * Matrix3x2.CreateScale(2f);
						BuddyPainter.Draw(ctx, sketch, typingSpeedModel, 100.0);
					}
				}
			});
			string path = Path.Combine(folder, "speed-" + item + ".png");
			await VisualCapture.WritePngAsync(bgraPremultiplied, (int)(w * 2f), (int)(h * 2f), path);
			Console.WriteLine("wrote " + path);
		}
	}

	private static async Task Michael(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		Sketch sketch = new Sketch(g, fonts)
		{
			Scale = 8f
		};
		string[] names = new string[8] { "resting", "typing", "fast", "record", "new-best", "sleepy", "music", "lifted" };
		for (int i = 0; i < names.Length; i++)
		{
			TypingSpeedModel m = new TypingSpeedModel
			{
				ColorId = "graphite"
			};
			Moods[i](m);
			(byte[] px, int side) tuple = Trim(M9Art.Offscreen(g, 896, 800, delegate(ID2D1DeviceContext ctx)
			{
				ctx.Transform = Matrix3x2.CreateScale(8f);
				BuddyPainter.Draw(ctx, sketch, m, 100.0, default(BuddyPainter.Frame), BuddyPainter.Layers.All, label: false);
			}), 896, 800, 48);
			byte[] item = tuple.px;
			int item2 = tuple.side;
			string path = Path.Combine(folder, "michael-" + names[i] + ".png");
			await VisualCapture.WritePngAsync(item, item2, item2, path);
			Console.WriteLine("wrote " + path);
		}
		Console.WriteLine("not made: michael-*.mp4 and michael-reel.mp4 (the Mac's films)");
	}

	private static (byte[] px, int side) Trim(byte[] px, int w, int h, int margin)
	{
		int num = w;
		int num2 = h;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				if (px[(i * w + j) * 4 + 3] > 6)
				{
					num = Math.Min(num, j);
					num3 = Math.Max(num3, j);
					num2 = Math.Min(num2, i);
					num4 = Math.Max(num4, i);
				}
			}
		}
		if (num3 < num)
		{
			return (px: px, side: Math.Min(w, h));
		}
		int num5 = num3 - num + 1;
		int num6 = num4 - num2 + 1;
		int num7 = Math.Max(num5, num6) + margin;
		byte[] array = new byte[num7 * num7 * 4];
		int num8 = (num7 - num5) / 2;
		int num9 = (num7 - num6) / 2;
		for (int k = 0; k < num6; k++)
		{
			System.Buffer.BlockCopy(px, ((num2 + k) * w + num) * 4, array, ((num9 + k) * num7 + num8) * 4, num5 * 4);
		}
		return (px: array, side: num7);
	}

	private static async Task NotchMirror(Graphics g, Fonts fonts, string folder, Track? song, Artwork? cover)
	{
		(string, MirrorLook, bool)[] array = new(string, MirrorLook, bool)[6]
		{
			("big-mirror-off", MirrorLook.Off, false),
			("big-mirror-on", MirrorLook.On, false),
			("big-mirror-noaccess", MirrorLook.NoAccess, false),
			("big-mirror-off-glass", MirrorLook.Off, true),
			("big-mirror-on-glass", MirrorLook.On, true),
			("big-mirror-noaccess-glass", MirrorLook.NoAccess, true)
		};
		List<MirrorPicture> pictures = new List<MirrorPicture>();
		(string name, MirrorLook look, bool glass)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(string, MirrorLook, bool) tuple = array2[i];
			string item = tuple.Item1;
			MirrorLook look = tuple.Item2;
			bool item2 = tuple.Item3;
			IslandState islandState = NewState();
			islandState.BigStyle = true;
			islandState.Hovered = true;
			islandState.Open = true;
			islandState.Widget = BigWidget.Calendar;
			islandState.CalendarDay = new DateTime(2026, 11, 12);
			islandState.FixedToday = islandState.CalendarDay;
			islandState.Face = CircleFace.Mirror;
			islandState.Mirror = look;
			islandState.MirrorTrouble = ((look == MirrorLook.NoAccess) ? new MirrorTrouble?(MirrorTrouble.Denied) : ((MirrorTrouble?)null));
			IslandState islandState2 = islandState;
			if (islandState2.Timer == null)
			{
				islandState2.Timer = new IslandTimer(() => DateTimeOffset.Now);
			}
			ContainerVisual scene = Scene(g, fonts, 780f, 250f, NotchGeometry.For(780.0, IslandShapeChoice.Classic), islandState, song, cover, 0f, item2, delegate(IslandView v)
			{
				if (look == MirrorLook.On)
				{
					(float, float)? mirrorSize = v.MirrorSize;
					if (mirrorSize.HasValue)
					{
						(float, float) valueOrDefault = mirrorSize.GetValueOrDefault();
						MirrorPicture mirrorPicture = new MirrorPicture(g);
						pictures.Add(mirrorPicture);
						mirrorPicture.Resize(valueOrDefault.Item1, valueOrDefault.Item2);
						TestFrame(mirrorPicture);
						v.MirrorShown(mirrorPicture);
					}
				}
			});
			await Save(g, scene, 780, 250, Path.Combine(folder, "notch-" + item + ".png"));
		}
		foreach (MirrorPicture item3 in pictures)
		{
			item3.Dispose();
		}
	}

	private unsafe static void TestFrame(MirrorPicture p)
	{
		uint[] array = new uint[7] { 4290822336u, 4290822144u, 4278239424u, 4278239232u, 4290773184u, 4290772992u, 4278190272u };
		byte[] array2 = new byte[307200];
		for (int i = 0; i < 240; i++)
		{
			for (int j = 0; j < 320; j++)
			{
				uint num = array[j * array.Length / 320];
				if (j >= 70 && j < 110 && i >= 50 && i < 90)
				{
					num = uint.MaxValue;
				}
				if ((j >= 70 && j < 80 && i >= 140 && i < 200) || (j >= 70 && j < 110 && i >= 190 && i < 200))
				{
					num = 4279242768u;
				}
				int num2 = i * 1280 + j * 4;
				array2[num2] = (byte)num;
				array2[num2 + 1] = (byte)(num >> 8);
				array2[num2 + 2] = (byte)(num >> 16);
				array2[num2 + 3] = (byte)(num >> 24);
			}
		}
		fixed (byte* pixels = array2)
		{
			p.Frame((nint)pixels, 320, 240, 1280);
		}
	}

	// Jam-lite loopback check: a leader and a follower in one process, real
	// sockets on 127.0.0.1. Verifies the room code gate, state broadcast,
	// drift seek, and queue propagation without a second PC.
	private static async Task JamTest(string folder)
	{
		CompositionHost.EnsureDispatcherQueue();
		DispatcherQueue queue = DispatcherQueue.GetForCurrentThread();
		StringBuilder report = new StringBuilder();
		var leaderSettings = new MeloraSettings();
		var followerSettings = new MeloraSettings();
		var seeks = new List<double>();
		double followerPosition = 4.0;
		bool followerPlaying = true;
		int toggles = 0;
		using JamService leader = new JamService(queue, () => new JamService.Local("Song A", "Artist A", "Album A", 200.0, 10.0, true), delegate { }, delegate { }, () => leaderSettings, delegate { });
		leader.Host();
		await Task.Delay(400);
		string? code = null;
		if (leaderSettings.Other != null && leaderSettings.Other.TryGetValue("jamStatus", out var statusElement))
		{
			string? status = statusElement.GetString();
			if (status != null)
			{
				foreach (string token in status.Split(' ', '\t'))
				{
					string trimmed = token.Trim();
					if (trimmed.Length == 6 && trimmed.All((char c) => char.IsLetterOrDigit(c)))
					{
						code = trimmed;
						break;
					}
				}
			}
		}
		report.AppendLine("room code: " + (code ?? "(none)"));
		if (code == null)
		{
			File.WriteAllText(Path.Combine(folder, "jamtest.txt"), report.ToString());
			Console.WriteLine(report.ToString());
			return;
		}
		using JamService follower = new JamService(queue, () => new JamService.Local("Song A", "Artist A", "Album A", 200.0, followerPosition, followerPlaying), delegate
		{
			toggles++;
			followerPlaying = !followerPlaying;
		}, delegate(double seconds)
		{
			seeks.Add(seconds);
			followerPosition = seconds;
		}, () => followerSettings, delegate { });
		follower.Join("127.0.0.1|" + code);
		await Task.Delay(6000);
		report.AppendLine($"seeks after 6s: {seeks.Count} first={(seeks.Count > 0 ? seeks[0].ToString("F1") : "-")} toggles={toggles}");
		leader.QueueAddCurrent();
		await Task.Delay(2500);
		string? followerQueue = null;
		if (followerSettings.Other != null && followerSettings.Other.TryGetValue("jamQueue", out var queueElement))
		{
			followerQueue = queueElement.GetString();
		}
		report.AppendLine("follower queue: " + (followerQueue ?? "(none)"));
		var discoverySettings = new MeloraSettings();
		using JamService discoverer = new JamService(queue, () => new JamService.Local("Song A", "Artist A", "Album A", 200.0, 0.0, false), delegate { }, delegate { }, () => discoverySettings, delegate { });
		discoverer.Join(code);
		await Task.Delay(7000);
		string? discoveryStatus = null;
		string? discoveryQueue = null;
		if (discoverySettings.Other != null)
		{
			if (discoverySettings.Other.TryGetValue("jamStatus", out var discoveryStatusElement))
			{
				discoveryStatus = discoveryStatusElement.GetString();
			}
			if (discoverySettings.Other.TryGetValue("jamQueue", out var discoveryQueueElement))
			{
				discoveryQueue = discoveryQueueElement.GetString();
			}
		}
		report.AppendLine("discovery status: " + (discoveryStatus ?? "(none)") + " queue: " + (discoveryQueue ?? "(none)"));
		bool discoveryOk = discoveryStatus != null && (discoveryStatus.Contains("sync") || discoveryStatus.Contains("Connected")) && discoveryQueue != null && discoveryQueue.Contains("Song A");
		leader.QueueAddCurrent();
		follower.Vote();
		discoverer.Vote();
		await Task.Delay(3000);
		int? voteIndex = null;
		if (leaderSettings.Other != null && leaderSettings.Other.TryGetValue("jamQueueIndex", out var voteElement) && voteElement.TryGetInt32(out int voteValue))
		{
			voteIndex = voteValue;
		}
		report.AppendLine("queue index after votes: " + (voteIndex?.ToString() ?? "(none)"));
		bool voteOk = voteIndex == 1;
		// Shared-YouTube room: any member adds/pauses/skips/removes; the leader
		// applies and broadcasts, so every client's jamYt state converges.
		string? YtOf(MeloraSettings st)
		{
			return (st.Other != null && st.Other.TryGetValue("jamYt", out var ytElement)) ? ytElement.GetString() : null;
		}
		leader.SetYtMode(true);
		follower.SetYtMode(true);
		leader.YtControl("add", "dQw4w9WgXcQ", "Song A (video)", 213.0, -1, 0.0);
		await Task.Delay(2500);
		string? ytAfterLeaderAdd = YtOf(followerSettings);
		report.AppendLine("follower yt after leader add: " + (ytAfterLeaderAdd ?? "(none)"));
		bool ytAddOk = ytAfterLeaderAdd != null && ytAfterLeaderAdd.Contains("dQw4w9WgXcQ") && ytAfterLeaderAdd.Contains("\"index\":0");
		follower.YtControl("add", "9bZkp7q19f0", "Song B (video)", 200.0, -1, 0.0);
		await Task.Delay(2500);
		string? ytAfterFollowerAdd = YtOf(leaderSettings);
		report.AppendLine("leader yt after follower add: " + (ytAfterFollowerAdd ?? "(none)"));
		bool ytFollowerAddOk = ytAfterFollowerAdd != null && ytAfterFollowerAdd.Contains("9bZkp7q19f0");
		follower.YtControl("pause", null, null, 0.0, -1, 12.5);
		await Task.Delay(2500);
		string? ytAfterPause = YtOf(leaderSettings);
		report.AppendLine("leader yt after follower pause: " + (ytAfterPause ?? "(none)"));
		bool ytPauseOk = ytAfterPause != null && ytAfterPause.Contains("\"playing\":false") && ytAfterPause.Contains("12.5");
		follower.YtControl("next", null, null, 0.0, -1, 0.0);
		await Task.Delay(2500);
		string? ytAfterNext = YtOf(followerSettings);
		report.AppendLine("follower yt after follower next: " + (ytAfterNext ?? "(none)"));
		bool ytNextOk = ytAfterNext != null && ytAfterNext.Contains("\"index\":1") && ytAfterNext.Contains("9bZkp7q19f0");
		discoverer.YtControl("remove", null, null, 0.0, 0, 0.0);
		await Task.Delay(2500);
		string? ytAfterRemove = YtOf(followerSettings);
		report.AppendLine("follower yt after discoverer remove: " + (ytAfterRemove ?? "(none)"));
		bool ytRemoveOk = ytAfterRemove != null && ytAfterRemove.Contains("9bZkp7q19f0") && !ytAfterRemove.Contains("dQw4w9WgXcQ") && ytAfterRemove.Contains("\"index\":0");
		bool ytOk = ytAddOk && ytFollowerAddOk && ytPauseOk && ytNextOk && ytRemoveOk;
		report.AppendLine("yt room: " + (ytOk ? "ok" : "FAILED"));
		var wrongSettings = new MeloraSettings();
		using JamService wrong = new JamService(queue, () => new JamService.Local("Song A", "Artist A", "Album A", 200.0, 0.0, false), delegate { }, delegate { }, () => wrongSettings, delegate { });
		wrong.Join("127.0.0.1|ZZZZ99");
		await Task.Delay(3000);
		string? wrongStatus = null;
		if (wrongSettings.Other != null && wrongSettings.Other.TryGetValue("jamStatus", out var wrongElement))
		{
			wrongStatus = wrongElement.GetString();
		}
		report.AppendLine("wrong-code status: " + (wrongStatus ?? "(none)"));
		bool pass = seeks.Count >= 1 && seeks[0] > 9.0 && seeks[0] < 25.0 && (followerQueue != null && followerQueue.Contains("Song A")) && wrongStatus != null && wrongStatus.Contains("Wrong room code") && discoveryOk && voteOk && ytOk;
		report.AppendLine(pass ? "PASS" : "FAIL");
		File.WriteAllText(Path.Combine(folder, "jamtest.txt"), report.ToString());
		Console.WriteLine(report.ToString());
	}

	private static async Task Perf(Graphics g, string folder)
	{
		StringBuilder report = new StringBuilder();
		double lastFirst = 0.0;
		Say("Melora.dll " + (IsReadyToRun() ? "precompiled (ReadyToRun)" : "compiled as it runs (JIT)") + "; the process up for", (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds);
		Track song;
		SettingsStore settingsStore;
		MixerState mixerState;
		using (Fonts fonts = new Fonts(g.DWrite))
		{
			if (((ReadOnlySpan<string>)Environment.GetCommandLineArgs()).Contains("--covers"))
			{
				PerfCovers(g, fonts, Say);
				File.WriteAllText(Path.Combine(folder, "perf.txt"), report.ToString());
				Console.WriteLine("wrote " + Path.Combine(folder, "perf.txt"));
				return;
			}
			Compositor compositor = g.Compositor;
			NotchGeometry geometry = NotchGeometry.For(560.0, IslandShapeChoice.Classic);
			IslandState state = NewState();
			state.Hovered = true;
			state.Open = true;
			state.Outputs = new global::_003C_003Ez__ReadOnlyArray<OutputDevice>(new OutputDevice[3]
			{
				new OutputDevice("a", "Speakers", OutputKind.Speakers),
				new OutputDevice("b", "Headphones", OutputKind.Headphones),
				new OutputDevice("c", "Monitor", OutputKind.Hdmi)
			});
			state.CurrentOutput = "a";
			state.PickerApps = new global::_003C_003Ez__ReadOnlyArray<AppAudio>(new AppAudio[2]
			{
				new AppAudio("spotify", "Spotify", null, 0.8, Muted: false, null, Active: true),
				new AppAudio("chrome", "Chrome", null, 0.5, Muted: false, null, Active: true)
			});
			long timestamp = Stopwatch.GetTimestamp();
			IslandVisual islandVisual = new IslandVisual(compositor, 560f, 220f, geometry, IslandMode.Player, 2f);
			Painter paint = new Painter(g, fonts)
			{
				Scale = 2f
			};
			IslandView view = new IslandView(islandVisual, paint, geometry, state, () => 0.0)
			{
				PositionAt = (double _) => 42.0,
				Still = true
			};
			song = Track.Demo;
			view.SetTrack(song);
			view.ModeChanged(IslandMode.Player, animated: false);
			islandVisual.Set(view.Targets(IslandMode.Player, Melora.Island.Island.Size(geometry.NotchSize, IslandMode.Player, state.PickerRows, state.BigTab)));
			Say("island: made, a song set and opened, the first time (cold)", Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds);
			int[] array = new int[3] { 300, 640, 1280 };
			foreach (int num2 in array)
			{
				Artwork art = BigCover(num2);
				SayTimed($"island: a new cover {num2}x{num2} (SetArtwork, open player)", delegate
				{
					view.SetArtwork(art, animated: false);
				}, 5);
			}
			int n = 0;
			SayTimed("island: a new song (SetTrack, open player: the layer drawn again)", delegate
			{
				view.SetTrack(song with
				{
					Title = $"Song {n++}"
				});
			});
			SayTimed("island: the second's tick (UpdateProgress)", delegate
			{
				view.UpdateProgress();
			}, 50);
			SayTimed("island: play/pause (SetTrack, same song)", delegate
			{
				view.SetTrack(song with
				{
					Playing = ((n++ & 1) == 0)
				});
			});
			SayTimed("island: closed -> open (ModeChanged, the player's layer built)", delegate
			{
				view.ModeChanged(IslandMode.Closed, animated: false);
				view.ModeChanged(IslandMode.Player, animated: false);
			});
			SayTimed("island: closed -> peek", delegate
			{
				view.ModeChanged(IslandMode.Closed, animated: false);
				view.ModeChanged(IslandMode.Peek, animated: false);
			});
			view.ModeChanged(IslandMode.Player, animated: false);
			SayTimed("island: an output or app came or went (AudioChanged)", delegate
			{
				view.AudioChanged(listChanged: true);
			});
			SayTimed("island: a volume step (AudioChanged, same list)", delegate
			{
				view.AudioChanged(listChanged: false);
			}, 50);
			PerfCovers(g, fonts, Say);
			int[] array2 = new int[2] { 640, 1280 };
			foreach (int px in array2)
			{
				byte[] encoded = await BigCover(px).EncodePngAsync();
				await OnThisThread(() => Artwork.DecodeAsync(encoded, "warm"));
				var (ms, ms2) = await OnThisThread(() => Artwork.DecodeAsync(encoded, "perf"));
				Say($"cover: decoded {px}x{px} ({encoded.Length / 1024} KB PNG), in all", ms);
				Say($"cover: decoded {px}x{px}, of it on the UI thread", ms2);
			}
			settingsStore = new SettingsStore(Path.Combine(folder, "settings.json"));
			settingsStore.Replace(new MeloraSettings(), save: false);
			Say("settings: Save() (settings.json)", Time(delegate
			{
				settingsStore.Save();
			}));
			string logFile = Path.Combine(folder, "log.txt");
			Say("log: one line (open, append, close, as Log.Write)", Time(delegate
			{
				File.AppendAllText(logFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} info  island shows: playing in Spotify{Environment.NewLine}");
			}, 100));
			mixerState = new MixerState(state.Outputs, "a", 0.5, Muted: false, state.PickerApps, PerAppOutput: true, 0.6);
			Say("ui: the state message as a line, no cover", Time(delegate
			{
				Message(null).ToLine();
			}, 50));
			byte[] coverBytes = await BigCover(640).EncodePngAsync();
			Say($"ui: the state message as a line, with a {coverBytes.Length / 1024} KB cover", Time(delegate
			{
				Message(coverBytes).ToLine();
			}));
			long timestamp2 = Stopwatch.GetTimestamp();
			using (Graphics graphics = new Graphics(new Compositor()))
			{
				Say("startup: the graphics (Direct3D, Direct2D, the compositor's device)", Stopwatch.GetElapsedTime(timestamp2).TotalMilliseconds);
				timestamp2 = Stopwatch.GetTimestamp();
				using (new Fonts(graphics.DWrite))
				{
					Say("startup: the fonts", Stopwatch.GetElapsedTime(timestamp2).TotalMilliseconds);
				}
			}
			timestamp2 = Stopwatch.GetTimestamp();
			Say("windows: LoginItem.IsOn (the registry, every state message)", Time(delegate
			{
				LoginItem.IsOn();
			}, 50));
			Say("windows: Monitors.FullScreenInFront", Time(delegate
			{
				Monitors.FullScreenInFront();
			}, 50));
			TaskbarScan scan = new TaskbarScan();
			Say("taskbar: one look at every window (TaskbarScan.Look, per burst)", Time(delegate
			{
				scan.Look();
			}, 20));
			Say("windows: a browser's icon (AppIcons.ForBrowser, once per browser)", Time(delegate
			{
				AppIcons.ForBrowser("Chrome", 64);
			}, 3));
			long t0 = Stopwatch.GetTimestamp();
			IAudioOutputs audioOutputs = null;
			try
			{
				audioOutputs = new CoreAudioOutputs();
			}
			catch (Exception ex)
			{
				Console.WriteLine("outputs: " + ex.Message);
			}
			Say($"startup: Core Audio's outputs read ({audioOutputs?.Outputs.Count ?? 0})", Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
			t0 = Stopwatch.GetTimestamp();
			CoreAudioMixer mixer = null;
			try
			{
				mixer = new CoreAudioMixer();
			}
			catch (Exception ex2)
			{
				Console.WriteLine("mixer: " + ex2.Message);
			}
			Say("startup: the mixer made, on the UI thread (its read goes on elsewhere)", Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
			mixer?.WaitReady(TimeSpan.FromSeconds(5L));
			Say($"startup: the mixer's apps read ({mixer?.Apps.Count ?? 0}), in all", Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
			if (mixer != null)
			{
				Say("mixer: the peaks (every 33 ms while a mixer shows)", Time(delegate
				{
					mixer.ReadPeaks();
					mixer.ReadMasterPeak();
				}, 30));
			}
			mixer?.Dispose();
			audioOutputs?.Dispose();
			t0 = Stopwatch.GetTimestamp();
			GlobalSystemMediaTransportControlsSessionManager manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
			Say("startup: the media sessions' manager (RequestAsync)", Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
			IReadOnlyList<GlobalSystemMediaTransportControlsSession> sessions = manager.GetSessions();
			Say($"music: one look at every session, as MediaSessionSource.Rebuild ({sessions.Count})", Time(delegate
			{
				foreach (GlobalSystemMediaTransportControlsSession session in manager.GetSessions())
				{
					session.GetPlaybackInfo();
					session.GetTimelineProperties();
				}
			}, 20));
			PerfStops(g, delegate(string line)
			{
				Console.WriteLine(line);
				report.AppendLine(line);
			});
			File.WriteAllText(Path.Combine(folder, "perf.txt"), report.ToString());
			Console.WriteLine("wrote " + Path.Combine(folder, "perf.txt"));
		}
		UiMessage Message(byte[]? cover)
		{
			return new UiMessage
			{
				Type = "state",
				Settings = settingsStore.Current,
				Track = new TrackState(song, 42.0, 0L, song.ArtworkKey),
				Mixer = mixerState,
				Licence = new LicenceState("trial", 9, null, null),
				Artwork = cover
			};
		}
		void Say(string what, double value2, string? note = null)
		{
			string value = $"{what,-58} {value2,9:F2} ms{((note != null) ? ("  " + note) : "")}";
			Console.WriteLine(value);
			report.AppendLine(value);
		}
		void SayTimed(string what, Action a, int n2 = 10)
		{
			double ms3 = Time(a, n2);
			Say(what, ms3, $"first {lastFirst:F1} ms");
		}
		double Time(Action a, int num4 = 10)
		{
			long timestamp3 = Stopwatch.GetTimestamp();
			a();
			lastFirst = Stopwatch.GetElapsedTime(timestamp3).TotalMilliseconds;
			timestamp3 = Stopwatch.GetTimestamp();
			for (int i = 0; i < num4; i++)
			{
				a();
			}
			return Stopwatch.GetElapsedTime(timestamp3).TotalMilliseconds / (double)num4;
		}
	}

	private static bool IsReadyToRun()
	{
		try
		{
			using PEReader pEReader = new PEReader((Stream)File.OpenRead(typeof(RenderCli).Assembly.Location));
			CorHeader? corHeader = pEReader.PEHeaders.CorHeader;
			return corHeader != null && corHeader.ManagedNativeHeaderDirectory.Size > 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static Artwork BigCover(int px)
	{
		byte[] array = new byte[px * px * 4];
		Random random = new Random(7);
		for (int i = 0; i < px; i++)
		{
			for (int j = 0; j < px; j++)
			{
				int num = (i * px + j) * 4;
				array[num] = (byte)((j * 255 / px) ^ random.Next(32));
				array[num + 1] = (byte)((j + i) * 127 / px);
				array[num + 2] = (byte)(i * 255 / px);
				array[num + 3] = byte.MaxValue;
			}
		}
		return new Artwork
		{
			Key = $"perf-{px}",
			Width = px,
			Height = px,
			Pixels = array
		};
	}

	private static async Task<(double All, double OnUi)> OnThisThread(Func<Task> work)
	{
		SynchronizationContext current = SynchronizationContext.Current;
		TimingContext timing = new TimingContext(current);
		SynchronizationContext.SetSynchronizationContext(timing);
		long start = Stopwatch.GetTimestamp();
		Task task;
		try
		{
			task = work();
		}
		finally
		{
			SynchronizationContext.SetSynchronizationContext(current);
		}
		timing.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
		await task;
		double all = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
		timing.Stop();
		await Task.Yield();
		return (All: all, OnUi: timing.Busy);
	}

	private static void PerfCovers(Graphics g, Fonts fonts, Action<string, double, string?> say)
	{
		DispatcherQueue forCurrentThread = DispatcherQueue.GetForCurrentThread();
		List<Artwork> list = new List<Artwork>();
		for (int i = 0; i < 6; i++)
		{
			Artwork artwork = BigCover((i % 2 == 0) ? 300 : 1200);
			list.Add(new Artwork
			{
				Key = $"perf-cover-{i}",
				Width = artwork.Width,
				Height = artwork.Height,
				Pixels = artwork.Pixels
			});
		}
		foreach (Artwork item4 in list)
		{
			item4.Prepare();
		}
		Track demo = Track.Demo;
		MeloraSettings s = new MeloraSettings();
		(int, int, double)[] array = new(int, int, double)[2]
		{
			(1920, 1080, 1.0),
			(3840, 2160, 2.0)
		};
		for (int j = 0; j < array.Length; j++)
		{
			(int, int, double) tuple = array[j];
			int item = tuple.Item1;
			int item2 = tuple.Item2;
			double item3 = tuple.Item3;
			Native.RECT rECT = new Native.RECT
			{
				Left = 0,
				Top = 0,
				Right = item,
				Bottom = item2
			};
			MonitorInfo monitor = new MonitorInfo(0, "perf", rECT, rECT, item3, Primary: true, 0);
			DesktopStyle[] array2 = new DesktopStyle[3]
			{
				DesktopStyle.Turntable,
				DesktopStyle.Sleeve,
				DesktopStyle.Aura
			};
			for (int k = 0; k < array2.Length; k++)
			{
				DesktopStyle hostStyle = array2[k];
				ContainerVisual containerVisual = g.Compositor.CreateContainerVisual();
				DesktopSceneController desktopSceneController = new DesktopSceneController(g, fonts, forCurrentThread, containerVisual, monitor, lyricsShown: false)
				{
					HostStyle = hostStyle,
					HostOn = true
				};
				desktopSceneController.SetArtwork(list[list.Count - 1]);
				desktopSceneController.Update(s, demo, (DateTimeOffset _) => 42.0, music: true, licenceAllowed: true);
				GpuDone(g);
				double num = 0.0;
				double num2 = 0.0;
				double value = 0.0;
				int num3 = 0;
				for (int num4 = 0; num4 < list.Count; num4++)
				{
					int uploads = CoverBitmaps.Uploads;
					long timestamp = Stopwatch.GetTimestamp();
					desktopSceneController.SetArtwork(list[num4]);
					double totalMilliseconds = Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds;
					GpuDone(g);
					double totalMilliseconds2 = Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds;
					if (num4 == 0)
					{
						value = totalMilliseconds2;
						continue;
					}
					num3 += CoverBitmaps.Uploads - uploads;
					num += totalMilliseconds;
					num2 += totalMilliseconds2;
				}
				int num5 = list.Count - 1;
				say($"desktop scene {hostStyle.ToString().ToLowerInvariant()}: a new cover, {item}x{item2} at {item3:0.##}x, UI thread", num / (double)num5, null);
				say($"desktop scene {hostStyle.ToString().ToLowerInvariant()}: a new cover, {item}x{item2} at {item3:0.##}x, with the GPU", num2 / (double)num5, $"first {value:F1} ms, {(double)num3 / (double)num5:0.#} upload(s) of the cover");
				desktopSceneController.Dispose();
				containerVisual.Dispose();
			}
		}
		int count = CoverBitmaps.Count;
		list.Clear();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		Artwork artwork2 = BigCover(300);
		Artwork next = new Artwork
		{
			Key = "perf-cover-next",
			Width = artwork2.Width,
			Height = artwork2.Height,
			Pixels = artwork2.Pixels
		};
		long timestamp2 = Stopwatch.GetTimestamp();
		using (g.Surface(new Vector2(8f, 8f), delegate(ID2D1DeviceContext ctx)
		{
			CoverBitmaps.For(ctx, next);
		}, "perf"))
		{
		}
		double totalMilliseconds3 = Stopwatch.GetElapsedTime(timestamp2).TotalMilliseconds;
		GC.KeepAlive(next);
		say("the next cover, the old ones let go", totalMilliseconds3, $"cover bitmaps kept: {count} before, {CoverBitmaps.Count} after");
	}

	private static void GpuDone(Graphics g)
	{
		ID3D11DeviceContext immediateContext = g.D3D.ImmediateContext;
		using ID3D11Query iD3D11Query = g.D3D.CreateQuery(new QueryDescription(QueryType.Event));
		immediateContext.End(iD3D11Query);
		immediateContext.Flush();
		while (!immediateContext.IsDataAvailable(iD3D11Query))
		{
			Thread.Sleep(0);
		}
	}

	private static void PerfStops(Graphics g, Action<string> say)
	{
		perfCompositor = g.Compositor;
		say("");
		say("General -> Performance: frames a second presented / left out as the same, processor ms a second");
		using (AutoResetEvent removed = new AutoResetEvent(initialState: false))
		{
			using GlowDevice glowDevice = new GlowDevice(removed);
			say("glow device: Direct3D's device-removed event " + (glowDevice.Watched ? "registered" : "not available (a look every 5 s while asleep)"));
		}
		List<string> list = new List<string>();
		Measure(Performance.Best, PerfWarm, list.Add);
		PerformanceStop[] stops = Performance.Stops;
		foreach (PerformanceStop performanceStop in stops)
		{
			say($"-- {performanceStop}");
			Measure(Performance.For(performanceStop), PerfRun, say);
		}
		Performance.Use(null);
	}

	private static void Measure(PerformanceBudget budget, TimeSpan run, Action<string> say)
	{
		(string, GlowStyle, GlowMotion)[] array = new(string, GlowStyle, GlowMotion)[2]
		{
			("glow: rim, following the music (a beat each 0.5 s)", GlowStyle.Rim, GlowMotion.Music),
			("glow: edges, steady", GlowStyle.Edges, GlowMotion.Steady)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (text, style, motion) = array[i];
			try
			{
				say(Line(text, GlowRun(budget, style, motion, run)));
			}
			catch (Exception ex)
			{
				say(text + ": " + ex.Message);
			}
		}
		(string, LyricsStyle, LyricsBackdrop)[] array2 = new(string, LyricsStyle, LyricsBackdrop)[3]
		{
			("lyrics: Big Words on black (desktop / Melora Lock)", LyricsStyle.BigWords, LyricsBackdrop.Black),
			("lyrics: Big Words on Aura", LyricsStyle.BigWords, LyricsBackdrop.Aura),
			("lyrics: Lines (the cover, soft)", LyricsStyle.Lines, LyricsBackdrop.Cover)
		};
		for (int i = 0; i < array2.Length; i++)
		{
			var (text2, style2, backdrop) = array2[i];
			try
			{
				say(Line(text2, LyricsRun(budget, style2, backdrop, run)));
			}
			catch (Exception ex2)
			{
				say(text2 + ": " + ex2.Message);
			}
		}
	}

	private static string Line(string name, (double Presented, double Skipped, double CpuMs) r, string? more = null)
	{
		return $"{name,-58} {r.Presented,5:F1} fps  {r.Skipped,5:F1} same  {r.CpuMs,6:F1} ms/s{((more == null) ? "" : ("  " + more))}";
	}

	private static string Line(string name, (double Presented, double Skipped, double CpuMs, string? More) r)
	{
		return Line(name, (Presented: r.Presented, Skipped: r.Skipped, CpuMs: r.CpuMs), r.More);
	}

	private static (double, double, double, string?) GlowRun(PerformanceBudget budget, GlowStyle style, GlowMotion motion, TimeSpan run)
	{
		using GlowDevice glowDevice = new GlowDevice();
		using GlowSurface glowSurface = new GlowSurface(perfCompositor, glowDevice, 1920, 1080);
		using PerfPacer perfPacer = new PerfPacer();
		GlowDynamics glowDynamics = new GlowDynamics();
		Rgb fallback = GlowColors.Fallback;
		Rgb second = GlowColors.Neighbour(GlowColors.Fallback);
		Stopwatch stopwatch = Stopwatch.StartNew();
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = double.NaN;
		int num5 = 0;
		int num6 = 0;
		GlowFrame? onScreen = null;
		bool onScreenSettled = false;
		TimeSpan totalProcessorTime = Process.GetCurrentProcess().TotalProcessorTime;
		while (stopwatch.Elapsed < run)
		{
			double num7 = budget.GlowFrameSeconds - (stopwatch.Elapsed.TotalSeconds - num2);
			if (num7 > 0.0005)
			{
				perfPacer.Sleep(num7);
			}
			num2 = stopwatch.Elapsed.TotalSeconds;
			double totalSeconds = stopwatch.Elapsed.TotalSeconds;
			if (motion == GlowMotion.Music && totalSeconds >= num3)
			{
				glowDynamics.Beat(0.8);
				num3 = totalSeconds + 0.5;
			}
			if (glowDynamics.Dark(style) && motion == GlowMotion.Music)
			{
				num = totalSeconds;
				continue;
			}
			int num8 = Math.Clamp((int)Math.Round((totalSeconds - num) * 60.0), 1, 6);
			num = totalSeconds;
			GlowFrame frame = default(GlowFrame);
			for (int i = 0; i < num8; i++)
			{
				frame = glowDynamics.Tick(style, motion, 0.35, 0.6, fallback, second);
			}
			bool flag = glowDynamics.Settled(motion);
			GlowFrameStep glowFrameStep = GlowSameFrame.Next(budget.SkipSameFrames, onScreen, onScreenSettled, in frame, flag);
			if (glowFrameStep != GlowFrameStep.Present)
			{
				num6++;
			}
			switch (glowFrameStep)
			{
			case GlowFrameStep.Sleep:
				break;
			default:
				glowSurface.Present(frame, 1.0);
				onScreen = frame;
				onScreenSettled = flag;
				num5++;
				continue;
			case GlowFrameStep.LeaveOut:
				continue;
			}
			num4 = totalSeconds;
			break;
		}
		double totalSeconds2 = run.TotalSeconds;
		TimeSpan timeSpan = Process.GetCurrentProcess().TotalProcessorTime - totalProcessorTime;
		object obj;
		if (motion == GlowMotion.Steady && onScreen.HasValue)
		{
			GlowFrame valueOrDefault = onScreen.GetValueOrDefault();
			obj = $"rests at level {valueOrDefault.Strength:F6}, wash {valueOrDefault.Wash:F6}, reach {valueOrDefault.Reach:F3} pt, {(double.IsNaN(num4) ? "never asleep" : $"asleep at {num4:F2} s")}";
		}
		else
		{
			obj = null;
		}
		string item = (string)obj;
		return ((double)num5 / totalSeconds2, (double)num6 / totalSeconds2, timeSpan.TotalMilliseconds / totalSeconds2, item);
	}

	private static (double, double, double) LyricsRun(PerformanceBudget budget, LyricsStyle style, LyricsBackdrop backdrop, TimeSpan run)
	{
		IReadOnlyList<LyricWord> words = WordDemo.Words;
		Artwork art = BigCover(640);
		LyricsBackdrop effective = LyricsLook.Effective(style, backdrop);
		WordInks inks = WordInks.Current(LyricsScene.Palette(art), -1, effective);
		Stopwatch started = Stopwatch.StartNew();
		double from = words[3].Start;
		Performance.Use(new MeloraSettings
		{
			Performance = Performance.Raw(budget.Stop)
		});
		LyricsStage lyricsStage = LyricsStage.TryCreate(Frame, 1920, 1080) ?? throw new InvalidOperationException("no lyrics engine");
		try
		{
			Thread.Sleep(400);
			(int Presented, int Skipped) frames = lyricsStage.Frames;
			int item = frames.Presented;
			int item2 = frames.Skipped;
			TimeSpan totalProcessorTime = Process.GetCurrentProcess().TotalProcessorTime;
			Stopwatch stopwatch = Stopwatch.StartNew();
			Thread.Sleep(run);
			TimeSpan timeSpan = Process.GetCurrentProcess().TotalProcessorTime - totalProcessorTime;
			(int Presented, int Skipped) frames2 = lyricsStage.Frames;
			int item3 = frames2.Presented;
			int item4 = frames2.Skipped;
			double totalSeconds = stopwatch.Elapsed.TotalSeconds;
			return ((double)(item3 - item) / totalSeconds, (double)(item4 - item2) / totalSeconds, timeSpan.TotalMilliseconds / totalSeconds);
		}
		finally
		{
			lyricsStage.Dispose();
		}
		LyricsFrame? Frame()
		{
			return new LyricsFrame(new LyricsScene(words, from + started.Elapsed.TotalSeconds, 0.56, style, inks, Pictures: true, effective, art, 0.0, 0.35f, 0.15f, 0.55f, CoverInWords: false), Running: true);
		}
	}

	[DllImport("user32.dll")]
	private static extern bool SetCursorPos(int x, int y);

	private static async Task Smooth(Graphics g, string folder)
	{
		StringBuilder report = new StringBuilder();
		DisplayClock.Refresh? refresh = DisplayClock.Read();
		double period = refresh?.Period ?? (1.0 / 60.0);
		object line;
		if (refresh.HasValue)
		{
			DisplayClock.Refresh valueOrDefault = refresh.GetValueOrDefault();
			line = $"display: {valueOrDefault.Hz:F2} Hz, a refresh every {valueOrDefault.Period * 1000.0:F3} ms (DWM)";
		}
		else
		{
			line = "display: DWM gave no refresh rate; 60 Hz assumed";
		}
		Say((string)line);
		Say("");
		Say("lyrics stage, 1920x1080, a song of new words (each word drawn into a texture the first time it's sung)");
		Say("  intervals between presented frames in ms; late: more than half a frame over the frame's time;");
		Say("  on time: within 1.5 ms of it; work: one frame's own time on the stage's thread");
		SmoothLyrics(Performance.Best, LyricsStyle.Stars, TimeSpan.FromSeconds(1L), period, "warm", delegate
		{
		});
		(string, PerformanceBudget, LyricsStyle, LyricsStatus, bool)[] array = new(string, PerformanceBudget, LyricsStyle, LyricsStatus, bool)[9]
		{
			("big words on black, Max (desktop pacing)", Performance.Max, LyricsStyle.BigWords, LyricsStatus.Synced, true),
			("stars on black, Best (the owner's)", Performance.Best, LyricsStyle.Stars, LyricsStatus.Synced, false),
			("big words on black, Best", Performance.Best, LyricsStyle.BigWords, LyricsStatus.Synced, false),
			("metro on black, Best", Performance.Best, LyricsStyle.Metro, LyricsStatus.Synced, false),
			("metro on black, Balanced", Performance.Balanced, LyricsStyle.Metro, LyricsStatus.Synced, false),
			("stars on black, Light", Performance.Light, LyricsStyle.Stars, LyricsStatus.Synced, false),
			("big words on black, Balanced", Performance.Balanced, LyricsStyle.BigWords, LyricsStatus.Synced, false),
			("lines on black, Balanced (Melora Lock)", Performance.Balanced, LyricsStyle.Lines, LyricsStatus.Synced, false),
			("not timed, stars on black, Best", Performance.Best, LyricsStyle.Stars, LyricsStatus.Plain, false)
		};
		for (int num = 0; num < array.Length; num++)
		{
			var (text, budget, style, status, desktopLike) = array[num];
			try
			{
				SmoothLyrics(budget, style, TimeSpan.FromSeconds(8L), period, text, Say, status, desktopLike);
			}
			catch (Exception ex)
			{
				Say(text + ": " + ex.Message);
			}
		}
		Performance.Use(null);
		Say("");
		try
		{
			await SmoothIsland(g, Say);
		}
		catch (Exception value)
		{
			Say($"island: {value}");
		}
		File.WriteAllText(Path.Combine(folder, "smooth.txt"), report.ToString());
		Console.WriteLine("wrote " + Path.Combine(folder, "smooth.txt"));
		void Say(string value2)
		{
			Console.WriteLine(value2);
			report.AppendLine(value2);
		}
	}

	private static IReadOnlyList<LyricWord> FreshSong()
	{
		Random random = new Random(5);
		string[] parts = new string[16]
		{
			"la", "mor", "ni", "vel", "sta", "ri", "on", "ka", "be", "lu",
			"sen", "da", "tho", "wi", "gra", "pe"
		};
		HashSet<string> hashSet = new HashSet<string>();
		List<LyricLine> list = new List<LyricLine>();
		for (int i = 0; i < 16; i++)
		{
			List<string> list2 = new List<string>();
			while (list2.Count < 5)
			{
				string item = string.Concat(from _ in Enumerable.Range(0, random.Next(1, 4))
					select parts[random.Next(parts.Length)]);
				if (hashSet.Add(item))
				{
					list2.Add(item);
				}
			}
			list.Add(new LyricLine(i, 0.4 + (double)i * 3.3, string.Join(' ', list2)));
		}
		return WordTiming.Words(list);
	}

	private static void SmoothLyrics(PerformanceBudget budget, LyricsStyle style, TimeSpan run, double period, string name, Action<string> say, LyricsStatus status = LyricsStatus.Synced, bool desktopLike = false)
	{
		IReadOnlyList<LyricWord> readOnlyList = FreshSong();
		IReadOnlyList<LyricWord> readOnlyList3;
		if (status != LyricsStatus.Synced)
		{
			IReadOnlyList<LyricWord> readOnlyList2 = Array.Empty<LyricWord>();
			readOnlyList3 = readOnlyList2;
		}
		else
		{
			readOnlyList3 = readOnlyList;
		}
		IReadOnlyList<LyricWord> words = readOnlyList3;
		LyricsBackdrop effective = LyricsLook.Effective(style, LyricsBackdrop.Black);
		WordInks inks = WordInks.Current(LyricsScene.Palette(null), -1, effective);
		Stopwatch started = Stopwatch.StartNew();
		double from = readOnlyList[3].Start - 0.3;
		Performance.Use(new MeloraSettings
		{
			Performance = Performance.Raw(budget.Stop)
		});
		LyricsStage lyricsStage = LyricsStage.TryCreate(Frame, 1920, 1080) ?? throw new InvalidOperationException("no lyrics engine");
		// Desktop-like runs take the SkipIdentical pacing path the real desktop
		// words stage uses; with MELORA_SMOOTH_WIGGLE=1 the cursor also circles
		// for the whole run, exercising the pointer-moving pacing branch.
		lyricsStage.SkipIdentical = desktopLike;
		LyricsStage.FrameTimes frameTimes = new LyricsStage.FrameTimes();
		try
		{
			lyricsStage.Timing = frameTimes;
			TimeSpan totalProcessorTime = Process.GetCurrentProcess().TotalProcessorTime;
			Stopwatch stopwatch = Stopwatch.StartNew();
			ManualResetEventSlim? stopWiggle = null;
			Thread? wiggleThread = null;
			if (desktopLike && Environment.GetEnvironmentVariable("MELORA_SMOOTH_WIGGLE") == "1")
			{
				stopWiggle = new ManualResetEventSlim(false);
				ManualResetEventSlim capturedStop = stopWiggle;
				wiggleThread = new Thread((ThreadStart)delegate
				{
					double t = 0.0;
					while (!capturedStop.IsSet)
					{
						SetCursorPos(960 + (int)(300.0 * Math.Cos(t)), 540 + (int)(200.0 * Math.Sin(t)));
						t += 0.04;
						Thread.Sleep(2);
					}
				})
				{
					IsBackground = true
				};
				wiggleThread.Start();
			}
			Thread.Sleep(run);
			stopWiggle?.Set();
			wiggleThread?.Join(1000);
			stopWiggle?.Dispose();
			TimeSpan timeSpan = Process.GetCurrentProcess().TotalProcessorTime - totalProcessorTime;
			lyricsStage.Timing = null;
			double totalSeconds = stopwatch.Elapsed.TotalSeconds;
			(long At, double WorkMs, double Step, double TargetMs, bool Skipped)[] array = frameTimes.Take();
			say($"-- {name}: {(double)array.Count(((long At, double WorkMs, double Step, double TargetMs, bool Skipped) f) => !f.Skipped) / totalSeconds:F1} frames a second presented, processor {timeSpan.TotalMilliseconds / totalSeconds:F1} ms a second");
			say(Intervals("  moving words", array, period, moving: true));
			say(Intervals("  words standing", array, period, moving: false));
			double[] array2 = (from f in array
				where !f.Skipped && f.Step > 0.0
				select f.Step * 1000.0).ToArray();
			double refreshMs = period * 1000.0;
			if (array2.Length != 0)
			{
				say($"  scene steps: mean {array2.Average():F2} ms, on whole refreshes (within 0.05 ms) {100.0 * (double)array2.Count((double v) => Math.Abs(v - Math.Round(v / refreshMs) * refreshMs) < 0.05) / (double)array2.Length:F1}%");
			}
			double[] array3 = (from f in array
				where !f.Skipped
				select f.WorkMs into v
				orderby v
				select v).ToArray();
			if (array3.Length != 0)
			{
				say($"  work: mean {array3.Average():F2}  p99 {Pct(array3, 0.99):F2}  max {array3[^1]:F2} ms; longer than a refresh: {array3.Count((double v) => v > period * 1000.0)}");
			}
			List<double> list = new List<double>();
			for (int num = 1; num < array.Length; num++)
			{
				(long, double, double, double, bool) tuple = array[num - 1];
				if (tuple.Item5 && !(tuple.Item4 < 0.0))
				{
					double num2 = Math.Max(1.0, Math.Round(tuple.Item4 / refreshMs)) * refreshMs;
					list.Add((double)(array[num].Item1 - tuple.Item1) * 1000.0 / (double)Stopwatch.Frequency - num2);
				}
			}
			if (list.Count > 0)
			{
				double[] array4 = list.OrderBy((double v) => v).ToArray();
				say($"  left out {array.Count(((long At, double WorkMs, double Step, double TargetMs, bool Skipped) f) => f.Skipped)}; the frame after one, later than meant: mean {array4.Average():F2}  p99 {Pct(array4, 0.99):F2}  max {array4[^1]:F2} ms");
			}
		}
		finally
		{
			lyricsStage.Dispose();
		}
		LyricsFrame? Frame()
		{
			return new LyricsFrame(new LyricsScene(words, from + started.Elapsed.TotalSeconds, 0.56, style, inks, Pictures: true, effective, null, 0.0, 0.35f, 0.15f, 0.55f, CoverInWords: false)
			{
				Status = status
			}, Running: true);
		}
	}

	private static string Intervals(string name, (long At, double WorkMs, double Step, double TargetMs, bool Skipped)[] frames, double period, bool moving)
	{
		List<(double Ms, double Meant)> list = new List<(double, double)>();
		double num = period * 1000.0;
		for (int i = 1; i < frames.Length; i++)
		{
			if (frames[i].Skipped)
			{
				continue;
			}
			double item = frames[i - 1].TargetMs;
			if (!(item < 0.0) && item <= 17.0 == moving)
			{
				double item2 = Math.Max(item, num);
				if (item > 0.0)
				{
					item2 = Math.Max(1.0, Math.Round(item / num)) * num;
				}
				list.Add(((double)(frames[i].At - frames[i - 1].At) * 1000.0 / (double)Stopwatch.Frequency, item2));
			}
		}
		if (list.Count < 2)
		{
			return name + ": none";
		}
		double[] array = (from v in list
			select v.Ms into v
			orderby v
			select v).ToArray();
		double mean = array.Average();
		double value = Math.Sqrt(array.Sum((double v) => (v - mean) * (v - mean)) / (double)array.Length);
		int num2 = list.Count<(double, double)>(((double Ms, double Meant) v) => v.Ms > v.Meant * 1.5);
		int num3 = list.Count<(double, double)>(((double Ms, double Meant) v) => Math.Abs(v.Ms - v.Meant) <= 1.5);
		return $"{name,-18} n {list.Count,4}  meant {list.Average<(double, double)>(((double Ms, double Meant) v) => v.Meant),6:F2}  mean {mean,6:F2}  p50 {Pct(array, 0.5),6:F2}  p95 {Pct(array, 0.95),6:F2}  p99 {Pct(array, 0.99),6:F2}  max {array[^1],6:F2}  sd {value,5:F2}  late {num2,3} ({100.0 * (double)num2 / (double)list.Count,4:F1}%)  on time {100.0 * (double)num3 / (double)list.Count,5:F1}%";
	}

	private static double Pct(double[] sorted, double p)
	{
		return sorted[Math.Clamp((int)Math.Ceiling(p * (double)sorted.Length) - 1, 0, sorted.Length - 1)];
	}

	private static async Task SmoothIsland(Graphics g, Action<string> say)
	{
		NotchGeometry geometry;
		IslandState state;
		Stopwatch clock;
		using (Fonts fonts = new Fonts(g.DWrite))
		{
			Compositor compositor = g.Compositor;
			geometry = NotchGeometry.For(1920.0, IslandShapeChoice.Classic);
			state = NewState();
			clock = Stopwatch.StartNew();
			IslandVisual island = new IslandVisual(compositor, 760f, 240f, geometry, IslandMode.Closed);
			Painter paint = new Painter(g, fonts)
			{
				Scale = 1f
			};
			IslandView view = new IslandView(island, paint, geometry, state, Now)
			{
				PositionAt = (double _) => 42.0
			};
			view.SetTrack(Track.Demo);
			view.SetArtwork(DemoCover.Make(g, fonts));
			IslandMode mode = state.Mode;
			Dictionary<string, double> dictionary = view.Targets(mode, SizeOf(mode));
			island.Set(dictionary);
			view.ModeChanged(mode, animated: false);
			Dictionary<string, SpringValue> mirror = dictionary.ToDictionary((KeyValuePair<string, double> kv) => kv.Key, (KeyValuePair<string, double> kv) => new SpringValue(kv.Value));
			(string Name, Action<IslandState> Set, Spring Spring)[] steps = new(string, Action<IslandState>, Spring)[5]
			{
				("closed -> peek", delegate(IslandState s)
				{
					s.Hovered = true;
				}, Melora.Island.Island.Peek),
				("peek -> open (compact player)", delegate(IslandState s)
				{
					s.Open = true;
				}, Melora.Island.Island.Open),
				("open -> closed", delegate(IslandState s)
				{
					s.Open = false;
					s.Hovered = false;
				}, Melora.Island.Island.Close),
				("closed -> big island open", delegate(IslandState s)
				{
					s.BigStyle = true;
					s.Hovered = true;
					s.Open = true;
				}, Melora.Island.Island.Open),
				("big island -> closed", delegate(IslandState s)
				{
					s.Open = false;
					s.Hovered = false;
				}, Melora.Island.Island.Close)
			};
			say("island state changes (IslandWindow.Apply): UI thread ms from the spring's start to the commit");
			say("  (the spring's key frames, then the content's layer), and how far a change 0.1 s later jumps for it");
			Dictionary<string, List<(double Spring, double Layer, double Jump)>> warm = steps.ToDictionary(((string Name, Action<IslandState> Set, Spring Spring) s) => s.Name, ((string Name, Action<IslandState> Set, Spring Spring) _) => new List<(double, double, double)>());
			for (int pass = 0; pass < 3; pass++)
			{
				(string Name, Action<IslandState> Set, Spring Spring)[] array = steps;
				for (int num = 0; num < array.Length; num++)
				{
					(string Name, Action<IslandState> Set, Spring Spring) step = array[num];
					step.Set(state);
					IslandMode mode2 = state.Mode;
					Dictionary<string, double> targets = view.Targets(mode2, SizeOf(mode2));
					long timestamp = Stopwatch.GetTimestamp();
					double num2 = Now();
					island.Animate(targets, step.Spring, num2);
					long timestamp2 = Stopwatch.GetTimestamp();
					view.ModeChanged(mode2, animated: true);
					long timestamp3 = Stopwatch.GetTimestamp();
					double springMs = (double)(timestamp2 - timestamp) * 1000.0 / (double)Stopwatch.Frequency;
					double layerMs = (double)(timestamp3 - timestamp2) * 1000.0 / (double)Stopwatch.Frequency;
					double passEnd = num2 + (double)(timestamp3 - timestamp) / (double)Stopwatch.Frequency;
					await Task.Delay(450);
					double lastStart = island.LastStart;
					double num3 = Math.Max(0.0, passEnd - lastStart);
					double num4 = 0.0;
					foreach (var (key, num6) in targets)
					{
						if (!mirror.TryGetValue(key, out var value))
						{
							mirror[key] = new SpringValue(num6);
							continue;
						}
						value.Retarget(num6, step.Spring, lastStart);
						num4 = Math.Max(num4, Math.Abs(value.Value(lastStart + 0.1) - value.Value(lastStart + 0.1 - num3)));
					}
					if (pass == 0)
					{
						say($"  first  {step.Name,-30} spring {springMs,6:F2}  layer {layerMs,7:F2} ms  jump {num4,5:F2} DIPs");
					}
					else
					{
						warm[step.Name].Add((springMs, layerMs, num4));
					}
				}
			}
			(string, Action<IslandState>, Spring)[] array2 = steps;
			for (int num7 = 0; num7 < array2.Length; num7++)
			{
				(string, Action<IslandState>, Spring) tuple = array2[num7];
				List<(double, double, double)> source = warm[tuple.Item1];
				say($"  later  {tuple.Item1,-30} spring {source.Average<(double, double, double)>(((double Spring, double Layer, double Jump) v) => v.Spring),6:F2}  layer {source.Average<(double, double, double)>(((double Spring, double Layer, double Jump) v) => v.Layer),7:F2} ms  jump {source.Average<(double, double, double)>(((double Spring, double Layer, double Jump) v) => v.Jump),5:F2} DIPs");
			}
			state.BigStyle = true;
			state.Hovered = true;
			state.Open = true;
			IslandMode mode3 = state.Mode;
			island.Set(view.Targets(mode3, SizeOf(mode3)));
			view.ModeChanged(mode3, animated: false);
			view.UpdateProgress();
			long timestamp4 = Stopwatch.GetTimestamp();
			for (int num8 = 0; num8 < 20; num8++)
			{
				view.UpdateProgress();
			}
			say($"  big island's line, its once-a-second update (UpdateProgress): {(double)(Stopwatch.GetTimestamp() - timestamp4) * 1000.0 / (double)Stopwatch.Frequency / 20.0:F2} ms");
		}
		double Now()
		{
			return clock.Elapsed.TotalSeconds;
		}
		Melora.Island.Size SizeOf(IslandMode m)
		{
			return Melora.Island.Island.Size(geometry.NotchSize, m, state.PickerRows, state.BigTab, state.Bare);
		}
	}

	private static async Task TrayIcons(Graphics graphics, string folder)
	{
		using Fonts fonts = new Fonts(graphics.DWrite);
		int[] array = new int[4] { 16, 20, 24, 32 };
		foreach (int size in array)
		{
			bool[] array2 = new bool[2] { false, true };
			foreach (bool light in array2)
			{
				string theme = (light ? "light" : "dark");
				await SaveIcon(TrayGlyphs.MusicNotePixels(graphics, fonts, size, light), size, light, Path.Combine(folder, $"tray-mixer-{size}-{theme}.png"));
				await SaveIcon(Vinyl(size, light), size, light, Path.Combine(folder, $"tray-record-{size}-{theme}.png"));
			}
		}
		Console.WriteLine("tray icons → " + folder);
	}

	private static byte[] Vinyl(int size, bool light)
	{
		byte[] array = new byte[size * size * 4];
		byte b = (byte)(light ? 26 : byte.MaxValue);
		double num = 1.0 / (double)size;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				double num2 = 0.0;
				for (int k = 0; k < 16; k++)
				{
					num2 += VinylGlyph.Coverage(((double)j + ((double)(k % 4) + 0.5) / 4.0) * num, ((double)i + ((double)(k / 4) + 0.5) / 4.0) * num, num);
				}
				byte b2 = (byte)Math.Round(num2 / 16.0 * 255.0);
				byte b3 = (byte)(b * b2 / 255);
				int num3 = (i * size + j) * 4;
				array[num3] = (array[num3 + 1] = (array[num3 + 2] = b3));
				array[num3 + 3] = b2;
			}
		}
		return array;
	}

	private static async Task SaveIcon(byte[] bgra, int size, bool light, string path)
	{
		string path2 = path;
		await File.WriteAllBytesAsync(path2, await new Artwork
		{
			Key = path,
			Width = size,
			Height = size,
			Pixels = bgra
		}.EncodePngAsync());
		int num = size * 8;
		byte[] array = new byte[num * num * 4];
		byte b = (byte)(light ? 238 : 16);
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num2 = (i / 8 * size + j / 8) * 4;
				int num3 = (i * num + j) * 4;
				int num4 = bgra[num2 + 3];
				for (int k = 0; k < 3; k++)
				{
					array[num3 + k] = (byte)(bgra[num2 + k] + b * (255 - num4) / 255);
				}
				array[num3 + 3] = byte.MaxValue;
			}
		}
		path2 = path.Replace(".png", "-8x.png");
		await File.WriteAllBytesAsync(path2, await new Artwork
		{
			Key = path + "8x",
			Width = num,
			Height = num,
			Pixels = array
		}.EncodePngAsync());
	}

	private static async Task TrialNoticePictures(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		(string, TrialNoticeKind, bool, double, string, bool)[] array = new(string, TrialNoticeKind, bool, double, string, bool)[11]
		{
			("last-day", TrialNoticeKind.LastDay, false, 1.0, null, false),
			("over", TrialNoticeKind.Over, false, 1.0, null, false),
			("glass-last-day", TrialNoticeKind.LastDay, true, 1.0, null, false),
			("glass-over", TrialNoticeKind.Over, true, 1.0, null, false),
			("over-scale-085", TrialNoticeKind.Over, false, 0.85, null, false),
			("over-scale-120", TrialNoticeKind.Over, false, 1.2, null, false),
			("glass-last-day-scale-120", TrialNoticeKind.LastDay, true, 1.2, null, false),
			("over-hover-buy", TrialNoticeKind.Over, false, 1.0, "trial.buy", false),
			("over-hover-code", TrialNoticeKind.Over, true, 1.0, "trial.code", false),
			("last-day-hover-close", TrialNoticeKind.LastDay, false, 1.0, "trial.close", false),
			("last-day-over-music", TrialNoticeKind.LastDay, false, 1.0, null, true)
		};
		(string name, TrialNoticeKind kind, bool glass, double scale, string? hover, bool music)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			(string, TrialNoticeKind, bool, double, string, bool) tuple = array2[i];
			string name = tuple.Item1;
			TrialNoticeKind kind = tuple.Item2;
			bool glass = tuple.Item3;
			double scale = tuple.Item4;
			string hover = tuple.Item5;
			bool music = tuple.Item6;
			bool[] array3 = new bool[2] { false, true };
			foreach (bool flag in array3)
			{
				IslandState islandState = NewState();
				islandState.HasMusic = music;
				islandState.TrialNotice = kind;
				islandState.Scale = scale;
				IslandShapeChoice shape = (flag ? IslandShapeChoice.Floating : IslandShapeChoice.Classic);
				float num = 560f;
				float num2 = (flag ? 240 : 220);
				ContainerVisual scene = Scene(g, fonts, num, num2, NotchGeometry.For(num, shape), islandState, music ? Track.Demo : null, null, flag ? 24 : 0, glass, delegate(IslandView v)
				{
					HoverOn(v, hover);
				});
				await Save(g, scene, (int)num, (int)num2, Path.Combine(folder, (flag ? "floating" : "notch") + "-trial-" + name + ".png"));
			}
		}
	}

	static RenderCli()
	{
		List<string> list = new List<string>();
		list.Add("--render-notch");
		list.Add("--render-type");
		list.Add("--render-words");
		list.Add("--render-lock");
		list.Add("--render-bare-card");
		list.Add("--render-cover-drag");
		list.Add("--render-perf");
		list.Add("--render-jamtest");
		list.Add("--render-smooth");
		list.AddRange(SceneRenders.Flags);
		list.AddRange(M9Flags);
		list.Add("--render-tray");
		list.Add("--render-hardware");
		list.Add("--render-trial-notice");
		list.Add("--render-live");
		list.Add("--render-enlarge");
		list.Add("--render-glass");
		list.Add("--render-wallpaper-fx");
		list.Add("--render-desktop-player");
		list.Add("--render-previews");
		Flags = list.ToArray();
		pictureScale = 2f;
		DemoHardware = new HardwareSnapshot
		{
			Cpu = 23.0,
			Gpu = 41.0,
			GpuTemperature = 54.0,
			Ram = 62.0,
			RamUsed = 10630044057uL,
			RamTotal = 17071734784uL,
			Disk = 7.0,
			Down = 1258291.2,
			Up = 86016.0
		};
		leyStills = new Dictionary<string, Artwork>(StringComparer.OrdinalIgnoreCase);
		Moods = new Action<TypingSpeedModel>[8]
		{
			delegate(TypingSpeedModel m)
			{
				m.Pose(64, 87, typing: false, onPace: false, newBest: false, lifted: false, music: false, sleepy: false, 1.25, -0.5);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(58, 87, typing: true);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(80, 87, typing: true);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(95, 87, typing: true, onPace: true);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(95, 95, typing: false, onPace: false, newBest: true, lifted: false, music: false, sleepy: false, 0.0, 0.0, 99.65);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(64, 87, typing: false, onPace: false, newBest: false, lifted: false, music: false, sleepy: true);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(64, 87, typing: false, onPace: false, newBest: false, lifted: false, music: true);
			},
			delegate(TypingSpeedModel m)
			{
				m.Pose(null, 0, typing: false, onPace: false, newBest: false, lifted: true);
			}
		};
		PerfRun = TimeSpan.FromSeconds(5L);
		PerfWarm = TimeSpan.FromSeconds(1L);
	}
}
