using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Melora.Audio;
using Melora.Displays;
using Melora.Ipc;
using Melora.Keys;
using Melora.Launch;
using Melora.Localization;
using Melora.Media;
using Melora.Platform;
using Melora.Settings;
using Melora.Ui.Gallery;
using Melora.Wallpapers;
using Melora.Taskbar;
using Melora.Ui.Mini;
using Melora.Ui.Sheets;
using Melora.Updates;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Melora.Ui;

internal static class RenderCli
{
	private delegate bool EnumProc(nint h, nint data);

	private sealed record MiniPose(string Name, bool Dark, MiniShell.Page Page, string Theme = "album", LicenceState? Licence = null, string? Spot = null, int? Step = null, Action<MeloraSettings>? Set = null, DisplayInfo[]? Screens = null, double? Height = null, double? Width = null, string? Search = null, bool Open = false);

	private sealed class Stage
	{
		private const int OffScreen = -32000;

		private readonly Window window = new Window
		{
			Title = "Melora render"
		};

		private readonly Grid shot = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};

		private readonly Grid frame = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top
		};

		private readonly ScaleTransform zoom = new ScaleTransform();

		private double width;

		private double height;

		public Stage()
		{
			if (window.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
			{
				overlappedPresenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
				overlappedPresenter.IsResizable = false;
				overlappedPresenter.IsMaximizable = false;
				overlappedPresenter.IsMinimizable = false;
			}
			window.AppWindow.IsShownInSwitchers = false;
			frame.RenderTransform = zoom;
			frame.UseLayoutRounding = false;
			shot.Children.Add(frame);
			Grid content = new Grid
			{
				Children = { (UIElement)shot }
			};
			window.Content = content;
			Move(256, 256);
			window.AppWindow.Show(activateWindow: false);
		}

		private void Move(int w, int h)
		{
			window.AppWindow.MoveAndResize(new RectInt32(-32000, -32000, w, h));
		}

		public async Task Ready()
		{
			for (int i = 0; i < 100; i++)
			{
				if (!(shot.XamlRoot == null))
				{
					break;
				}
				await Task.Delay(50);
			}
			if (shot.XamlRoot == null)
			{
				throw new InvalidOperationException("the off-screen window never drew its content");
			}
		}

		public async Task Show(UIElement content, double w, double? h, Brush? background)
		{
			frame.Children.Clear();
			frame.Background = background;
			frame.Width = w;
			frame.Height = h ?? double.NaN;
			frame.Children.Add(content);
			width = w;
			Fit(w, h ?? 1200.0);
			await Task.Delay(250);
			height = h ?? Math.Ceiling(frame.ActualHeight);
			frame.Height = height;
			Fit(w, height);
			await Task.Delay(100);
		}

		private void Fit(double w, double h)
		{
			double num = 2.0 / shot.XamlRoot.RasterizationScale;
			ScaleTransform scaleTransform = zoom;
			double scaleX = (zoom.ScaleY = num);
			scaleTransform.ScaleX = scaleX;
			shot.Width = w * num;
			shot.Height = h * num;
			Move((int)Math.Ceiling(2.0 * w) + 64, (int)Math.Ceiling(2.0 * h) + 64);
		}

		public async Task Save(string file, double settle = 0.8)
		{
			await Task.Delay(TimeSpan.FromSeconds(settle));
			Fit(width, height);
			await Task.Delay(50);
			RenderTargetBitmap bitmap = new RenderTargetBitmap();
			await bitmap.RenderAsync(shot);
			byte[] array = (await bitmap.GetPixelsAsync()).ToArray();
			int sw = bitmap.PixelWidth;
			int sh = bitmap.PixelHeight;
			if (sw == 0 || sh == 0)
			{
				throw new InvalidOperationException("nothing captured for " + Path.GetFileName(file));
			}
			int w = (int)Math.Round(2.0 * width);
			int h = (int)Math.Round(2.0 * height);
			byte[] pixels = new byte[w * h * 4];
			for (int i = 0; i < h; i++)
			{
				int num = Math.Min(i, sh - 1);
				for (int j = 0; j < w; j++)
				{
					int num2 = (num * sw + Math.Min(j, sw - 1)) * 4;
					int num3 = (i * w + j) * 4;
					pixels[num3] = array[num2];
					pixels[num3 + 1] = array[num2 + 1];
					pixels[num3 + 2] = array[num2 + 2];
					pixels[num3 + 3] = byte.MaxValue;
				}
			}
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
			obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)w, (uint)h, 144.0, 144.0, pixels);
			await obj.FlushAsync();
			stream.Seek(0uL);
			byte[] bytes = new byte[stream.Size];
			using (DataReader reader = new DataReader(stream))
			{
				await reader.LoadAsync((uint)stream.Size);
				reader.ReadBytes(bytes);
			}
			await File.WriteAllBytesAsync(file, bytes);
			Console.WriteLine($"wrote {file} ({w}x{h}{((sw != w || sh != h) ? $", captured {sw}x{sh}" : "")})");
		}

		public void Hide()
		{
			window.AppWindow.Hide();
		}

		public void Unhide()
		{
			window.AppWindow.Show(activateWindow: false);
		}

		public void Close()
		{
			frame.Children.Clear();
			window.Close();
		}
	}

	private struct BITMAPINFOHEADER
	{
		public int Size;

		public int Width;

		public int Height;

		public short Planes;

		public short BitCount;

		public int Compression;

		public int SizeImage;

		public int XPelsPerMeter;

		public int YPelsPerMeter;

		public int ClrUsed;

		public int ClrImportant;
	}


	private sealed class KeptPaintings : IWallpaperFiles
	{
		private readonly WallpaperFiles disk;

		private readonly List<string> _003Cids_003EP;

		public List<string> Ids => _003Cids_003EP;

		public string Library => disk.Library;

		public KeptPaintings(string root, List<string> ids)
		{
			_003Cids_003EP = ids;
			disk = new WallpaperFiles(new HttpClient(), new Uri("http://127.0.0.1:9/"), root);
		}

		public static KeptPaintings In(string root)
		{
			string cache = Path.Combine(root, "Cache", "Wallpapers");
			List<string> ids = (Directory.Exists(cache) ? (from f in Directory.GetFiles(cache, "preview-*.jpg")
				select Path.GetFileNameWithoutExtension(f).Substring("preview-".Length) into id
				where File.Exists(Path.Combine(cache, "thumb-" + id + ".jpg"))
				select id).Order<string>(StringComparer.Ordinal).ToList() : new List<string>());
			return new KeptPaintings(root, ids);
		}

		public Task<WallpaperCatalog> CatalogAsync(CancellationToken cancel = default(CancellationToken))
		{
			WallpaperCatalog wallpaperCatalog = new WallpaperCatalog();
			int num = 1;
			List<string> list = new List<string>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = "Kept";
			wallpaperCatalog.Categories = list;
			wallpaperCatalog.Items = _003Cids_003EP.Select((string id) => new Wallpaper
			{
				Id = id,
				Title = id,
				Category = "Kept"
			}).ToList();
			return Task.FromResult(wallpaperCatalog);
		}

		public Task<string> FileAsync(string kind, string id, CancellationToken cancel = default(CancellationToken))
		{
			return disk.FileAsync(kind, id, cancel);
		}
	}

	private sealed record NowPose(string Name, bool Dark, LicenceState Licence, TimeSpan? Left = null, string Theme = "album", bool Song = true, bool Cover = true, bool Long = false, bool Paused = false);

	private const int HTCLIENT = 1;

	private const int HTCAPTION = 2;

	private const int HTMINBUTTON = 8;

	private const int HTMAXBUTTON = 9;

	private const int HTCLOSE = 20;

	public static readonly string[] Flags = new string[15]
	{
		"--render-miniapp", "--render-code", "--render-update", "--render-welcome", "--render-mixer", "--render-wallpapers", "--render-gallery-memory", "--render-sheet-edges", "--render-invite", "--render-timing",
		"--render-timing-ahead", "--render-taskbar-preview", "--render-soft-edge", "--render-caption", "--render-frame"
	};

	private static readonly Dictionary<string, double> PosedPeaks = new Dictionary<string, double>
	{
		[""] = 0.7,
		["spotify"] = 0.85,
		["edge"] = 0.6,
		["discord"] = 0.0,
		["system"] = 0.4
	};

	private const string ACode = "MLRA-7Q4K-M2XP-9WRT-HB3C";

	private static readonly DisplayInfo[] TwoScreens = new DisplayInfo[2]
	{
		new DisplayInfo("\\\\.\\DISPLAY2", "LG ULTRAGEAR", 0, 0, 2560, 1440, 1.0, Main: true),
		new DisplayInfo("\\\\.\\DISPLAY1", "", 2560, 300, 1920, 1200, 1.25, Main: false, BuiltIn: true)
	};

	private static readonly DisplayInfo[] OneScreen16 = new DisplayInfo[1]
	{
		new DisplayInfo("\\\\.\\DISPLAY1", "LG ULTRAGEAR", 0, 0, 1920, 1080, 1.0, Main: true)
	};

	private static readonly DisplayInfo[] OneScreen = new DisplayInfo[1]
	{
		new DisplayInfo("\\\\.\\DISPLAY1", "LG ULTRAGEAR", 0, 0, 2560, 1440, 1.0, Main: true)
	};

	private static readonly DisplayInfo[] OwnersDesk = new DisplayInfo[2]
	{
		new DisplayInfo("\\\\.\\DISPLAY2", "DELL P2419H", -1920, 0, 1920, 1080, 1.0, Main: false),
		new DisplayInfo("\\\\.\\DISPLAY1", "LG ULTRAGEAR", 0, 0, 2560, 1440, 1.0, Main: true)
	};

	private static readonly DisplayInfo[] ThreeScreens = new DisplayInfo[3]
	{
		new DisplayInfo("\\\\.\\DISPLAY3", "DELL U2720Q", -2560, 0, 2560, 1440, 1.25, Main: false),
		new DisplayInfo("\\\\.\\DISPLAY2", "LG ULTRAGEAR", 0, 0, 2560, 1440, 1.0, Main: true),
		new DisplayInfo("\\\\.\\DISPLAY4", "BenQ GW2780", 2560, -260, 1080, 1920, 1.0, Main: false)
	};

	private static async Task<bool> Caption(string folder)
	{
		Directory.CreateDirectory(folder);
		string file = Path.Combine(folder, "caption.txt");
		File.Delete(file);
		App app = (App)Application.Current;
		MiniWindow mini = app.PoseMini();
		UiMessage uiMessage = State();
		uiMessage.Settings.Other = new Dictionary<string, JsonElement> { ["miniTourSeen"] = JsonSerializer.SerializeToElement(value: true) };
		App.Pose(uiMessage);
		mini.OpenOffScreen();
		await mini.Shell.Taking;
		await Task.Delay(800);
		nint hwnd = WindowNative.GetWindowHandle(mini);
		double scale = mini.Shell.XamlRoot?.RasterizationScale ?? 1.0;
		AppWindowTitleBar bar = mini.AppWindow.TitleBar;
		InputNonClientPointerSource nonClient = InputNonClientPointerSource.GetForWindowId(mini.AppWindow.Id);
		SayWindow("opened");
		EnumChildWindows(hwnd, delegate(nint child, nint _)
		{
			ShapedWindow.GetWindowRect(child, out var rect);
			Say($"child {ClassOf(child)} {rect.Right - rect.Left}x{rect.Bottom - rect.Top} at {rect.Left},{rect.Top}");
			return true;
		}, 0);
		bool ok = true;
		double button = ((bar.RightInset > 0) ? ((double)bar.RightInset / scale / 3.0) : 46.0);
		double row = mini.Shell.PoseRowHeight;
		double mid = row / 2.0;
		ok &= CheckRow("620 wide");
		if (mini.Shell.PoseFocusSearch())
		{
			mini.PoseOpeningFocus();
			bool flag = !mini.Shell.PoseSearchFocused;
			ok = ok && flag;
			Say("the search field focused, then an opening: " + (flag ? "the field let go of the keyboard" : "the field still has it â€” should have let go"));
		}
		else
		{
			Say("the search field took no focus in the window off the screen: the opening's focus not checked");
		}
		ShapedWindow.POINT point = new ShapedWindow.POINT
		{
			X = (int)Math.Round(264.0 * scale),
			Y = 1
		};
		ClientToScreen(hwnd, ref point);
		Say("the top edge: " + HitName(HitTest(hwnd, point).Hit));
		mini.AppWindow.Resize(new SizeInt32((int)Math.Round(1000.0 * scale), (int)Math.Round(700.0 * scale)));
		await Task.Delay(600);
		SayWindow("made 1000 wide");
		ok &= CheckRow("1000 wide");
		mini.AppWindow.Resize(new SizeInt32(300, 200));
		await Task.Delay(400);
		Native.RECT valueOrDefault = MiniWindow.ContentRect(hwnd).GetValueOrDefault();
		bool flag2 = valueOrDefault.Width == (int)Math.Round(620.0 * scale) && valueOrDefault.Height == (int)Math.Round(540.0 * scale);
		ok = ok && flag2;
		Say($"asked 300x200: content {valueOrDefault.Width}x{valueOrDefault.Height}{(flag2 ? "" : " â€” should be its least size")}");
		await Task.Delay(400);
		mini.Shell.PoseTour(0);
		await Task.Delay(400);
		SayWindow("under the tour");
		ok &= Check("under the tour, the title row", 264.0, mid, 1);
		ok &= Check("under the tour, the list's record", 26.0, mid, 1);
		ok &= Check("under the tour, Close", mini.Shell.ActualWidth - 0.5 * button, mid, 20);
		ok &= TourTakes("under the tour");
		mini.AppWindow.Resize(new SizeInt32((int)Math.Round(1000.0 * scale), (int)Math.Round(700.0 * scale)));
		await Task.Delay(600);
		SayWindow("under the tour, made 1000 wide");
		ok &= TourTakes("under the tour, 1000 wide");
		ok &= Check("under the tour, 1000 wide, the title row", 264.0, mid, 1);
		ok &= Check("under the tour, 1000 wide, Maximize", mini.Shell.ActualWidth - 1.5 * button, mid, 9);
		mini.AppWindow.Resize(new SizeInt32(300, 200));
		await Task.Delay(600);
		SayWindow("under the tour, back at its least");
		ok &= TourTakes("under the tour, back at its least");
		mini.Shell.PoseTourEnd();
		await Task.Delay(400);
		SayWindow("the tour gone");
		ok &= Check("the tour gone, the title row", 264.0, mid, 2);
		mini.Shell.PoseChange(delegate(MeloraSettings s)
		{
			s.MiniTheme = "white";
		});
		await Task.Delay(600);
		SayWindow("in the White look");
		ok &= Check("in the White look, the title row", 264.0, mid, 2);
		ok &= Check("in the White look, the list's record", 26.0, mid, 2);
		mini.Shell.Pose(MiniShell.Page.WallpaperEffects);
		await Task.Delay(600);
		IReadOnlyList<(double, double, double, double)> readOnlyList = mini.Shell.TitleKept();
		if (readOnlyList != null && readOnlyList.Count == 1)
		{
			(double, double, double, double) tuple = readOnlyList[0];
			double bx = tuple.Item1 + tuple.Item3 / 2.0;
			double by = tuple.Item2 + tuple.Item4 / 2.0;
			ok &= Check("Wallpaper Effects, its way back", bx, by, 1);
			ok &= Check("Wallpaper Effects, the way back's left end", tuple.Item1 + 2.0, by, 1);
			ok &= Check("Wallpaper Effects, the row right of the way back", tuple.Item1 + tuple.Item3 + 40.0, mid, 2);
			ok &= Check("Wallpaper Effects, the list's record", 26.0, mid, 2);
			bool went = mini.Shell.GoBack();
			await Task.Delay(600);
			Say("the way back taken: " + (went ? "the Desktop page" : "stayed â€” should have gone back"));
			ok = ok && went;
			ok &= Check("back on Desktop, where the way back stood", bx, by, 2);
		}
		else
		{
			Say("Wallpaper Effects: no way back in the title row â€” should be one");
			ok = false;
		}
		Say(ok ? "ok" : "FAILED");
		return ok;
		bool Check(string what, double x, double y, int expected)
		{
			ShapedWindow.POINT point2 = new ShapedWindow.POINT
			{
				X = (int)Math.Round(x * scale),
				Y = (int)Math.Round(y * scale)
			};
			ClientToScreen(hwnd, ref point2);
			(int Hit, string Chain) tuple2 = HitTest(hwnd, point2);
			int item = tuple2.Hit;
			string item2 = tuple2.Chain;
			bool flag3 = item == expected;
			Say($"{what} ({x:F0},{y:F0}): {HitName(item)} via {item2}{(flag3 ? "" : (" â€” should be " + HitName(expected)))}");
			return flag3;
		}
		bool CheckRow(string size)
		{
			double actualWidth = mini.Shell.ActualWidth;
			bool flag3 = true;
			(string, double, double, int)[] array = new(string, double, double, int)[13]
			{
				("the title row, the page's title", 264.0, mid, 2),
				("the title row, the list's record", 26.0, mid, 2),
				("the title row, its last point", 264.0, row - 1.5, 2),
				("the title row, left of the buttons", actualWidth - 3.0 * button - 10.0, mid, 2),
				("Minimize", actualWidth - 2.5 * button, mid, 8),
				("Maximize", actualWidth - 1.5 * button, mid, 9),
				("Close", actualWidth - 0.5 * button, mid, 20),
				("under the buttons, the page", actualWidth - 0.5 * button, row + 12.0, 1),
				("under the title row, the page", 264.0, row + 1.5, 1),
				("the list's search field", 60.0, row + 22.0, 1),
				("the search field's right end", 184.0, row + 22.0, 1),
				("a row of the list", 60.0, row + 60.0, 1),
				("the page", 400.0, 250.0, 1)
			};
			for (int i = 0; i < array.Length; i++)
			{
				(string, double, double, int) tuple2 = array[i];
				string item = tuple2.Item1;
				double item2 = tuple2.Item2;
				double item3 = tuple2.Item3;
				int item4 = tuple2.Item4;
				flag3 &= Check(size + ", " + item, item2, item3, item4);
			}
			return flag3;
		}
		string Rects(NonClientRegionKind kind)
		{
			return string.Join(" ", from r in nonClient.GetRegionRects(kind)
				select $"{r.X},{r.Y} {r.Width}x{r.Height}");
		}
		void Say(string s)
		{
			Console.WriteLine(s);
			File.AppendAllLines(file, new global::_003C_003Ez__ReadOnlySingleElementList<string>(s));
		}
		void SayWindow(string when)
		{
			Say($"{when}: client {mini.AppWindow.ClientSize.Width}x{mini.AppWindow.ClientSize.Height}, title bar {bar.Height} high ({bar.PreferredHeightOption}), buttons {bar.RightInset} wide; caption {Rects(NonClientRegionKind.Caption)} (pixels, scale {scale:F2})");
		}
		bool TourTakes(string when)
		{
			double actualWidth = mini.Shell.ActualWidth;
			double actualHeight = mini.Shell.ActualHeight;
			bool flag3 = mini.Shell.PoseTourTakes(actualWidth - 20.0, actualHeight - 20.0);
			Say($"{when}, the bottom right corner ({actualWidth - 20.0:F0},{actualHeight - 20.0:F0}): {(flag3 ? "the tour's" : "the page's â€” should be the tour's")}");
			return flag3;
		}
	}

	private static (int Hit, string Chain) HitTest(nint top, ShapedWindow.POINT at)
	{
		nint num = top;
		while (true)
		{
			ShapedWindow.POINT at2 = at;
			ScreenToClient(num, ref at2);
			nint num2 = ChildWindowFromPointEx(num, at2, 3u);
			if (num2 == 0 || num2 == num)
			{
				break;
			}
			num = num2;
		}
		List<string> list = new List<string>();
		nint l = ((at.Y & 0xFFFF) << 16) | (at.X & 0xFFFF);
		for (nint num3 = num; num3 != 0; num3 = ((num3 == top) ? 0 : GetParent(num3)))
		{
			int num4 = (int)SendMessage(num3, 132u, 0, l);
			list.Add(ClassOf(num3) + "=" + HitName(num4));
			if (num4 != -1)
			{
				return (Hit: num4, Chain: string.Join(" â†’ ", list));
			}
		}
		return (Hit: -1, Chain: string.Join(" â†’ ", list));
	}

	private static string HitName(int hit)
	{
		return hit switch
		{
			-1 => "HTTRANSPARENT", 
			0 => "HTNOWHERE", 
			1 => "HTCLIENT", 
			2 => "HTCAPTION", 
			3 => "HTSYSMENU", 
			8 => "HTMINBUTTON", 
			9 => "HTMAXBUTTON", 
			12 => "HTTOP", 
			20 => "HTCLOSE", 
			_ => $"hit {hit}", 
		};
	}

	private static string ClassOf(nint h)
	{
		char[] array = new char[256];
		int className = GetClassName(h, array, array.Length);
		return new string(array, 0, Math.Max(0, className));
	}

	[DllImport("user32.dll")]
	private static extern bool EnumChildWindows(nint parent, EnumProc proc, nint data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(nint h, char[] name, int max);

	[DllImport("user32.dll")]
	private static extern nint ChildWindowFromPointEx(nint parent, ShapedWindow.POINT at, uint flags);

	[DllImport("user32.dll")]
	private static extern bool ScreenToClient(nint h, ref ShapedWindow.POINT at);

	[DllImport("user32.dll")]
	private static extern nint GetParent(nint h);

	[DllImport("user32.dll", EntryPoint = "SendMessageW")]
	private static extern nint SendMessage(nint h, uint msg, nint w, nint l);

	public static (string Flag, string Folder)? Job(string[] argv)
	{
		for (int i = 0; i < argv.Length - 1; i++)
		{
			if (((ReadOnlySpan<string>)Flags).Contains(argv[i]))
			{
				return (argv[i], argv[i + 1]);
			}
		}
		return null;
	}

	[DllImport("kernel32.dll")]
	private static extern nint GetCurrentProcess();

	[DllImport("kernel32.dll")]
	private static extern bool TerminateProcess(nint process, uint code);

	public static async Task Run(string flag, string folder)
	{
		int code = 0;
		Stage stage = null;
		try
		{
			Directory.CreateDirectory(folder);
			if (flag.StartsWith("--render-timing", StringComparison.Ordinal))
			{
				await Timing(folder, flag.EndsWith("-ahead", StringComparison.Ordinal));
				Console.Out.Flush();
				TerminateProcess(GetCurrentProcess(), 0u);
				return;
			}
			bool flag2;
			switch (flag)
			{
			case "--render-soft-edge":
			case "--render-caption":
			case "--render-frame":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			string text;
			if (flag2)
			{
				text = flag;
				flag2 = ((text == "--render-caption") ? (await Caption(folder)) : ((!(text == "--render-frame")) ? (await SoftEdge(folder)) : (await FrameCheck(folder))));
				bool flag3 = flag2;
				Console.Out.Flush();
				TerminateProcess(GetCurrentProcess(), (!flag3) ? 1u : 0u);
				return;
			}
			stage = new Stage();
			await stage.Ready();
			PreviewPicture.Posed = true;
			int num = Array.IndexOf(Environment.GetCommandLineArgs(), "--previews");
			if (num >= 0 && num + 1 < Environment.GetCommandLineArgs().Length)
			{
				PreviewPicture.Fixtures = Environment.GetCommandLineArgs()[num + 1];
			}
			text = flag;
			if (text != null)
			{
				switch (text.Length)
				{
				case 16:
					switch (text[9])
					{
					case 'm':
						if (text == "--render-miniapp")
						{
							await MiniApp(stage, folder);
							await SongCardPictures(stage, folder);
						}
						break;
					case 'w':
						if (text == "--render-welcome")
						{
							await Welcome(stage, folder);
						}
						break;
					}
					break;
				case 15:
					switch (text[9])
					{
					case 'u':
						if (text == "--render-update")
						{
							await Update(stage, folder);
						}
						break;
					case 'i':
						if (text == "--render-invite")
						{
							await Invite(stage, folder);
						}
						break;
					}
					break;
				case 13:
					if (text == "--render-code")
					{
						await Code(stage, folder);
					}
					break;
				case 14:
					if (text == "--render-mixer")
					{
						await Mixer(stage, folder);
					}
					break;
				case 19:
					if (text == "--render-wallpapers")
					{
						await WallpaperPictures(stage, folder);
					}
					break;
				case 23:
					if (text == "--render-gallery-memory")
					{
						await GalleryMemory(stage, folder);
					}
					break;
				case 20:
					if (text == "--render-sheet-edges")
					{
						await SheetEdges(folder);
					}
					break;
				case 24:
					if (text == "--render-taskbar-preview")
					{
						await TaskbarPreviews(stage, folder);
					}
					break;
				}
			}
		}
		catch (Exception value)
		{
			Console.Error.WriteLine($"render failed: {value}");
			code = 1;
		}
		stage?.Close();
		if (code == 0)
		{
			Application.Current.Exit();
		}
		else
		{
			Environment.Exit(code);
		}
	}

	private static async Task TaskbarPreviews(Stage stage, string folder)
	{
		TaskbarMode[] array = new TaskbarMode[4]
		{
			TaskbarMode.Normal,
			TaskbarMode.Clear,
			TaskbarMode.Blur,
			TaskbarMode.Acrylic
		};
		for (int i = 0; i < array.Length; i++)
		{
			TaskbarMode mode = array[i];
			TaskbarPreview taskbarPreview = new TaskbarPreview(96.0, line11: true)
			{
				Width = 330.0
			};
			taskbarPreview.Show(mode, 1711276032u, null, hideLine: false);
			await stage.Show(taskbarPreview, 330.0, 96.0, null);
			await Task.Delay(400);
			await stage.Save(Path.Combine(folder, "taskbar-preview-" + mode.ToString().ToLowerInvariant() + ".png"));
		}
	}

	private static MeloraSettings Settings(string theme = "album")
	{
		return new MeloraSettings
		{
			IslandLook = "glass",
			GlassTint = 0.0,
			Weather = true,
			IdleWeather = true,
			BeatGlow = true,
			MiniTheme = theme
		};
	}

	private static UiMessage State(LicenceState? licence = null, UpdateState? update = null)
	{
		Version? assembly = typeof(RenderCli).Assembly.GetName().Version;
		string here = (assembly == null) ? "1.0.8" : $"{assembly.Major}.{assembly.Minor}.{assembly.Build}";
		return new UiMessage
		{
			Type = "state",
			Settings = Settings(),
			Login = true,
			Licence = (licence ?? new LicenceState("free", 0, null, null)),
			Update = (update ?? new UpdateState("upToDate", here, null, 0L, 0L, null, new DateTimeOffset(DateTime.Today.AddHours(14.0).AddMinutes(59.0)).ToUnixTimeMilliseconds(), AutoCheck: true)),
			Mixer = PosedMixer()
		};
	}

	private static MixerState PosedMixer()
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft\\Edge\\Application\\msedge.exe");
		if (!File.Exists(text))
		{
			text = null;
		}
		string text2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "SndVol.exe");
		return new MixerState(new global::_003C_003Ez__ReadOnlyArray<OutputDevice>(new OutputDevice[3]
		{
			new OutputDevice("spk", "Speakers (Realtek(R) Audio)", OutputKind.Speakers),
			new OutputDevice("bt", "WH-1000XM4", OutputKind.Bluetooth),
			new OutputDevice("hdmi", "LG ULTRAGEAR", OutputKind.Hdmi)
		}), "spk", 0.62, Muted: false, new global::_003C_003Ez__ReadOnlyArray<AppAudio>(new AppAudio[4]
		{
			new AppAudio("spotify", "Spotify", null, 0.8, Muted: false, null, Active: true),
			new AppAudio("edge", "Microsoft Edge", text, 0.45, Muted: false, null, Active: true),
			new AppAudio("discord", "Discord", null, 1.0, Muted: false, "bt", Active: false),
			new AppAudio("system", "System Sounds", File.Exists(text2) ? text2 : null, 0.5, Muted: true, null, Active: false)
		}), PerAppOutput: true, 0.7);
	}

	private static async Task MiniApp(Stage stage, string folder)
	{
		MiniPose[] array = new MiniPose[129];
		array[0] = new MiniPose("light", Dark: false, MiniShell.Page.Home);
		array[1] = new MiniPose("dark", Dark: true, MiniShell.Page.Home);
		array[2] = new MiniPose("island", Dark: true, MiniShell.Page.Island);
		array[3] = new MiniPose("island-light", Dark: false, MiniShell.Page.Island);
		array[4] = new MiniPose("lock", Dark: true, MiniShell.Page.LockScreen);
		array[5] = new MiniPose("desktop", Dark: true, MiniShell.Page.Desktop);
		array[6] = new MiniPose("desktop-clock", Dark: true, MiniShell.Page.Desktop, "album", null, "desktopClock", null, delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
		});
		array[7] = new MiniPose("desktop-clock-light", Dark: false, MiniShell.Page.Desktop, "album", null, "desktopClock", Screens: ThreeScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopClockMonitor = "all";
			s.DesktopClockColor = "black";
			s.DesktopClockTransparent = true;
			s.DesktopClockPosition = "top";
		});
		array[8] = new MiniPose("desktop-clock-position", Dark: true, MiniShell.Page.Desktop, "album", null, "clockPosition", Screens: OneScreen, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopClockPosition = "top";
		});
		array[9] = new MiniPose("desktop-clock-position-two", Dark: true, MiniShell.Page.Desktop, "album", null, "clockPosition", Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopClockMonitor = "primary";
			s.DesktopClockPosition = "center";
		});
		array[10] = new MiniPose("desktop-clock-position-laptop", Dark: true, MiniShell.Page.Desktop, "album", null, "clockPosition", Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopClockMonitor = "\\\\.\\DISPLAY1";
			s.DesktopClockPosition = "bottom";
		});
		array[11] = new MiniPose("desktop-clock-position-all", Dark: false, MiniShell.Page.Desktop, "album", null, "clockPosition", Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopClockMonitor = "all";
			s.DesktopClockPosition = "bottom";
		});
		array[12] = new MiniPose("desktop-clock-off", Dark: true, MiniShell.Page.Desktop, "album", null, "desktopClock");
		array[13] = new MiniPose("desktop-player", Dark: true, MiniShell.Page.Desktop, "album", null, "desktopPlayer", null, delegate(MeloraSettings s)
		{
			s.DesktopPlayer = true;
		});
		array[14] = new MiniPose("desktop-player-light", Dark: false, MiniShell.Page.Desktop, "album", null, "desktopPlayer", Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopPlayer = true;
			s.DesktopPlayerMonitor = "all";
			s.DesktopPlayerPosition = "bottom";
			s.DesktopPlayerOpacity = 1.0;
			s.DesktopPlayerSize = 1.4;
		});
		array[15] = new MiniPose("desktop-player-off", Dark: true, MiniShell.Page.Desktop, "album", null, "desktopPlayer");
		array[16] = new MiniPose("lock-player", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockPlayer", null, delegate(MeloraSettings s)
		{
			s.LockPlayerOpacity = 0.5;
			s.LockPlayerSize = 1.2;
		});
		array[17] = new MiniPose("lock-player-bare-light", Dark: false, MiniShell.Page.LockScreen, "album", null, "lockPlayer", Screens: OneScreen16, Step: null, Set: delegate(MeloraSettings s)
		{
			s.LockRecord = false;
			s.LockGlass = "frosted";
			s.LockPlayerSize = 0.8;
		});
		DisplayInfo[] oneScreen = OneScreen16;
		double? height = 760.0;
		array[18] = new MiniPose("lock-player-whole", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockPlayer", null, null, oneScreen, height);
		array[19] = new MiniPose("lock-clock", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockClock", null, delegate(MeloraSettings s)
		{
			s.LockClockFont = "serif";
			s.LockClockSize = 1.25;
		});
		array[20] = new MiniPose("lock-clock-light", Dark: false, MiniShell.Page.LockScreen, "album", null, "lockClock", null, delegate(MeloraSettings s)
		{
			s.LockClockFont = "mond";
			s.LockClockGlass = true;
			s.LockClockSize = 0.5;
		});
		oneScreen = OneScreen16;
		height = 760.0;
		array[21] = new MiniPose("lock-clock-whole", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockClock", null, null, oneScreen, height);
		oneScreen = OneScreen16;
		array[22] = new MiniPose("example-lock", Dark: true, MiniShell.Page.LockScreen, "album", null, null, null, null, oneScreen);
		oneScreen = OneScreen16;
		array[23] = new MiniPose("example-lock-background-light", Dark: false, MiniShell.Page.LockScreen, "album", null, "lockBackgroundPreview", null, null, oneScreen);
		oneScreen = OneScreen16;
		array[24] = new MiniPose("example-lock-player", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockPlayerPreview", null, null, oneScreen);
		oneScreen = OneScreen16;
		array[25] = new MiniPose("example-lock-clock", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockClockPreview", null, null, oneScreen);
		array[26] = new MiniPose("example-desktop-clock", Dark: true, MiniShell.Page.Desktop, "album", null, "desktopClockPreview", Screens: OneScreen16, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopPlayer = true;
		});
		array[27] = new MiniPose("example-desktop-player-light", Dark: false, MiniShell.Page.Desktop, "album", null, "desktopPlayerPreview", Screens: OneScreen16, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopClock = true;
			s.DesktopPlayer = true;
		});
		array[28] = new MiniPose("example-wallpaper-effects", Dark: true, MiniShell.Page.WallpaperEffects, "album", null, null, Screens: OneScreen16, Step: null, Set: delegate(MeloraSettings s)
		{
			s.WallpaperParallax = true;
			s.WallpaperWeather = true;
			s.Weather = true;
			s.WeatherCity = "Valencia";
		});
		array[29] = new MiniPose("example-wallpaper-effects-span", Dark: true, MiniShell.Page.WallpaperEffects, "album", null, null, Screens: OwnersDesk, Step: null, Set: delegate(MeloraSettings s)
		{
			s.WallpaperParallax = true;
			s.WallpaperSpan = true;
		});
		array[30] = new MiniPose("example-wallpaper-effects-span3-light", Dark: false, MiniShell.Page.WallpaperEffects, "album", null, null, Screens: ThreeScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.WallpaperSpan = true;
			s.WallpaperWeather = true;
			s.Weather = true;
			s.WeatherCity = "Valencia";
		});
		array[31] = new MiniPose("desktop-live", Dark: true, MiniShell.Page.Desktop, "album", new LicenceState("activated", 0, "MLRA-7Q4K-M2XP-9WRT-HB3C", null), "livePicker", null, delegate(MeloraSettings s)
		{
			s.DesktopTurntable = true;
			s.DesktopStyle = "live";
			s.LiveScene = "orb";
		});
		array[32] = new MiniPose("desktop-live-trial-light", Dark: false, MiniShell.Page.Desktop, "album", new LicenceState("trial", 5, null, null), "livePicker", null, delegate(MeloraSettings s)
		{
			s.DesktopTurntable = true;
			s.DesktopStyle = "live";
			s.LiveReaction = 1.4;
			s.LiveSpeed = 0.7;
		});
		array[33] = new MiniPose("desktop-live-trial-picked", Dark: true, MiniShell.Page.Desktop, "album", new LicenceState("trial", 5, null, null), "livePicker", null, delegate(MeloraSettings s)
		{
			s.DesktopTurntable = true;
			s.DesktopStyle = "live";
			s.LiveScene = "sea";
		});
		array[34] = new MiniPose("desktop-live-software", Dark: true, MiniShell.Page.Desktop, "album", new LicenceState("activated", 0, "MLRA-7Q4K-M2XP-9WRT-HB3C", null), "livePicker", null, delegate(MeloraSettings s)
		{
			s.DesktopTurntable = true;
			s.DesktopStyle = "live";
			s.LiveScene = "wall";
		});
		array[35] = new MiniPose("island-shape", Dark: true, MiniShell.Page.Island, "album", null, "shape");
		array[36] = new MiniPose("island-noplace", Dark: true, MiniShell.Page.Island, "album", null, "islandPages", null, delegate(MeloraSettings s)
		{
			s.Weather = true;
			s.WeatherCity = "";
		});
		array[37] = new MiniPose("island-place", Dark: true, MiniShell.Page.Island, "album", null, "islandPages", null, delegate(MeloraSettings s)
		{
			s.Weather = true;
			s.WeatherCity = "Valencia";
		});
		array[38] = new MiniPose("island-place-light", Dark: false, MiniShell.Page.Island, "album", null, "islandPages", null, delegate(MeloraSettings s)
		{
			s.Weather = true;
			s.WeatherCity = "Valencia";
		});
		array[39] = new MiniPose("glow", Dark: true, MiniShell.Page.BeatGlow);
		array[40] = new MiniPose("general", Dark: true, MiniShell.Page.General);
		array[41] = new MiniPose("general-trial", Dark: true, MiniShell.Page.General, "album", new LicenceState("trial", 5, null, null));
		array[42] = new MiniPose("general-yours", Dark: true, MiniShell.Page.General, "album", new LicenceState("activated", 0, "MLRA-7Q4K-M2XP-9WRT-HB3C", null));
		array[43] = new MiniPose("lyrics", Dark: true, MiniShell.Page.Lyrics);
		array[44] = new MiniPose("lyrics-own", Dark: true, MiniShell.Page.Lyrics);
		array[45] = new MiniPose("keys", Dark: true, MiniShell.Page.Keys);
		array[46] = new MiniPose("keys-speed", Dark: false, MiniShell.Page.Keys, "album", null, null, null, delegate(MeloraSettings s)
		{
			s.SpeedShown = true;
			s.SpeedColor = "sage";
			s.SpeedBest = 87;
		});
		array[47] = new MiniPose("keys-on", Dark: true, MiniShell.Page.Keys, "album", null, null, null, delegate(MeloraSettings s)
		{
			s.KeySounds = true;
			s.KeyVolume = 0.6;
		});
		array[48] = new MiniPose("sound", Dark: true, MiniShell.Page.Sound);
		array[49] = new MiniPose("sound-light", Dark: false, MiniShell.Page.Sound);
		array[50] = new MiniPose("general-sound", Dark: true, MiniShell.Page.General, "album", null, "generalSound");
		array[51] = new MiniPose("general-sound-taken", Dark: true, MiniShell.Page.General, "album", null, "generalSound");
		array[52] = new MiniPose("general-sound-typing", Dark: true, MiniShell.Page.General, "album", null, "generalSound", null, delegate(MeloraSettings s)
		{
			s.MixerHotkey = "Ctrl+Alt+M";
		});
		array[53] = new MiniPose("general-screensaver", Dark: true, MiniShell.Page.General, "album", null, "generalScreenSaver", null, delegate(MeloraSettings s)
		{
			s.ScreenSaver = true;
			s.ScreenSaverMinutes = 10;
		});
		array[54] = new MiniPose("general-screensaver-light", Dark: false, MiniShell.Page.General, "album", null, "generalScreenSaver", null, delegate(MeloraSettings s)
		{
			s.ScreenSaver = true;
			s.ScreenSaverMinutes = 10;
		});
		array[55] = new MiniPose("general-screensaver-policy", Dark: true, MiniShell.Page.General, "album", null, "generalScreenSaver", null, delegate(MeloraSettings s)
		{
			s.ScreenSaver = true;
		});
		array[56] = new MiniPose("general-screensaver-fuse", Dark: true, MiniShell.Page.General, "album", null, "generalScreenSaver", null, delegate(MeloraSettings s)
		{
			(s.Other ?? (s.Other = new Dictionary<string, JsonElement>()))["screenSaverFuse"] = JsonSerializer.SerializeToElement("start");
		});
		array[57] = new MiniPose("taskbar", Dark: true, MiniShell.Page.Taskbar);
		array[58] = new MiniPose("taskbar-light", Dark: false, MiniShell.Page.Taskbar);
		array[59] = new MiniPose("taskbar-when", Dark: true, MiniShell.Page.Taskbar, "album", null, "taskbarWhen");
		array[60] = new MiniPose("taskbar-conflict", Dark: true, MiniShell.Page.Taskbar, "black");
		array[61] = new MiniPose("look-album", Dark: true, MiniShell.Page.General);
		array[62] = new MiniPose("look-black", Dark: true, MiniShell.Page.General, "black");
		array[63] = new MiniPose("look-white", Dark: false, MiniShell.Page.General, "white");
		array[64] = new MiniPose("look-glass", Dark: true, MiniShell.Page.General, "glass");
		array[65] = new MiniPose("tour-1", Dark: true, MiniShell.Page.Home, "album", null, null, 1);
		array[66] = new MiniPose("tour-2", Dark: true, MiniShell.Page.Home, "album", null, null, 2);
		array[67] = new MiniPose("tour-3", Dark: true, MiniShell.Page.Home, "album", null, null, 3);
		array[68] = new MiniPose("tour-4", Dark: true, MiniShell.Page.Island, "album", null, null, 4);
		array[69] = new MiniPose("tour-5", Dark: true, MiniShell.Page.Island, "album", null, null, 5);
		array[70] = new MiniPose("tour-6", Dark: true, MiniShell.Page.Home, "album", null, null, 6);
		array[71] = new MiniPose("tour-7", Dark: true, MiniShell.Page.Desktop, "album", Step: 7, Licence: new LicenceState("activated", 0, "MLRA-7Q4K-M2XP-9WRT-HB3C", null));
		array[72] = new MiniPose("tour-7-trial", Dark: true, MiniShell.Page.Desktop, "album", Step: 7, Licence: new LicenceState("trial", 5, null, null));
		array[73] = new MiniPose("tour-8", Dark: true, MiniShell.Page.Desktop, "album", null, null, 8);
		array[74] = new MiniPose("tour-9", Dark: true, MiniShell.Page.Sound, "album", null, null, 9);
		array[75] = new MiniPose("tour-13", Dark: true, MiniShell.Page.Home, "album", null, null, 13);
		array[76] = new MiniPose("tour-0-light", Dark: false, MiniShell.Page.Home, "album", null, null, 0);
		array[77] = new MiniPose("tour-2-light", Dark: false, MiniShell.Page.Home, "album", null, null, 2);
		array[78] = new MiniPose("wallpaper-effects", Dark: true, MiniShell.Page.WallpaperEffects, "album", null, null, Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.WallpaperParallax = true;
			s.WallpaperWeather = true;
			s.WallpaperSpan = true;
			s.Weather = false;
		});
		oneScreen = OneScreen;
		array[79] = new MiniPose("wallpaper-effects-light", Dark: false, MiniShell.Page.WallpaperEffects, "album", null, null, null, null, oneScreen);
		array[80] = new MiniPose("wallpaper-effects-span-fuse", Dark: true, MiniShell.Page.WallpaperEffects, "album", null, null, Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			(s.Other ?? (s.Other = new Dictionary<string, JsonElement>()))["wallpaperSpanFuse"] = JsonSerializer.SerializeToElement("set");
		});
		array[81] = new MiniPose("wallpaper-effects-show-on", Dark: true, MiniShell.Page.WallpaperEffects, "album", null, "wallpaperFxDisplays", Screens: OwnersDesk, Step: null, Set: delegate(MeloraSettings s)
		{
			s.WallpaperParallax = true;
			s.WallpaperSpan = true;
			s.WallpaperFxMonitor = "\\\\.\\DISPLAY2";
		});
		array[82] = new MiniPose("desktop-wallpaper-effects", Dark: true, MiniShell.Page.Desktop, "album", null, "desktopClock", null, delegate(MeloraSettings s)
		{
			s.DesktopClock = false;
		});
		oneScreen = TwoScreens;
		array[83] = new MiniPose("displays", Dark: true, MiniShell.Page.Displays, "album", null, null, null, null, oneScreen);
		array[84] = new MiniPose("displays-light", Dark: false, MiniShell.Page.Displays, "album", null, null, Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.IslandMonitor = "cursor";
		});
		array[85] = new MiniPose("displays-3", Dark: true, MiniShell.Page.Displays, "album", null, null, Screens: ThreeScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.IslandMonitor = "all";
			s.DesktopMonitor = "\\\\.\\DISPLAY3";
			s.GlowMonitor = "all";
		});
		oneScreen = ThreeScreens;
		array[86] = new MiniPose("displays-lock", Dark: true, MiniShell.Page.Displays, "album", null, "displaysLock", null, null, oneScreen);
		array[87] = new MiniPose("displays-away", Dark: true, MiniShell.Page.Displays, "black", null, null, Screens: ThreeScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.DesktopMonitor = "\\\\.\\DISPLAY7";
			s.GlowMonitor = "\\\\.\\DISPLAY4";
		});
		oneScreen = TwoScreens;
		array[88] = new MiniPose("light-displays", Dark: false, MiniShell.Page.Home, "album", null, null, null, null, oneScreen);
		oneScreen = ThreeScreens;
		array[89] = new MiniPose("glow-displays", Dark: true, MiniShell.Page.BeatGlow, "album", null, null, null, null, oneScreen);
		array[90] = new MiniPose("island-displays", Dark: true, MiniShell.Page.Island, "album", null, "islandScreen", Screens: TwoScreens, Step: null, Set: delegate(MeloraSettings s)
		{
			s.IslandMonitor = "all";
		});
		array[91] = new MiniPose("island-glass", Dark: true, MiniShell.Page.Island, "album", null, null, null, delegate(MeloraSettings s)
		{
			s.IslandLook = "glass";
			s.GlassTint = 0.3;
		});
		array[92] = new MiniPose("island-big-light", Dark: false, MiniShell.Page.Island, "album", null, null, null, delegate(MeloraSettings s)
		{
			s.IslandBig = true;
		});
		array[93] = new MiniPose("island-scale-light", Dark: false, MiniShell.Page.Island, "album", null, null, null, delegate(MeloraSettings s)
		{
			s.IslandScale = 1.12;
		});
		array[94] = new MiniPose("lock-glass", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockGlass");
		array[95] = new MiniPose("lock-background", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockBackground");
		array[96] = new MiniPose("lock-background-picture-light", Dark: false, MiniShell.Page.LockScreen, "album", null, "lockBackground", null, delegate(MeloraSettings s)
		{
			s.LockBackground = "picture";
			s.LockWallpaper = "C:\\Users\\Public\\Pictures\\Golden Hour.jpg";
			s.LockBlur = 0.35;
		});
		array[97] = new MiniPose("lock-background-picture-none", Dark: true, MiniShell.Page.LockScreen, "album", null, "lockBackground", null, delegate(MeloraSettings s)
		{
			s.LockBackground = "picture";
			s.LockBlur = 0.0;
		});
		array[98] = new MiniPose("lock-background-live", Dark: true, MiniShell.Page.LockScreen, "album", new LicenceState("trial", 5, null, null), "lockBackground", null, delegate(MeloraSettings s)
		{
			s.LockBackground = "live";
			s.LockLiveScene = "tide";
			s.LockScreenCover = true;
		});
		array[99] = new MiniPose("lock-glass-light", Dark: false, MiniShell.Page.LockScreen, "album", null, "lockGlass", null, delegate(MeloraSettings s)
		{
			s.LockGlass = "frosted";
		});
		array[100] = new MiniPose("general-light", Dark: false, MiniShell.Page.General, "album", new LicenceState("trial", 1, null, null));
		array[101] = new MiniPose("general-over", Dark: true, MiniShell.Page.General, "black", new LicenceState("trialOver", 0, null, null));
		height = 440.0;
		array[102] = new MiniPose("small-440", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, height);
		height = 440.0;
		array[103] = new MiniPose("small-440-island", Dark: true, MiniShell.Page.Island, "album", null, null, null, null, null, height);
		height = 440.0;
		array[104] = new MiniPose("small-440-general-light", Dark: false, MiniShell.Page.General, "album", null, null, null, null, null, height);
		oneScreen = ThreeScreens;
		height = 440.0;
		array[105] = new MiniPose("small-440-displays", Dark: true, MiniShell.Page.Displays, "album", null, null, null, null, oneScreen, height);
		oneScreen = ThreeScreens;
		height = 408.0;
		array[106] = new MiniPose("small-408-displays-light", Dark: false, MiniShell.Page.Displays, "album", null, null, null, null, oneScreen, height);
		height = 1280.0;
		double? height2 = 800.0;
		array[107] = new MiniPose("wide-home", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, height2, height);
		height2 = 1280.0;
		height = 800.0;
		array[108] = new MiniPose("wide-general", Dark: true, MiniShell.Page.General, "album", null, null, null, null, null, height, height2);
		height = 1280.0;
		height2 = 800.0;
		array[109] = new MiniPose("wide-island", Dark: true, MiniShell.Page.Island, "album", null, null, null, null, null, height2, height);
		oneScreen = ThreeScreens;
		height2 = 1280.0;
		height = 800.0;
		array[110] = new MiniPose("wide-displays-light", Dark: false, MiniShell.Page.Displays, "album", null, null, null, null, oneScreen, height, height2);
		height = 1280.0;
		height2 = 800.0;
		array[111] = new MiniPose("wide-lock", Dark: true, MiniShell.Page.LockScreen, "album", null, null, null, null, null, height2, height);
		height2 = 1280.0;
		height = 800.0;
		array[112] = new MiniPose("wide-lyrics", Dark: true, MiniShell.Page.Lyrics, "album", null, null, null, null, null, height, height2);
		height = 1920.0;
		height2 = 1032.0;
		array[113] = new MiniPose("max-home", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, height2, height);
		height2 = 1920.0;
		height = 1032.0;
		array[114] = new MiniPose("max-island-light", Dark: false, MiniShell.Page.Island, "album", null, null, null, null, null, height, height2);
		array[115] = new MiniPose("search", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "glass");
		array[116] = new MiniPose("search-light", Dark: false, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "timer");
		array[117] = new MiniPose("search-none", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "equalizer");
		array[118] = new MiniPose("search-none-light", Dark: false, MiniShell.Page.General, "white", null, null, null, null, null, null, null, "diary");
		array[119] = new MiniPose("search-glass-look", Dark: true, MiniShell.Page.Island, "glass", null, null, null, null, null, null, null, "lock");
		array[120] = new MiniPose("search-open", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "timer", Open: true);
		array[121] = new MiniPose("search-open-light", Dark: false, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "taskbar", Open: true);
		array[122] = new MiniPose("search-open-group", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "clock", Open: true);
		array[123] = new MiniPose("search-open-unlock", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "unlock", Open: true);
		array[124] = new MiniPose("search-open-card", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "card", Open: true);
		array[125] = new MiniPose("search-open-card-glass", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, null, null, "card glass", Open: true);
		oneScreen = ThreeScreens;
		array[126] = new MiniPose("search-displays", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, oneScreen, null, null, "display");
		height = 1280.0;
		height2 = 800.0;
		array[127] = new MiniPose("wide-search", Dark: true, MiniShell.Page.Home, "album", null, null, null, null, null, height2, height, "sound");
		height2 = 440.0;
		array[128] = new MiniPose("small-440-search-light", Dark: false, MiniShell.Page.Island, "album", null, null, null, null, null, height2, null, "s");
		MiniPose[] array2 = array;
		string[] only = Environment.GetEnvironmentVariable("MELORA_POSES")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		MiniPose[] array3 = array2;
		foreach (MiniPose pose in array3)
		{
			if (only != null && only.Length > 0 && !only.Any((string o) => pose.Name.StartsWith(o, StringComparison.Ordinal)))
			{
				continue;
			}
			UiMessage uiMessage = State(pose.Licence);
			uiMessage.Settings.MiniTheme = pose.Theme;
			if (pose.Page == MiniShell.Page.Taskbar)
			{
				uiMessage.Settings.Taskbar.Enabled = pose.Name != "taskbar-conflict";
				uiMessage.Settings.Taskbar.Mode = "album";
				uiMessage.Settings.Taskbar.Color = "#66000000";
				if (pose.Name == "taskbar-when")
				{
					uiMessage.Settings.Taskbar.VisibleWindow.Enabled = true;
				}
				IReadOnlyList<string> posedConflicts;
				if (!(pose.Name == "taskbar-conflict"))
				{
					IReadOnlyList<string> readOnlyList = Array.Empty<string>();
					posedConflicts = readOnlyList;
				}
				else
				{
					IReadOnlyList<string> readOnlyList = new global::_003C_003Ez__ReadOnlySingleElementList<string>("ExplorerPatcher");
					posedConflicts = readOnlyList;
				}
				MiniShell.PosedConflicts = posedConflicts;
			}
			if (pose.Page == MiniShell.Page.Lyrics)
			{
				uiMessage.Settings.LyricsStyle = "stars";
				uiMessage.Settings.LyricsBackdrop = "cover";
				uiMessage.Settings.LyricsInk = ((pose.Name == "lyrics-own") ? 3 : (-1));
			}
			pose.Set?.Invoke(uiMessage.Settings);
			if (pose.Screens != null)
			{
				uiMessage.Displays = pose.Screens.ToList();
			}
			if (pose.Name == "general-sound-taken")
			{
				uiMessage.HotkeysTaken = new string[1] { "mixer:" + uiMessage.Settings.MixerHotkey };
			}
			if (pose.Name == "general-sound-typing")
			{
				uiMessage.HotkeysTyping = new Dictionary<string, string> { [ShortcutTyping.Key("mixer", uiMessage.Settings.MixerHotkey)] = "Âµ" };
			}
			if (pose.Name == "island-noplace")
			{
				uiMessage.Weather = "noLocation";
			}
			if (pose.Name == "general-screensaver-policy")
			{
				uiMessage.ScreenSaverBlocked = "policy";
			}
			if (pose.Name == "desktop-live-software")
			{
				uiMessage.LiveTrouble = "software";
			}
			App.Pose(uiMessage);
			MiniShell.PosedDark = pose.Dark;
			MiniShell shell = new MiniShell();
			await stage.Show(shell, pose.Width ?? 620.0, pose.Height ?? 540.0, Look.Brush(Look.Gray(pose.Dark ? 0.16 : 0.95)));
			shell.Pose(pose.Page, pose.Spot);
			string typed = pose.Search;
			if (typed != null)
			{
				await Task.Delay(200);
				shell.PoseSearch(typed, pose.Open);
			}
			int? step = pose.Step;
			if (step.HasValue)
			{
				int step2 = step.GetValueOrDefault();
				await Task.Delay(300);
				shell.PoseTour(step2);
			}
			if (pose.Page == MiniShell.Page.Sound)
			{
				await Task.Delay(300);
				App.PosePeaks(PosedPeaks);
			}
			await stage.Save(Path.Combine(folder, "miniapp-" + pose.Name + ".png"), pose.Step.HasValue ? 1.4 : 0.8);
			shell.Unhook();
		}
		MiniShell.PosedDark = null;
		MiniShell.PosedConflicts = null;
	}

	private static async Task Mixer(Stage stage, string folder)
	{
		App.Pose(State());
		var (content, value) = MixerWindow.Posed();
		await stage.Show(content, 320.0, value, Look.Brush(Look.Gray(0.17)));
		await Task.Delay(200);
		App.PosePeaks(PosedPeaks);
		await stage.Save(Path.Combine(folder, "mixer.png"));
	}

	private static LinearGradientBrush Backdrop()
	{
		return new LinearGradientBrush
		{
			StartPoint = new Point(0f, 0f),
			EndPoint = new Point(0f, 1f),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Look.Rgba(0.55, 0.6, 0.75),
					Offset = 0.0
				},
				new GradientStop
				{
					Color = Look.Rgba(0.8, 0.68, 0.62),
					Offset = 1.0
				}
			}
		};
	}

	private static Task Sheet(Stage stage, UIElement content, Size sheet, Size window)
	{
		return stage.Show(NotchSheetWindow.Posed(content, sheet), window.Width, window.Height, Backdrop());
	}

	private static async Task Code(Stage stage, string folder)
	{
		(string, LicenceState, string)[] array = new(string, LicenceState, string)[4]
		{
			("trial", new LicenceState("trial", 5, null, null), ""),
			("over", new LicenceState("trialOver", 0, null, "WrongCode"), "MLRA-7Q4K-M2XP-9WRT-HB3C"),
			("yours", new LicenceState("activated", 0, "MLRA-7Q4K-M2XP-9WRT-HB3C", null), ""),
			("mac", new LicenceState("trialOver", 0, null, "MacCode"), "MLRA-7Q4K-M2XP-9WRT-HB3C")
		};
		(string name, LicenceState licence, string typed)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			var (name, licence, typed) = array2[i];
			App.Pose(State(licence));
			Size size = CodeSheet.Size;
			await Sheet(stage, new CodeSheet(typed).Posed(), size, new Size(size.Width + 60.0, size.Height + 40.0));
			await stage.Save(Path.Combine(folder, "code-" + name + ".png"));
		}
	}

	private static async Task Update(Stage stage, string folder)
	{
		MeloraRelease release = new MeloraRelease
		{
			Version = "1.0.4",
			Build = 5,
			Size = 149155840L,
			Added = new List<string>(4) { "**Three new ways to read**: Metro runs the words as stations, Wave carries them on a trace, and Collage cuts them into paper cards", "**Nudge the words**: a Sync slider under Lyrics > Timing moves every lyric surface until it lands on the beat", "**A look of its own**: a violet accent, tinted sidebar, and a new waveform mark", "**Apache 2.0**: Melora is now released under a permissive licence" },
			Fixed = new List<string>(2) { "Collage cards could overlap on long lines", "Line-mode desktop and lock lyrics ignored the timing nudge" }
		};
		(string, UpdateState)[] array = new(string, UpdateState)[5]
		{
			("available", new UpdateState("available", "1.0.1", release, 0L, 0L, null, null, AutoCheck: true)),
			("downloading", new UpdateState("downloading", "1.0.1", release, 2400000L, 6300000L, null, null, AutoCheck: true)),
			("failed", new UpdateState("failed", "1.0.1", release, 0L, 0L, "The download didn't match the release. Try again.", null, AutoCheck: true)),
			("current", new UpdateState("upToDate", "1.0.1", null, 0L, 0L, null, null, AutoCheck: true)),
			("nofeed", new UpdateState("upToDate", "1.0.1", null, 0L, 0L, Strings.Get("Update.NoFeed"), null, AutoCheck: true))
		};
		(string name, UpdateState state)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			var (name, updateState) = array2[i];
			App.Pose(State(null, updateState));
			Grid grid = new Grid
			{
				Padding = new Thickness(40.0),
				Background = Backdrop()
			};
			grid.Children.Add(UpdateWindow.Posed(updateState));
			await stage.Show(grid, 480.0, null, null);
			await stage.Save(Path.Combine(folder, "update-" + name + ".png"));
		}
		MeloraRelease item = new MeloraRelease
		{
			Version = "1.0.1",
			Build = 10,
			Highlights = new List<MeloraRelease.Highlight>(4)
			{
				new MeloraRelease.Highlight("arrow.down.circle", "Updates in the Notch", "New versions come to you. One click, and Melora opens again by itself."),
				new MeloraRelease.Highlight("checkmark.seal", "Always the Newest", "See your version in General, check by hand, or let Melora check daily."),
				new MeloraRelease.Highlight("sparkles", "Smoother Stars", "The lyrics' constellation draws its lines more smoothly."),
				new MeloraRelease.Highlight("repeat.1", "Repeat One", "The repeat button can now repeat just this song.")
			}
		};
		(string, MeloraRelease)[] array3 = new(string, MeloraRelease)[2]
		{
			("whatsnew", MeloraRelease.Bundled()),
			("whatsnew-four", item)
		};
		for (int i = 0; i < array3.Length; i++)
		{
			var (name, MeloraRelease) = array3[i];
			if (MeloraRelease == null)
			{
				Console.Error.WriteLine("no Assets\\WhatsNew.json: update-whatsnew.png left out");
				continue;
			}
			var (content, sheet) = WhatsNewSheet.Posed(MeloraRelease);
			await Sheet(stage, content, sheet, new Size(sheet.Width + 60.0, sheet.Height + 40.0));
			await stage.Save(Path.Combine(folder, "update-" + name + ".png"));
		}
	}

	private static async Task Welcome(Stage stage, string folder)
	{
		App.Pose(State());
		Size window = new Size(360.0, Enum.GetValues<WelcomeSheet.Page>().Max((WelcomeSheet.Page p) => WelcomeSheet.Size(p).Height));
		window = new Size(window.Width + 60.0, window.Height + 40.0);
		(string, WelcomeSheet.Page)[] array = new(string, WelcomeSheet.Page)[6]
		{
			("hello", WelcomeSheet.Page.Hello),
			("access", WelcomeSheet.Page.Music),
			("lock", WelcomeSheet.Page.Lock),
			("desktop", WelcomeSheet.Page.Desktop),
			("more", WelcomeSheet.Page.More),
			("done", WelcomeSheet.Page.Done)
		};
		(string name, WelcomeSheet.Page page)[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			(string, WelcomeSheet.Page) tuple = array2[num];
			var (name, _) = tuple;
			var (content, sheet) = new WelcomeSheet(tuple.Item2).Posed();
			await Sheet(stage, content, sheet, window);
			await stage.Save(Path.Combine(folder, "welcome-" + name + ".png"));
		}
		(string, Action<UiMessage>)[] array3 = new(string, Action<UiMessage>)[4]
		{
			("lock-tray", delegate(UiMessage m)
			{
				m.HotkeysTaken = new string[1] { "lock:" + m.Settings.meloraLockHotkey };
			}),
			("lock-nosaver", delegate(UiMessage m)
			{
				m.ScreenSaverBlocked = "policy";
			}),
			("lock-off", delegate(UiMessage m)
			{
				m.Settings.LockScreen = false;
			}),
			("lock-tray-off", delegate(UiMessage m)
			{
				m.Settings.LockScreen = false;
				m.HotkeysTaken = new string[1] { "lock:" + m.Settings.meloraLockHotkey };
			})
		};
		for (int num = 0; num < array3.Length; num++)
		{
			(string, Action<UiMessage>) tuple4 = array3[num];
			string name = tuple4.Item1;
			Action<UiMessage> item = tuple4.Item2;
			UiMessage uiMessage = State();
			item(uiMessage);
			App.Pose(uiMessage);
			var (content2, sheet2) = new WelcomeSheet(WelcomeSheet.Page.Lock).Posed();
			await Sheet(stage, content2, sheet2, window);
			await stage.Save(Path.Combine(folder, "welcome-" + name + ".png"));
		}
		UiMessage uiMessage2 = State();
		MeloraSettings meloraSettings2;
		MeloraSettings meloraSettings3;
		MeloraSettings settings;
		MeloraSettings MeloraSettings = (meloraSettings2 = (meloraSettings3 = (settings = uiMessage2.Settings)));
		settings.DesktopClock = true;
		meloraSettings3.DesktopPlayer = true;
		meloraSettings2.WallpaperParallax = true;
		MeloraSettings.WallpaperWeather = true;
		App.Pose(uiMessage2);
		var (content3, sheet3) = new WelcomeSheet(WelcomeSheet.Page.Desktop).Posed();
		await Sheet(stage, content3, sheet3, window);
		await stage.Save(Path.Combine(folder, "welcome-desktop-on.png"));
		App.Pose(State());
		Track demo = Track.Demo;
		Track item2 = Track.Demo with
		{
			App = "Edge",
			Playing = false,
			Video = true,
			Shuffle = null
		};
		(string, WelcomeSheet.Step, bool, Track, bool?)[] array4 = new(string, WelcomeSheet.Step, bool, Track, bool?)[5]
		{
			("point", WelcomeSheet.Step.Point, false, demo, true),
			("click-done", WelcomeSheet.Step.Click, true, demo, true),
			("drag", WelcomeSheet.Step.Drag, false, demo, true),
			("no-music", WelcomeSheet.Step.Point, false, null, false),
			("drag-paused", WelcomeSheet.Step.Drag, false, item2, false)
		};
		(string name, WelcomeSheet.Step step, bool done, Track? song, bool? islandMusic)[] array5 = array4;
		for (int num = 0; num < array5.Length; num++)
		{
			(string, WelcomeSheet.Step, bool, Track, bool?) tuple7 = array5[num];
			string name = tuple7.Item1;
			WelcomeSheet.Step item3 = tuple7.Item2;
			bool item4 = tuple7.Item3;
			Track item5 = tuple7.Item4;
			bool? item6 = tuple7.Item5;
			UiMessage uiMessage3 = State();
			object track2;
			if ((object)item5 != null)
			{
				Track track = item5;
				track2 = new TrackState(track, track.Position, DateTimeOffset.Now.ToUnixTimeMilliseconds(), track.ArtworkKey);
			}
			else
			{
				track2 = null;
			}
			uiMessage3.Track = (TrackState?)track2;
			uiMessage3.IslandMusic = item6;
			App.Pose(uiMessage3);
			Grid grid = TourCardWindow.Posed(WelcomeSheet.MusicNow, item3, item4);
			grid.HorizontalAlignment = HorizontalAlignment.Center;
			grid.VerticalAlignment = VerticalAlignment.Top;
			grid.Margin = new Thickness(0.0, 60.0, 0.0, 0.0);
			await stage.Show(grid, TourCardWindow.Size.Width + 40.0, TourCardWindow.Size.Height + 80.0, Backdrop());
			await stage.Save(Path.Combine(folder, "tour-" + name + ".png"));
		}
	}

	private static async Task Invite(Stage stage, string folder)
	{
		App.Pose(State());
		LinearGradientBrush backdrop = new LinearGradientBrush
		{
			StartPoint = new Point(0f, 0f),
			EndPoint = new Point(0f, 1f),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Look.Rgba(0.36, 0.42, 0.5),
					Offset = 0.0
				},
				new GradientStop
				{
					Color = Look.Rgba(0.6, 0.5, 0.45),
					Offset = 1.0
				}
			}
		};
		(string, bool, string?)[] array = new(string, bool, string)[4]
		{
			("music", true, "Ctrl+Alt+L"),
			("quiet", false, "Ctrl+Alt+L"),
			("tray", true, null),
			("tray-quiet", false, null)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (name, music, keys) = array[i];
			await stage.Show(LockInviteWindow.Posed(music, keys), LockInviteWindow.Size.Width, LockInviteWindow.Size.Height, backdrop);
			await stage.Save(Path.Combine(folder, "lockinvite-" + name + ".png"));
		}
	}

	private static async Task SheetEdges(string folder)
	{
		App.Pose(State());
		MeloraRelease MeloraRelease = new MeloraRelease
		{
			Version = "1.0.1",
			Highlights = new List<MeloraRelease.Highlight>(4)
			{
				new MeloraRelease.Highlight("arrow.down.circle", "Updates in the Notch", "New versions come to you."),
				new MeloraRelease.Highlight("checkmark.seal", "Always the Newest", "See your version in General."),
				new MeloraRelease.Highlight("sparkles", "Smoother Stars", "The lines draw more smoothly."),
				new MeloraRelease.Highlight("repeat.1", "Repeat One", "Repeat just this song.")
			}
		};
		var (content, size) = WhatsNewSheet.Posed(MeloraRelease);
		NotchSheetWindow window = new NotchSheetWindow(size);
		window.SetContent(content);
		nint hwnd = WindowNative.GetWindowHandle(window);
		window.Open(new int[4] { -31600, -32000, 185, 32 }, activate: false);
		await Task.Delay(1800);
		Console.WriteLine("frame: " + ShapedWindow.Describe(hwnd));
		(byte[], int, int) tuple = await Task.Run(() => Capture(hwnd));
		byte[] item = tuple.Item1;
		int w = tuple.Item2;
		int h = tuple.Item3;
		int light = Edges(hwnd, item, w, h);
		await SavePng(item, w, h, Path.Combine(folder, "sheet-edges.png"));
		Console.WriteLine($"wrote sheet-edges.png ({w}x{h})");
		Console.WriteLine($"light pixels on the region's edge: {light}");
		window.Close_();
		await Task.Delay(600);
		if (light > 0)
		{
			throw new InvalidOperationException($"{light} light pixels round the sheet's shape");
		}
	}

	private static (byte[] Pixels, int W, int H) Capture(nint hwnd)
	{
		ShapedWindow.GetWindowRect(hwnd, out var rect);
		int num = rect.Right - rect.Left;
		int num2 = rect.Bottom - rect.Top;
		nint dC = GetDC(0);
		nint dc = CreateCompatibleDC(dC);
		BITMAPINFOHEADER info = new BITMAPINFOHEADER
		{
			Size = 40,
			Width = num,
			Height = -num2,
			Planes = 1,
			BitCount = 32
		};
		nint bits;
		nint num3 = CreateDIBSection(dc, ref info, 0u, out bits, 0, 0u);
		nint obj = SelectObject(dc, num3);
		bool num4 = PrintWindow(hwnd, dc, 2u);
		byte[] array = new byte[num * num2 * 4];
		Marshal.Copy(bits, array, 0, array.Length);
		SelectObject(dc, obj);
		ShapedWindow.DeleteObject(num3);
		DeleteDC(dc);
		ReleaseDC(0, dC);
		if (!num4)
		{
			throw new InvalidOperationException("PrintWindow failed");
		}
		return (Pixels: array, W: num, H: num2);
	}

	private static int Edges(nint hwnd, byte[] pixels, int w, int h)
	{
		nint region = CreateRectRgn(0, 0, 0, 0);
		int windowRgn = GetWindowRgn(hwnd, region);
		bool flag = (uint)(windowRgn - 2) <= 1u;
		bool shaped = flag;
		int num = 0;
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				int num2 = (i * w + j) * 4;
				if (!Inside(j, i))
				{
					pixels[num2] = (pixels[num2 + 1] = (pixels[num2 + 2] = (byte)((((j / 8 + i / 8) & 1) == 0) ? 70u : 110u)));
					continue;
				}
				bool flag2 = false;
				for (int k = -3; k <= 3; k++)
				{
					if (flag2)
					{
						break;
					}
					for (int l = -3; l <= 3; l++)
					{
						if (flag2)
						{
							break;
						}
						if ((k != 0 || l != 0) && !Inside(j + l, i + k) && i + k >= 0)
						{
							flag2 = true;
						}
					}
				}
				if (flag2 && Math.Max(pixels[num2], Math.Max(pixels[num2 + 1], pixels[num2 + 2])) > 48)
				{
					num++;
				}
			}
		}
		ShapedWindow.DeleteObject(region);
		for (int m = 3; m < pixels.Length; m += 4)
		{
			pixels[m] = byte.MaxValue;
		}
		if (!shaped)
		{
			Console.WriteLine("the window has no region");
		}
		return num;
		bool Inside(int x, int y)
		{
			if (x >= 0 && y >= 0 && x < w && y < h)
			{
				if (shaped)
				{
					return PtInRegion(region, x, y);
				}
				return true;
			}
			return false;
		}
	}

	private static async Task SavePng(byte[] bgra, int w, int h, string file)
	{
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
		obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)w, (uint)h, 96.0, 96.0, bgra);
		await obj.FlushAsync();
		stream.Seek(0uL);
		byte[] bytes = new byte[stream.Size];
		using (DataReader reader = new DataReader(stream))
		{
			await reader.LoadAsync((uint)stream.Size);
			reader.ReadBytes(bytes);
		}
		await File.WriteAllBytesAsync(file, bytes);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern nint GetDC(nint hwnd);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern int ReleaseDC(nint hwnd, nint dc);

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern nint CreateCompatibleDC(nint dc);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool DeleteDC(nint dc)
	{
		return __PInvoke(dc) != 0;
		[DllImport("gdi32.dll", EntryPoint = "DeleteDC", ExactSpelling = true)]
		static extern int __PInvoke(nint __dc_native);
	}

	[SkipLocalsInit]
	private unsafe static nint CreateDIBSection(nint dc, ref BITMAPINFOHEADER info, uint usage, out nint bits, nint section, uint offset)
	{
		bits = 0;
		nint result;
		fixed (nint* _bits_native = &bits)
		{
			fixed (BITMAPINFOHEADER* _info_native = &info)
			{
				result = __PInvoke(dc, _info_native, usage, _bits_native, section, offset);
			}
		}
		return result;
		[DllImport("gdi32.dll", EntryPoint = "CreateDIBSection", ExactSpelling = true)]
		static extern unsafe nint __PInvoke(nint __dc_native, BITMAPINFOHEADER* __info_native, uint __usage_native, nint* __bits_native, nint __section_native, uint __offset_native);
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern nint SelectObject(nint dc, nint obj);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool PrintWindow(nint hwnd, nint dc, uint flags)
	{
		return __PInvoke(hwnd, dc, flags) != 0;
		[DllImport("user32.dll", EntryPoint = "PrintWindow", ExactSpelling = true)]
		static extern int __PInvoke(nint __hwnd_native, nint __dc_native, uint __flags_native);
	}

	[DllImport("gdi32.dll", ExactSpelling = true)]
	private static extern nint CreateRectRgn(int left, int top, int right, int bottom);

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern int GetWindowRgn(nint hwnd, nint region);

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool PtInRegion(nint region, int x, int y)
	{
		return __PInvoke(region, x, y) != 0;
		[DllImport("gdi32.dll", EntryPoint = "PtInRegion", ExactSpelling = true)]
		static extern int __PInvoke(nint __region_native, int __x_native, int __y_native);
	}

	private static async Task<bool> FrameCheck(string folder)
	{
		Directory.CreateDirectory(folder);
		string file = Path.Combine(folder, "frame.txt");
		File.Delete(file);
		bool onScreen = Environment.GetCommandLineArgs().SkipWhile((string a) => a != "--render-frame").Skip(2)
			.FirstOrDefault() == "maximise";
		App app = (App)Application.Current;
		MiniWindow mini = app.PoseMini();
		UiMessage uiMessage = State();
		uiMessage.Settings.Other = new Dictionary<string, JsonElement> { ["miniTourSeen"] = JsonSerializer.SerializeToElement(value: true) };
		uiMessage.Settings.MiniTheme = "black";
		App.Pose(uiMessage);
		mini.OpenOffScreen();
		await mini.Shell.Taking;
		await Task.Delay(800);
		nint hwnd = WindowNative.GetWindowHandle(mini);
		uint dpiForWindow = Native.GetDpiForWindow(hwnd);
		Say($"Windows {Environment.OSVersion.Version}, {dpiForWindow} DPI");
		bool ok = SayFrame(mini, "opened", Say, exact: true);
		bool flag = ok;
		ok = flag & await SayTop(mini, folder, "opened", Say);
		double num = mini.Shell.XamlRoot?.RasterizationScale ?? 1.0;
		mini.AppWindow.Resize(new SizeInt32((int)Math.Round(1000.0 * num), (int)Math.Round(700.0 * num)));
		await Task.Delay(600);
		ok &= SayFrame(mini, "made 1000x700", Say, exact: false);
		mini.AppWindow.Resize(new SizeInt32(300, 200));
		await Task.Delay(600);
		ok &= SayFrame(mini, "asked 300x200", Say, exact: true);
		if (!onScreen)
		{
			Say("maximised: not checked here (`maximise` maximises it on the screen, for a PC nobody is working at)");
			return Ended(ok);
		}
		AppWindowPresenter presenter = mini.AppWindow.Presenter;
		if (!(presenter is OverlappedPresenter p))
		{
			Say("no OverlappedPresenter");
			return Ended(good: false);
		}
		p.Maximize();
		await Task.Delay(900);
		ok &= SayFrame(mini, "maximised", Say, exact: false, WorkOf(hwnd));
		flag = ok;
		ok = flag & await SayTop(mini, folder, "maximised", Say, WorkOf(hwnd));
		p.Restore();
		await Task.Delay(900);
		ok &= SayFrame(mini, "restored", Say, exact: true);
		flag = ok;
		ok = flag & await SayTop(mini, folder, "restored", Say);
		Native.PostMessage(hwnd, 274u, 61488, 0);
		await Task.Delay(900);
		ok &= SayFrame(mini, "maximised by SC_MAXIMIZE", Say, exact: false, WorkOf(hwnd));
		Native.PostMessage(hwnd, 274u, 61728, 0);
		await Task.Delay(900);
		ok &= SayFrame(mini, "restored by SC_RESTORE", Say, exact: true);
		return Ended(ok);
		bool Ended(bool good)
		{
			Say(good ? "ok" : "FAILED");
			return good;
		}
		void Say(string s)
		{
			Console.WriteLine(s);
			File.AppendAllLines(file, new global::_003C_003Ez__ReadOnlySingleElementList<string>(s));
		}
	}

	private static Native.RECT WorkOf(nint hwnd)
	{
		Native.MONITORINFOEX mi = new Native.MONITORINFOEX
		{
			cbSize = Marshal.SizeOf<Native.MONITORINFOEX>()
		};
		Native.GetMonitorInfo(Native.MonitorFromWindow(hwnd, 2u), ref mi);
		return mi.rcWork;
	}

	private static bool SayFrame(MiniWindow mini, string when, Action<string> say, bool exact, Native.RECT? work = null)
	{
		nint windowHandle = WindowNative.GetWindowHandle(mini);
		XamlRoot xamlRoot = mini.Shell.XamlRoot;
		double num = xamlRoot?.RasterizationScale ?? 1.0;
		Native.GetWindowRect(windowHandle, out var r);
		Native.GetClientRect(windowHandle, out var r2);
		Native.POINT p = default(Native.POINT);
		Native.ClientToScreen(windowHandle, ref p);
		Native.RECT rECT = Rect(p.X, p.Y, p.X + r2.Width, p.Y + r2.Height);
		Native.RECT value;
		bool flag = DwmGetWindowAttribute(windowHandle, 9, out value, Marshal.SizeOf<Native.RECT>()) == 0;
		if (!flag)
		{
			value = r;
		}
		nint? num2 = MiniWindow.ContentWindow(windowHandle);
		Native.RECT? obj;
		if (num2.HasValue)
		{
			nint valueOrDefault = num2.GetValueOrDefault();
			if (Native.GetWindowRect(valueOrDefault, out var r3))
			{
				obj = r3;
				goto IL_00d0;
			}
		}
		obj = null;
		goto IL_00d0;
		IL_00d0:
		Native.RECT? rECT2 = obj;
		Native.RECT rECT3 = rECT2 ?? rECT;
		int num3 = (int)Math.Round((xamlRoot?.Size.Width ?? 0.0) * num);
		int num4 = (int)Math.Round((xamlRoot?.Size.Height ?? 0.0) * num);
		Native.RECT rECT4 = Rect(rECT3.Left, rECT3.Top, rECT3.Left + num3, rECT3.Top + num4);
		Native.RECT a = Cut(value, rECT);
		string value2 = "";
		if (work.HasValue)
		{
			Native.RECT valueOrDefault2 = work.GetValueOrDefault();
			a = Cut(a, valueOrDefault2);
			value2 = $"; the work area {Fmt(valueOrDefault2)}, bare of content: left {rECT4.Left - valueOrDefault2.Left}, top {rECT4.Top - valueOrDefault2.Top}, right {valueOrDefault2.Right - rECT4.Right}, bottom {valueOrDefault2.Bottom - rECT4.Bottom}";
		}
		int num5 = Math.Max(0, a.Left - rECT4.Left);
		int num6 = Math.Max(0, a.Top - rECT4.Top);
		int num7 = Math.Max(0, rECT4.Right - a.Right);
		int num8 = Math.Max(0, rECT4.Bottom - a.Bottom);
		bool flag2 = num5 + num6 + num7 + num8 == 0;
		Native.RECT rECT5 = WorkOf(windowHandle);
		(int W, int H) tuple = MiniAppWindow.MinimumClient(rECT5.Left, rECT5.Top, rECT5.Right, rECT5.Bottom, num);
		int item = tuple.W;
		int item2 = tuple.H;
		int num9 = num3 - num5 - num7;
		int num10 = num4 - num6 - num8;
		bool flag3 = ((!exact) ? (num9 >= item && num10 >= item2) : (num9 == item && num10 == item2));
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(92, 11);
		defaultInterpolatedStringHandler.AppendFormatted(when);
		defaultInterpolatedStringHandler.AppendLiteral(": window ");
		defaultInterpolatedStringHandler.AppendFormatted(Fmt(r));
		defaultInterpolatedStringHandler.AppendLiteral(", client ");
		defaultInterpolatedStringHandler.AppendFormatted(Fmt(rECT));
		defaultInterpolatedStringHandler.AppendLiteral(", visible frame ");
		defaultInterpolatedStringHandler.AppendFormatted(flag ? Fmt(value) : "(DWM gave none)");
		defaultInterpolatedStringHandler.AppendLiteral(", ");
		defaultInterpolatedStringHandler.AppendLiteral("the content's window ");
		object value3;
		if (rECT2.HasValue)
		{
			Native.RECT valueOrDefault3 = rECT2.GetValueOrDefault();
			value3 = Fmt(valueOrDefault3);
		}
		else
		{
			value3 = "(none)";
		}
		defaultInterpolatedStringHandler.AppendFormatted((string?)value3);
		defaultInterpolatedStringHandler.AppendLiteral(", XAML's root ");
		defaultInterpolatedStringHandler.AppendFormatted(num3);
		defaultInterpolatedStringHandler.AppendLiteral("x");
		defaultInterpolatedStringHandler.AppendFormatted(num4);
		defaultInterpolatedStringHandler.AppendLiteral(" px = ");
		defaultInterpolatedStringHandler.AppendFormatted(mini.Shell.ActualWidth, "F1");
		defaultInterpolatedStringHandler.AppendLiteral("x");
		defaultInterpolatedStringHandler.AppendFormatted(mini.Shell.ActualHeight, "F1");
		defaultInterpolatedStringHandler.AppendLiteral(" pt at scale ");
		defaultInterpolatedStringHandler.AppendFormatted(num, "F2");
		defaultInterpolatedStringHandler.AppendFormatted(value2);
		say(defaultInterpolatedStringHandler.ToStringAndClear());
		say($"  the content's last column x={rECT4.Right - 1}, last row y={rECT4.Bottom - 1}; in sight up to x={a.Right - 1}, y={a.Bottom - 1}; inside the visible frame by left {rECT4.Left - value.Left}, top {rECT4.Top - value.Top}, right {value.Right - rECT4.Right}, bottom {value.Bottom - rECT4.Bottom}; cut off: left {num5}, top {num6}, right {num7}, bottom {num8}; seen {(double)num9 / num:F1}x{(double)num10 / num:F1} pt" + (flag2 ? "" : " â€” content out of sight") + (flag3 ? "" : (exact ? $" â€” should be {(double)item / num:F1}x{(double)item2 / num:F1}" : $" â€” less than {(double)item / num:F1}x{(double)item2 / num:F1}")));
		return flag2 && flag3;
	}

	private static async Task<bool> SayTop(MiniWindow mini, string folder, string when, Action<string> say, Native.RECT? clip = null)
	{
		nint hwnd = WindowNative.GetWindowHandle(mini);
		MiniShell shell = mini.Shell;
		double scale = shell.XamlRoot?.RasterizationScale ?? 1.0;
		AppWindowTitleBar bar = mini.AppWindow.TitleBar;
		Point origin = shell.TransformToVisual(null).TransformPoint(new Point(0f, 0f));
		bool ok = Math.Abs(origin.X) < 0.5 && Math.Abs(origin.Y) < 0.5;
		double row = shell.PoseRowHeight;
		Rect title = shell.PoseTitle();
		bool inRow = title.Y >= -0.5 && title.Y + title.Height <= row + 0.5;
		ok = ok && inRow;
		var (pixels, w, h) = await Task.Run(() => Capture(hwnd));
		Native.GetWindowRect(hwnd, out var window);
		if (DwmGetWindowAttribute(hwnd, 9, out var value, Marshal.SizeOf<Native.RECT>()) != 0)
		{
			value = window;
		}
		Native.RECT content = MiniWindow.ContentRect(hwnd).GetValueOrDefault(window);
		Native.RECT shown = Cut(value, window);
		if (clip.HasValue)
		{
			Native.RECT valueOrDefault = clip.GetValueOrDefault();
			shown = Cut(shown, valueOrDefault);
		}
		int top = content.Top - window.Top;
		(int, int)? ink = Ink(title);
		(int, int)? ink2 = Ink(shell.PoseSideName());
		int num = (int)Math.Round(12.0 * scale);
		bool flag = !ink.HasValue || ink.GetValueOrDefault().Item1 >= num;
		ok = ok && flag;
		say($"{when}, the top: the title bar's row {row:F0} pt = {Math.Round(row * scale):F0} px, Windows' caption buttons {bar.Height} px high ({bar.PreferredHeightOption}); the content's top {top - (shown.Top - window.Top)} px under the window's visible top; XAML's root at {origin.X:F1},{origin.Y:F1}; the page's title {title.Y:F1}..{title.Y + title.Height:F1} pt{(inRow ? "" : " â€” out of the row")}, its letters {Said(ink)} px{(flag ? "" : $" â€” less than {num} px under the content's top")}; the list's name's {Said(ink2)} px");
		int num2 = shown.Left - window.Left;
		int num3 = shown.Top - window.Top;
		int width = shown.Width;
		int height = shown.Height;
		if (width > 0 && height > 0 && num2 >= 0 && num3 >= 0 && num2 + width <= w && num3 + height <= h)
		{
			byte[] array = new byte[width * height * 4];
			for (int num4 = 0; num4 < height; num4++)
			{
				System.Buffer.BlockCopy(pixels, ((num3 + num4) * w + num2) * 4, array, num4 * width * 4, width * 4);
			}
			for (int num5 = 3; num5 < array.Length; num5 += 4)
			{
				array[num5] = byte.MaxValue;
			}
			await SavePng(array, width, height, Path.Combine(folder, "top-" + when + ".png"));
		}
		return ok;
		(int First, int Last)? Ink(Rect r)
		{
			int num6 = Math.Max(0, content.Left - window.Left + (int)Math.Floor(r.X * scale));
			int num7 = Math.Min(w, content.Left - window.Left + (int)Math.Ceiling((r.X + r.Width) * scale));
			int num8 = Math.Max(Math.Max(0, top), shown.Top - window.Top);
			int num9 = Math.Min(h, top + (int)Math.Ceiling(row * scale));
			int num10 = -1;
			int num11 = -1;
			for (int i = num8; i < num9; i++)
			{
				for (int j = num6; j < num7; j++)
				{
					int num12 = (i * w + j) * 4;
					if (!(0.0722 * (double)(int)pixels[num12] + 0.7152 * (double)(int)pixels[num12 + 1] + 0.2126 * (double)(int)pixels[num12 + 2] < 178.5))
					{
						if (num10 < 0)
						{
							num10 = i;
						}
						num11 = i;
						break;
					}
				}
			}
			if (num10 >= 0)
			{
				return (num10 - top, num11 - top);
			}
			return null;
		}
		static string Said((int First, int Last)? tuple2)
		{
			if (tuple2.HasValue)
			{
				(int, int) valueOrDefault2 = tuple2.GetValueOrDefault();
				return $"rows {valueOrDefault2.Item1}..{valueOrDefault2.Item2}";
			}
			return "none found";
		}
	}

	private static Native.RECT Rect(int l, int t, int r, int b)
	{
		return new Native.RECT
		{
			Left = l,
			Top = t,
			Right = r,
			Bottom = b
		};
	}

	private static Native.RECT Cut(Native.RECT a, Native.RECT b)
	{
		return Rect(Math.Max(a.Left, b.Left), Math.Max(a.Top, b.Top), Math.Min(a.Right, b.Right), Math.Min(a.Bottom, b.Bottom));
	}

	private static string Fmt(Native.RECT r)
	{
		return $"{r.Left},{r.Top} {r.Width}x{r.Height}";
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out Native.RECT value, int size);

	private static async Task SongCardPictures(Stage stage, string folder)
	{
		Track song = Track.Demo;
		UiMessage state = State();
		state.Track = new TrackState(song, song.Position, DateTimeOffset.Now.ToUnixTimeMilliseconds(), song.ArtworkKey);
		App.Pose(state);
		MiniShell.PosedDark = true;
		MiniShell shell = new MiniShell();
		await stage.Show(shell, 620.0, 540.0, Look.Brush(Look.Gray(0.16)));
		shell.Pose(MiniShell.Page.Home);
		await stage.Save(Path.Combine(folder, "miniapp-song.png"));
		Track track = song with
		{
			Playing = false
		};
		App.Pose(new UiMessage
		{
			Type = "state",
			Settings = state.Settings,
			Login = state.Login,
			Licence = state.Licence,
			Update = state.Update,
			Mixer = state.Mixer,
			Track = new TrackState(track, track.Position, DateTimeOffset.Now.ToUnixTimeMilliseconds(), track.ArtworkKey)
		});
		await stage.Save(Path.Combine(folder, "miniapp-song-replace.png"), 0.06);
		shell.PoseSkip();
		await stage.Save(Path.Combine(folder, "miniapp-song-bounce.png"), 0.05);
		await stage.Save(Path.Combine(folder, "miniapp-song-paused.png"));
		shell.Unhook();
		MiniShell.PosedDark = null;
		await NowPlayingPictures(stage, folder);
	}



	private static string Now()
	{
		using Process process = Process.GetCurrentProcess();
		return $"private {(double)process.PrivateMemorySize64 / 1048576.0,4:F0} MB, working set {(double)process.WorkingSet64 / 1048576.0,4:F0} MB, managed {(double)GC.GetTotalMemory(forceFullCollection: false) / 1048576.0,5:F1} MB (heap committed {(double)GC.GetGCMemoryInfo().TotalCommittedBytes / 1048576.0,4:F0} MB)";
	}

	private static string Settled()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		return Now();
	}

	private static async Task WallpaperPictures(Stage stage, string folder)
	{
		App.Pose(State());
		string licence = "trial";
		string root = Path.Combine(Path.GetTempPath(), "melora-wallpapers-render");
		WallpaperGallery store;
		WallpaperView view;
		using (HttpClient http = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(30L)
		})
		{
			BundledWallpapers files = new BundledWallpapers(new WallpaperFiles(http, null, root));
			store = new WallpaperGallery(files, null, () => licence);
			double height = Math.Round(780.0);
			view = new WallpaperView(store, files, 1200.0, delegate
			{
			}, delegate(string? m, WallpaperTarget target)
			{
				store.ApplyAsync(m, target);
			}, 2.0, long.MaxValue)
			{
				PlainRow = true,
				Displays = () => new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "\\\\?\\DISPLAY#POSE#1", "\\\\?\\DISPLAY#POSE#2" }),
				SpanOn = () => true,
				SetSpan = delegate
				{
				}
			};
			await stage.Show(view, 1200.0, height, Look.Brush(Colors.Black));
			await store.OpenAsync();
			Console.WriteLine($"catalog: {store.State} {store.Items.Count} wallpapers, {string.Join(' ', store.Categories)}");
			await Ready(store.Items.Take(9));
			await Write("gallery");
			store.Pose(null, "pagoda-street", null, "pagoda-street");
			await Write("gallery-getting");
			store.Pose(null, "sphinx", "sphinx");
			await Write("gallery-on-desktop");
			store.Pose(null, "pagoda-street", "pagoda-street", null, null, panelHidden: false, "pagoda-street");
			await Write("gallery-on-both");
			view.PoseMenu();
			await Write("gallery-set-menu");
			view.CloseMenu();
			store.Pose(null, "amour-heart", "lemons-sea", null, null, panelHidden: false, "amour-heart");
			await Write("gallery-on-lock");
			store.Pose(null, "lemons-sea", null, null, null, panelHidden: true);
			await Write("gallery-hidden");
			store.Pose("Cars");
			await Write("gallery-cars");
			licence = "trialOver";
			store.Pose(null, "lemons-sea");
			await Write("gallery-over");
			licence = "trial";
			store.Pose(null, "amour-heart");
			await store.ApplyAsync();
			string text = Path.Combine(files.Library, "amour-heart.jpg");
			Console.WriteLine("full file: " + (File.Exists(text) ? new FileInfo(text).Length.ToString(CultureInfo.InvariantCulture) : "missing") + " problem: " + (store.Problem ?? "none"));
			licence = "activated";
			store.Pose(null, store.Items.FirstOrDefault()?.Id);
			await Write("gallery-tabs");
			store.Pose("Ambient", "melora-misty-redwoods");
			await Write("gallery-ambient");
			store.Pose("Space", "melora-ringed-planet");
			await Write("gallery-space");
			store.Select(store.Shown.First((Wallpaper wallpaper) => wallpaper.Id == "melora-synthwave-horizon"));
			await Write("gallery-space-picked");
			string originalKept = Path.Combine(files.Library, "melora-ringed-planet.jpg");
			File.Delete(originalKept);
			store.Pose("Space", "melora-ringed-planet");
			await store.ApplyAsync();
			Console.WriteLine("bundled full file: " + (File.Exists(originalKept) ? new FileInfo(originalKept).Length.ToString(CultureInfo.InvariantCulture) : "missing") + " problem: " + (store.Problem ?? "none"));
			WallpaperView thin = new WallpaperView(store, files, 930.0, delegate
			{
			}, delegate
			{
			}, 2.0, long.MaxValue)
			{
				PlainRow = true
			};
			store.Pose("Painted", "melora-valley-cabin");
			await stage.Show(thin, 930.0, Math.Round(604.5), Look.Brush(Colors.Black));
			foreach (Wallpaper w in store.Shown.Take(9).ToList())
			{
				await thin.LoadThumbnail(w);
				await thin.LoadPreview(w);
			}
			store.Pose("Painted", "melora-valley-cabin");
			await stage.Save(Path.Combine(folder, "gallery-narrow.png"), 0.6);
			thin.Detach();
			BundledWallpapers files2 = new BundledWallpapers(new WallpaperFiles(http, new Uri("http://127.0.0.1:9/"), root));
			WallpaperGallery offline = new WallpaperGallery(files2, null, () => "activated");
			WallpaperView offlineView = new WallpaperView(offline, files2, 1200.0, delegate
			{
			}, delegate
			{
			}, 2.0, long.MaxValue)
			{
				PlainRow = true
			};
			await stage.Show(offlineView, 1200.0, height, Look.Brush(Colors.Black));
			await offline.OpenAsync();
			Console.WriteLine($"offline: {offline.State} {offline.Items.Count} wallpapers, {string.Join(' ', offline.Categories)}");
			foreach (Wallpaper w in offline.Shown.Take(9).ToList())
			{
				await offlineView.LoadThumbnail(w);
				await offlineView.LoadPreview(w);
			}
			offline.Pose(null, offline.Items.FirstOrDefault()?.Id);
			await stage.Save(Path.Combine(folder, "gallery-offline.png"), 0.6);
			offlineView.Detach();
			licence = "trial";
			WallpaperView real = new WallpaperView(store, files, 1200.0, delegate
			{
			}, delegate
			{
			}, 2.0, 33554432L);
			store.Pose(null, "sphinx");
			await stage.Show(real, 1200.0, height, Look.Brush(Colors.Black));
			await real.LoadThumbnails(store.Shown);
			Wallpaper selected = store.Selected;
			if ((object)selected != null)
			{
				await real.LoadPreview(selected);
			}
			real.ScrollToSelected(animate: false);
			await stage.Save(Path.Combine(folder, "gallery-window.png"));
			real.Detach();
			licence = "activated";
			WallpaperView longRow = new WallpaperView(store, files, 1200.0, delegate
			{
			}, delegate
			{
			}, 2.0, 33554432L);
			store.Pose(null, "melora-ringed-planet");
			await stage.Show(longRow, 1200.0, height, Look.Brush(Colors.Black));
			await longRow.LoadThumbnails(store.Shown);
			Wallpaper selected2 = store.Selected;
			if ((object)selected2 != null)
			{
				await longRow.LoadPreview(selected2);
			}
			longRow.ScrollToSelected(animate: false);
			await stage.Save(Path.Combine(folder, "gallery-window-long.png"));
			Console.WriteLine($"long row: {store.Shown.Count} paintings, {longRow.HeldBitmaps().Count} pictures held");
			longRow.Detach();
			licence = "trial";
			store.PoseFailed();
			WallpaperView content = new WallpaperView(store, files, 1200.0, delegate
			{
			}, delegate
			{
			}, 2.0, 33554432L)
			{
				PlainRow = true
			};
			await stage.Show(content, 1200.0, height, Look.Brush(Colors.Black));
			store.PoseFailed();
			await stage.Save(Path.Combine(folder, "gallery-failed.png"));
		}
		async Task Ready(IEnumerable<Wallpaper> list)
		{
			foreach (Wallpaper w2 in list.ToList())
			{
				await view.LoadThumbnail(w2);
				await view.LoadPreview(w2);
			}
		}
		async Task Write(string name)
		{
			await Ready(store.Shown.Take(9));
			await stage.Save(Path.Combine(folder, name + ".png"), 0.6);
		}
	}

	private static async Task GalleryMemory(Stage stage, string folder)
	{
		List<string> lines = new List<string>();
		string text = Path.Combine(Path.GetTempPath(), "melora-wallpapers-render");
		KeptPaintings keptPaintings = KeptPaintings.In(text);
		BundledWallpapers files = new BundledWallpapers(keptPaintings);
		if (keptPaintings.Ids.Count + files.Own.Items.Count < 3)
		{
			Say("fewer than 3 paintings kept in " + text + ": run --render-wallpapers first (it fetches them)");
			await File.WriteAllLinesAsync(Path.Combine(folder, "gallery-memory.txt"), lines);
			return;
		}
		List<string> list = Environment.GetCommandLineArgs().SkipWhile((string a) => a != "--render-gallery-memory").Skip(2)
			.ToList();
		double result;
		double scale = list.Select((string w) => (!double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out result)) ? 0.0 : result).FirstOrDefault((double s) => s > 0.0, 1.0);
		bool open = list.Contains("open");
		App.Pose(State(new LicenceState("activated", 0, null, null)));
		WallpaperGallery store = new WallpaperGallery(files, null, () => "activated");
		double height = Math.Round(780.0);
		SolidColorBrush black = Look.Brush(Colors.Black);
		Say($"{keptPaintings.Ids.Count} paintings kept and {files.Own.Items.Count} bundled; the window {1200.0} DIPs wide at {scale.ToString(CultureInfo.InvariantCulture)}x" + (open ? "; a second window stays open" : ""));
		Stage own = null;
		if (open)
		{
			await stage.Show(new TextBlock
			{
				Text = "Settings",
				Margin = new Thickness(24.0),
				FontSize = 20.0
			}, 400.0, 300.0, black);
			own = new Stage();
			await own.Ready();
		}
		Stage gallery = own ?? stage;
		Say("before the gallery:   " + Settled());
		WallpaperView view = new WallpaperView(store, files, 1200.0, delegate
		{
		}, delegate
		{
		}, scale, 33554432L);
		for (int round = 1; round <= 2; round++)
		{
			string again = ((round > 1) ? " (again)" : "");
			if (round > 1)
			{
				gallery.Unhide();
				if (open)
				{
					stage.Unhide();
				}
				view.Opened();
			}
			await gallery.Show(view, 1200.0, height, black);
			await store.OpenAsync();
			await view.LoadThumbnails(store.Shown);
			await Task.Delay(500);
			if (round == 1)
			{
				Say("row loaded:           " + Now());
			}
			for (int i = 1; i < store.Shown.Count; i++)
			{
				store.Move((round == 1) ? 1 : (-1));
				await Task.Delay(450);
			}
			await Task.Delay(800);
			Say("after every painting" + again + ": " + Now());
			List<WeakReference> held = (from b in view.HeldBitmaps()
				select new WeakReference(b)).ToList();
			gallery.Hide();
			view.Forget();
			await Task.Delay(1000);
			Say("just closed:          " + Now());
			if (open)
			{
				await Task.Delay(4000);
				Say("5 s on, untrimmed:    " + Now());
				await App.TrimMemory(() => true, workingSet: false);
				await Task.Delay(1000);
				Say("trimmed, other open:  " + Now());
				stage.Hide();
			}
			await App.TrimMemory(() => true);
			await Task.Delay(1000);
			Say("all closed, trimmed:  " + Now());
			Say($"pictures still held by managed code: {held.Count((WeakReference w) => w.IsAlive)} of {held.Count}");
		}
		await Task.Delay(5000);
		Say("5 s on:               " + Now());
		view.Detach();
		if (own != null)
		{
			own.Close();
			await App.TrimMemory(() => true);
			await Task.Delay(1000);
			Say("its window closed:    " + Now());
		}
		await File.WriteAllLinesAsync(Path.Combine(folder, "gallery-memory.txt"), lines);
		void Say(string s)
		{
			lines.Add(s);
			Console.WriteLine(s);
		}
	}

	private static async Task NowPlayingPictures(Stage stage, string folder)
	{
		byte[] cover = await PosedCover(640, 0);
		LicenceState licence = new LicenceState("free", 0, null, null);
		LicenceState licence2 = new LicenceState("trial", 2, null, null);
		LicenceState licence3 = new LicenceState("trialOver", 0, null, null);
		LicenceState licence4 = new LicenceState("activated", 0, "MLRA-7Q4K-M2XP-9WRT-HB3C", null);
		NowPose[] array = new NowPose[21]
		{
			new NowPose("np-song", Dark: true, licence),
			new NowPose("np-song-light", Dark: false, licence),
			new NowPose("np-song-nocover", Dark: true, licence, null, "album", Song: true, Cover: false),
			new NowPose("np-song-nocover-light", Dark: false, licence, null, "album", Song: true, Cover: false),
			new NowPose("np-song-long", Dark: true, licence, null, "album", Song: true, Cover: true, Long: true),
			new NowPose("np-song-long-paused-light", Dark: false, licence, null, "album", Song: true, Cover: true, Long: true, Paused: true),
			new NowPose("np-song-paused", Dark: true, licence, null, "album", Song: true, Cover: true, Long: false, Paused: true),
			new NowPose("np-trial-2d", Dark: true, licence2, TimeSpan.FromDays(2)),
			new NowPose("np-trial-1d", Dark: true, licence2, new TimeSpan(1, 23, 59, 12)),
			new NowPose("np-trial-1d-light", Dark: false, licence2, new TimeSpan(1, 5, 42, 7)),
			new NowPose("np-trial-hours", Dark: true, licence2, new TimeSpan(23, 59, 12)),
			new NowPose("np-trial-minutes-light", Dark: false, licence2, new TimeSpan(0, 4, 9)),
			new NowPose("np-trial-idle", Dark: true, licence2, new TimeSpan(1, 23, 59, 12), "album", Song: false),
			new NowPose("np-trial-white", Dark: false, licence2, new TimeSpan(9, 3, 1), "white"),
			new NowPose("np-trial-black", Dark: true, licence2, new TimeSpan(9, 3, 1), "black"),
			new NowPose("np-trial-glass", Dark: true, licence2, new TimeSpan(9, 3, 1), "glass"),
			new NowPose("np-trial-ranout", Dark: true, licence2, TimeSpan.FromSeconds(-1L)),
			new NowPose("np-over", Dark: true, licence3),
			new NowPose("np-over-light", Dark: false, licence3),
			new NowPose("np-yours", Dark: true, licence4),
			new NowPose("np-yours-light", Dark: false, licence4)
		};
		NowPose[] array2 = array;
		foreach (NowPose pose in array2)
		{
			UiMessage state = State(pose.Licence);
			state.Settings.MiniTheme = pose.Theme;
			if (pose.Song)
			{
				Track track = Track.Demo with
				{
					Playing = !pose.Paused,
					ArtworkKey = (pose.Cover ? "demo:golden-hour" : ""),
					Title = (pose.Long ? "Golden Hour (Extended Night Drive Version) [with The Paper Moons]" : Track.Demo.Title),
					Artist = (pose.Long ? "Nova Lane, The Paper Moons and the Night Signals Orchestra" : Track.Demo.Artist)
				};
				state.Track = new TrackState(track, track.Position, DateTimeOffset.Now.ToUnixTimeMilliseconds(), track.ArtworkKey);
				state.Artwork = (pose.Cover ? cover : null);
				state.Tint = 4292919440u;
			}
			App.Pose(state);
			MiniShell.PosedDark = pose.Dark;
			MiniShell shell = new MiniShell();
			await shell.Taking;
			Grid content = new Grid
			{
				Width = 620.0,
				Height = 540.0,
				Clip = new RectangleGeometry
				{
					Rect = new Rect(0f, 0f, 620f, 540f)
				},
				Children = { (UIElement)shell }
			};
			await stage.Show(content, 620.0, 540.0, Look.Brush(Look.Gray(pose.Dark ? 0.16 : 0.95)));
			TimeSpan? left = pose.Left;
			if (left.HasValue)
			{
				TimeSpan valueOrDefault = left.GetValueOrDefault();
				state.Licence = state.Licence with
				{
					TrialEndsMs = DateTimeOffset.UtcNow.Add(valueOrDefault).ToUnixTimeMilliseconds()
				};
			}
			shell.Pose(MiniShell.Page.Home);
			await stage.Save(Path.Combine(folder, "miniapp-" + pose.Name + ".png"));
			shell.Unhook();
		}
		MiniShell.PosedDark = null;
	}

	private static async Task<bool> SoftEdge(string folder)
	{
		List<string> lines = new List<string>();
		App app = (App)Application.Current;
		MiniWindow mini = app.PoseMini();
		UiMessage m = State();
		m.Settings.MiniTheme = "black";
		m.Settings.Other = new Dictionary<string, JsonElement> { ["miniTourSeen"] = JsonSerializer.SerializeToElement(value: true) };
		m.Track = new TrackState(Track.Demo with
		{
			ArtworkKey = "demo:golden-hour"
		}, 74.0, DateTimeOffset.Now.ToUnixTimeMilliseconds(), "demo:golden-hour");
		UiMessage uiMessage = m;
		uiMessage.Artwork = await PosedCover(640, 0);
		m.Tint = 4292919440u;
		App.Pose(m);
		mini.OpenOffScreen();
		await mini.Shell.Taking;
		double scale = mini.Shell.XamlRoot?.RasterizationScale ?? 1.0;
		mini.AppWindow.Resize(new SizeInt32((int)Math.Round(620.0 * scale), (int)Math.Round(440.0 * scale)));
		nint hwnd = WindowNative.GetWindowHandle(mini);
		Say($"scale {scale:F2}");
		bool ok = true;
		MiniShell.Page[] array = new MiniShell.Page[3]
		{
			MiniShell.Page.Island,
			MiniShell.Page.Lyrics,
			MiniShell.Page.Home
		};
		for (int i = 0; i < array.Length; i++)
		{
			MiniShell.Page page = array[i];
			mini.Shell.Pose(page);
			await Task.Delay(1200);
			(byte[], int, int) tuple = await Task.Run(() => Capture(hwnd));
			byte[] top = tuple.Item1;
			int w = tuple.Item2;
			int h = tuple.Item3;
			double cpuTop = await Cpu();
			mini.Shell.PoseScroll(40.0);
			await Task.Delay(500);
			double scrolled = mini.Shell.PoseScrolled;
			bool on = mini.Shell.PoseEdgeOn;
			byte[] down = (await Task.Run(() => Capture(hwnd))).Item1;
			double cpuDown = await Cpu();
			ShapedWindow.GetWindowRect(hwnd, out var rect);
			ShapedWindow.POINT point = default(ShapedWindow.POINT);
			ClientToScreen(hwnd, ref point);
			int num = point.X - rect.Left;
			int num2 = point.Y - rect.Top;
			Rect r = mini.Shell.PoseCards();
			int x0 = num + (int)Math.Ceiling(r.X * scale) + 2;
			int x1 = Math.Min(w, num + (int)Math.Floor((r.X + r.Width) * scale) - 2);
			int y0 = num2 + (int)Math.Ceiling(r.Y * scale);
			int y1 = Math.Min(h, num2 + (int)Math.Floor((r.Y + r.Height) * scale));
			int d = (int)Math.Round(scrolled * scale);
			int band = (int)Math.Round(10.0 * scale);
			string preview = "";
			SwapChainPanel swapChainPanel = SwapPanel(mini.Shell);
			if ((object)swapChainPanel != null)
			{
				Rect p = swapChainPanel.TransformToVisual(mini.Shell).TransformBounds(new Rect(0.0, 0.0, swapChainPanel.ActualWidth, swapChainPanel.ActualHeight));
				int px0 = Math.Max(x0, num + (int)Math.Ceiling(p.X * scale));
				int px1 = Math.Min(x1, num + (int)Math.Floor((p.X + p.Width) * scale));
				int py0 = Math.Max(y0 + band, num2 + (int)Math.Ceiling(p.Y * scale));
				int py1 = Math.Min(y1, num2 + (int)Math.Floor((p.Y + p.Height) * scale));
				int litDown = await Lit(hwnd, px0, px1, py0, py1);
				mini.Shell.PoseScroll(0.0);
				await Task.Delay(500);
				int num3 = await Lit(hwnd, px0, px1, py0 + d, Math.Min(y1, py1 + d));
				preview = $"; the preview's lit pixels, most of 8 looks: {num3} at the top, {litDown} scrolled";
				if (num3 > 50 && litDown < num3 / 10)
				{
					ok = false;
					preview += " â€” blank through the surface";
				}
				double bottom = p.Y - r.Y + scrolled + p.Height;
				mini.Shell.PoseScroll(bottom - 10.0);
				await Task.Delay(400);
				bool near = mini.Shell.PoseEdgeOn;
				mini.Shell.PoseScroll(bottom + 20.0);
				await Task.Delay(400);
				bool poseEdgeOn = mini.Shell.PoseEdgeOn;
				preview = preview + "; the edge with the preview's last 10 in view " + (near ? "on" : "off") + ", past it " + (poseEdgeOn ? "on" : "off");
				if (on || near || !poseEdgeOn)
				{
					ok = false;
					preview += " â€” wrong";
				}
			}
			else if (!on && scrolled > 0.0)
			{
				ok = false;
				Say($"{page}: the edge is off while scrolled");
			}
			mini.Shell.PoseScroll(0.0);
			await Task.Delay(500);
			byte[] item = (await Task.Run(() => Capture(hwnd))).Item1;
			(double, double) tuple2 = Diff(down, top, w, x0, x1, y0 + band + 2, y1 - d - 2, d);
			double item2 = tuple2.Item1;
			double share = tuple2.Item2;
			tuple2 = Diff(item, top, w, x0, x1, y0, y1, 0);
			double item3 = tuple2.Item1;
			double backShare = tuple2.Item2;
			double kept = Kept(down, top, w, x0, x1, y0, y0 + band, d, (x0 + x1) / 2, y0 + 3);
			Say($"{page}: scrolled {scrolled:F0}, the edge {(on ? "on" : "off")}; under the edge vs drawn plainly: mean {item2:F2}, {share:F2}% of pixels off; the band keeps {kept * 100.0:F0}%; back at the top vs before: mean {item3:F2}, {backShare:F2}% off; CPU {cpuTop:F2}% at the top, {cpuDown:F2}% scrolled{preview}");
			await SavePng(top, w, h, Path.Combine(folder, "soft-edge-" + page.ToString().ToLowerInvariant() + "-top.png"));
			await SavePng(down, w, h, Path.Combine(folder, "soft-edge-" + page.ToString().ToLowerInvariant() + "-scrolled.png"));
			bool flag = page == MiniShell.Page.Island;
			if (flag)
			{
				bool flag2 = scrolled < 20.0 || share > 0.5 || backShare > 0.5;
				if (!flag2)
				{
					bool flag3 = ((kept < 0.25 || kept > 0.8) ? true : false);
					flag2 = flag3;
				}
				flag = flag2;
			}
			if (flag)
			{
				Say("Island: the edge isn't drawn as the plain cards are");
				ok = false;
			}
		}
		mini.Hide();
		await File.WriteAllLinesAsync(Path.Combine(folder, "soft-edge.txt"), lines);
		return ok;
		void Say(string s)
		{
			lines.Add(s);
			Console.WriteLine(s);
		}
	}

	private static (double Mean, double Share) Diff(byte[] a, byte[] b, int w, int x0, int x1, int y0, int y1, int dy)
	{
		long num = 0L;
		long num2 = 0L;
		long num3 = 0L;
		for (int i = y0; i < y1; i++)
		{
			for (int j = x0; j < x1; j++)
			{
				int num4 = (i * w + j) * 4;
				int num5 = ((i + dy) * w + j) * 4;
				int num6 = 0;
				for (int k = 0; k < 3; k++)
				{
					int num7 = Math.Abs(a[num4 + k] - b[num5 + k]);
					num += num7;
					num6 = Math.Max(num6, num7);
				}
				if (num6 > 24)
				{
					num3++;
				}
				num2++;
			}
		}
		if (num2 != 0L)
		{
			return (Mean: (double)num / (3.0 * (double)num2), Share: 100.0 * (double)num3 / (double)num2);
		}
		return (Mean: 0.0, Share: 0.0);
	}

	private static double Kept(byte[] down, byte[] top, int w, int x0, int x1, int y0, int y1, int dy, int bx, int by)
	{
		int num = (by * w + bx) * 4;
		double num2 = 0.0;
		double num3 = 0.0;
		for (int i = y0; i < y1; i++)
		{
			for (int j = x0; j < x1; j++)
			{
				int num4 = (i * w + j) * 4;
				int num5 = ((i + dy) * w + j) * 4;
				for (int k = 0; k < 3; k++)
				{
					num2 += (double)Math.Abs(down[num4 + k] - top[num + k]);
					num3 += (double)Math.Abs(top[num5 + k] - top[num + k]);
				}
			}
		}
		if (num3 != 0.0)
		{
			return num2 / num3;
		}
		return 1.0;
	}

	private static SwapChainPanel? SwapPanel(UIElement root)
	{
		Stack<DependencyObject> stack = new Stack<DependencyObject>(new global::_003C_003Ez__ReadOnlySingleElementList<DependencyObject>(root));
		while (stack.Count > 0)
		{
			DependencyObject dependencyObject = stack.Pop();
			if (dependencyObject is SwapChainPanel { ActualWidth: >0.0 } swapChainPanel)
			{
				return swapChainPanel;
			}
			for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dependencyObject); i++)
			{
				stack.Push(VisualTreeHelper.GetChild(dependencyObject, i));
			}
		}
		return null;
	}

	private static async Task<int> Lit(nint hwnd, int x0, int x1, int y0, int y1)
	{
		int most = 0;
		for (int n = 0; n < 8; n++)
		{
			(byte[], int, int) obj = await Task.Run(() => Capture(hwnd));
			byte[] item = obj.Item1;
			int item2 = obj.Item2;
			int num = 0;
			for (int num2 = y0; num2 < y1; num2++)
			{
				for (int num3 = x0; num3 < x1; num3++)
				{
					int num4 = (num2 * item2 + num3) * 4;
					if (Math.Max(item[num4], Math.Max(item[num4 + 1], item[num4 + 2])) > 80)
					{
						num++;
					}
				}
			}
			most = Math.Max(most, num);
			await Task.Delay(300);
		}
		return most;
	}

	private static async Task<double> Cpu()
	{
		using Process p = Process.GetCurrentProcess();
		TimeSpan before = p.TotalProcessorTime;
		Stopwatch sw = Stopwatch.StartNew();
		await Task.Delay(3000);
		p.Refresh();
		return (p.TotalProcessorTime - before).TotalMilliseconds / sw.Elapsed.TotalMilliseconds / (double)Environment.ProcessorCount * 100.0;
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private unsafe static bool ClientToScreen(nint hwnd, ref ShapedWindow.POINT point)
	{
		int num;
		fixed (ShapedWindow.POINT* _point_native = &point)
		{
			num = __PInvoke(hwnd, _point_native);
		}
		return num != 0;
		[DllImport("user32.dll", EntryPoint = "ClientToScreen", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __hwnd_native, ShapedWindow.POINT* __point_native);
	}

	private static async Task Timing(string folder, bool ahead)
	{
		List<string> lines = new List<string>();
		App app = (App)Application.Current;
		byte[] art = await PosedCover(640, 0);
		double before = Startup.Now;
		MiniWindow mini = app.PoseMini();
		App.Pose(Playing(74.0, art));
		Startup.Mark("state");
		if (ahead)
		{
			mini.Prepare();
			await mini.Shell.Taking;
			Startup.Mark("prepared");
			await Task.Delay(1000);
			Startup.Mark("click");
			before = Startup.Now;
		}
		mini.OpenOffScreen();
		await mini.Shell.Taking;
		Startup.Mark("taken");
		await Frames(2);
		Startup.Mark("drawn");
		Say($"performance: {Performance.Current.Stop}");
		Say("start: " + Startup.Line());
		Say(ahead ? $"start: started ahead, the click to drawn {Startup.Now - before:F0} ms" : $"start: window made, content built with the state, shown and drawn {Startup.Now - before:F0} ms");
		Say("memory: open " + Memory());
		Stopwatch sw = new Stopwatch();
		List<double> each = new List<double>();
		for (int i = 0; i < 60; i++)
		{
			UiMessage m = Playing(75.0 + (double)i * 0.5, null);
			sw.Restart();
			App.Pose(m);
			await mini.Shell.Taking;
			each.Add(sw.Elapsed.TotalMilliseconds);
		}
		Say("state (song moving on): " + Stats(each));
		each.Clear();
		for (int j = 0; j < 60; j++)
		{
			double v = 0.2 + (double)j * 0.01;
			sw.Restart();
			mini.Shell.PoseChange(delegate(MeloraSettings s)
			{
				s.GlassTint = v;
			});
			each.Add(sw.Elapsed.TotalMilliseconds);
		}
		Say("setting slider step: " + Stats(each));
		await Task.Delay(200);
		int sent = app.SentToMelora;
		sw.Restart();
		for (int i = 0; i < 60; i++)
		{
			double v2 = 0.8 - (double)i * 0.01;
			mini.Shell.PoseChange(delegate(MeloraSettings s)
			{
				s.GlassTint = v2;
			});
			await Task.Delay(8);
		}
		double dragged = sw.Elapsed.TotalMilliseconds;
		await Task.Delay(100);
		Say($"setting slider dragged {dragged:F0} ms, 60 steps: {app.SentToMelora - sent} settings messages to Melora.exe");
		MiniShell.Page[] values = Enum.GetValues<MiniShell.Page>();
		foreach (MiniShell.Page page in values)
		{
			sw.Restart();
			mini.Shell.Pose(page);
			double built = sw.Elapsed.TotalMilliseconds;
			mini.Shell.UpdateLayout();
			double laid = sw.Elapsed.TotalMilliseconds;
			await Frames(2);
			double totalMilliseconds = sw.Elapsed.TotalMilliseconds;
			using Process process = Process.GetCurrentProcess();
			Say($"page {page}: built {built:F1} ms, laid out {laid - built:F1} ms, drawn {totalMilliseconds:F0} ms (private {(double)process.PrivateMemorySize64 / 1048576.0:F0} MB)");
		}
		List<string> again = new List<string>();
		values = Enum.GetValues<MiniShell.Page>();
		foreach (MiniShell.Page page in values)
		{
			sw.Restart();
			mini.Shell.Pose(page);
			double laid = sw.Elapsed.TotalMilliseconds;
			await Frames(2);
			again.Add($"{page} {laid:F0}/{sw.Elapsed.TotalMilliseconds:F0}");
		}
		Say("pages again (built/drawn ms): " + string.Join(", ", again));
		mini.Shell.Pose(MiniShell.Page.Home);
		await Frames(2);
		Say("memory: every page seen " + Memory());
		byte[] art2 = await PosedCover(640, 1);
		sw.Restart();
		App.Pose(Playing(3.0, art2, "demo:other", "Paper Moons"));
		await mini.Shell.Taking;
		double taken = sw.Elapsed.TotalMilliseconds;
		await Frames(2);
		Say($"song change: taken {taken:F1} ms, drawn {sw.Elapsed.TotalMilliseconds:F0} ms");
		mini.Hide();
		await Task.Delay(1000);
		Say("memory: closed 1 s " + Memory());
		sw.Restart();
		mini.OpenOffScreen();
		await Frames(2);
		Say($"open again after 1 s: drawn {sw.Elapsed.TotalMilliseconds:F0} ms");
		mini.Hide();
		await Task.Delay(App.TrimAfter + TimeSpan.FromSeconds(1L));
		Say($"memory: closed {(App.TrimAfter + TimeSpan.FromSeconds(1L)).TotalSeconds:F0} s {Memory()}");
		sw.Restart();
		mini.OpenOffScreen();
		await Frames(2);
		Say($"open again after that: drawn {sw.Elapsed.TotalMilliseconds:F0} ms");
		Say("memory: open again " + Memory());
		mini.Hide();
		await File.WriteAllLinesAsync(Path.Combine(folder, "timing.txt"), lines);
		static UiMessage Playing(double position, byte[]? artwork, string key = "demo:golden-hour", string title = "Golden Hour")
		{
			UiMessage uiMessage = State();
			uiMessage.Settings.MiniTheme = "album";
			uiMessage.Settings.Other = new Dictionary<string, JsonElement> { ["miniTourSeen"] = JsonSerializer.SerializeToElement(value: true) };
			uiMessage.Settings.Performance = Environment.GetCommandLineArgs().SkipWhile((string a) => !a.StartsWith("--render-timing", StringComparison.Ordinal)).Skip(2)
				.FirstOrDefault() ?? "best";
			uiMessage.Track = new TrackState(Track.Demo with
			{
				ArtworkKey = key,
				Title = title
			}, position, DateTimeOffset.Now.ToUnixTimeMilliseconds(), key);
			uiMessage.Artwork = artwork;
			uiMessage.Tint = 4292919440u;
			return uiMessage;
		}
		void Say(string s)
		{
			lines.Add(s);
			Console.WriteLine(s);
		}
	}

	private static async Task Frames(int n)
	{
		for (int i = 0; i < n; i++)
		{
			TaskCompletionSource done = new TaskCompletionSource();
			Startup.NextFrame(delegate
			{
				done.TrySetResult();
			});
			await done.Task;
		}
	}

	private static string Stats(List<double> ms)
	{
		List<double> list = ms.Order().ToList();
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(34, 4);
		defaultInterpolatedStringHandler.AppendLiteral("median ");
		defaultInterpolatedStringHandler.AppendFormatted(list[list.Count / 2], "F2");
		defaultInterpolatedStringHandler.AppendLiteral(" ms, mean ");
		defaultInterpolatedStringHandler.AppendFormatted(ms.Average(), "F2");
		defaultInterpolatedStringHandler.AppendLiteral(" ms, max ");
		defaultInterpolatedStringHandler.AppendFormatted(list[list.Count - 1], "F1");
		defaultInterpolatedStringHandler.AppendLiteral(" ms (n=");
		defaultInterpolatedStringHandler.AppendFormatted(ms.Count);
		defaultInterpolatedStringHandler.AppendLiteral(")");
		return defaultInterpolatedStringHandler.ToStringAndClear();
	}

	private static string Memory()
	{
		using Process process = Process.GetCurrentProcess();
		return $"private {(double)process.PrivateMemorySize64 / 1048576.0:F0} MB, working set {(double)process.WorkingSet64 / 1048576.0:F0} MB, managed {(double)GC.GetTotalMemory(forceFullCollection: false) / 1048576.0:F1} MB";
	}

	private static async Task<byte[]> PosedCover(int side, int variant)
	{
		byte[] pixels = new byte[side * side * 4];
		for (int i = 0; i < side; i++)
		{
			for (int j = 0; j < side; j++)
			{
				int num = (i * side + j) * 4;
				pixels[num] = (byte)((variant == 0) ? (60 + j * 120 / side) : (200 - i * 100 / side));
				pixels[num + 1] = (byte)((variant == 0) ? (90 + i * 100 / side) : (80 + j * 60 / side));
				pixels[num + 2] = (byte)((variant == 0) ? ((uint)(200 - (j + i) * 60 / side)) : 160u);
				pixels[num + 3] = byte.MaxValue;
			}
		}
		using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
		BitmapEncoder obj = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, stream);
		obj.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, (uint)side, (uint)side, 72.0, 72.0, pixels);
		await obj.FlushAsync();
		byte[] bytes = new byte[stream.Size];
		stream.Seek(0uL);
		using DataReader reader = new DataReader(stream);
		await reader.LoadAsync((uint)stream.Size);
		reader.ReadBytes(bytes);
		return bytes;
	}
}
