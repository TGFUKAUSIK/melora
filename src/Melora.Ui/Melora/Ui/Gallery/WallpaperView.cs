using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Melora.Animation;
using Melora.Diagnostics;
using Melora.Diary;
using Melora.Imaging;
using Melora.Localization;
using Melora.Ui.Mini;
using Melora.Wallpapers;
using WinRT;
using Windows.Foundation;
using Windows.UI;

namespace Melora.Ui.Gallery;

internal sealed class WallpaperView : Grid
{
	public const double Aspect = 1.5384615384615385;

	public static readonly Spring PanelSpring = new Spring(0.36, 0.86);

	private static readonly Spring HoverSpring = new Spring(0.26, 0.8);

	private readonly WallpaperGallery store;

	private readonly IWallpaperFiles? files;

	private readonly Action buy;

	private readonly Action<string?, WallpaperTarget> apply;

	private readonly double width;

	private readonly double height;

	private readonly double u;

	private readonly double pixelScale;

	private readonly Dictionary<string, WriteableBitmap> thumbs = new Dictionary<string, WriteableBitmap>();

	private readonly KeptPictures<WriteableBitmap> previews;

	private readonly HashSet<string> fetching = new HashSet<string>();

	private int opening;

	private readonly Grid painting = new Grid
	{
		Background = new SolidColorBrush(Colors.Black)
	};

	private readonly Border island;

	private readonly Grid panel = new Grid();

	private readonly TranslateTransform panelShift = new TranslateTransform();

	private readonly Border bringBack;

	private string shownPicture = "";

	private string glassFor = "";

	private ScrollViewer? scroller;

	private readonly Dictionary<string, FrameworkElement> tiles = new Dictionary<string, FrameworkElement>();

	private byte[]? islandArt;

	private readonly Action<Wallpaper> onPicked;

	private const int ThumbReach = 8;

	private IReadOnlyList<Wallpaper> rowList = Array.Empty<Wallpaper>();

	private bool closed;

	private Grid? glassHost;

	private WriteableBitmap? edgeLeft;

	private WriteableBitmap? edgeRight;

	private double panelW;

	private double panelH;

	private Border barHost = new Border();

	private string structure = "";

	private readonly Dictionary<string, (Border ring, Border tick, Border onLock, ScaleTransform grow)> marks = new Dictionary<string, (Border, Border, Border, ScaleTransform)>();

	private Image? leftEdge;

	private Image? rightEdge;

	private double stripTop;

	private double stripH;

	private const double TabFade = 28.0;

	private Grid? tabStrip;

	private Panel? tabStripIn;

	private ScrollViewer? tabsScroller;

	private Image? tabsLeftFade;

	private Image? tabsRightFade;

	private string tabsKey = "";

	private double tabsOffset;

	private Pixels? glassUnder;

	private readonly Grid menuLayer = new Grid
	{
		Visibility = Visibility.Collapsed
	};

	private readonly List<(Border Row, Action Pick)> menuRows = new List<(Border, Action)>();

	private int menuAt = -1;

	private FrameworkElement? setPill;

	public bool PlainRow { get; set; }

	public Func<IReadOnlyList<string>> Displays { get; init; } = () => Array.Empty<string>();

	public Func<bool> SpanOn { get; init; } = () => false;

	public Action<bool>? SetSpan { get; init; }

	private Size TileSize => new Size(Math.Round(181.0 * u), Math.Round(118.0 * u));

	private (int W, int H) ThumbCover => (W: (int)Math.Ceiling(Math.Max(TileSize.Width * pixelScale, width / 4.0)), H: (int)Math.Ceiling(Math.Max(TileSize.Height * pixelScale, height / 4.0)));

	public bool MenuOpen => menuLayer.Visibility == Visibility.Visible;

	private static string L(string key)
	{
		return Strings.Get("Wallpapers." + key);
	}

	private static SolidColorBrush W(double a)
	{
		return Look.Brush(Look.White(a));
	}

	public WallpaperView(WallpaperGallery store, IWallpaperFiles? files, double width, Action buy, Action<string?, WallpaperTarget> apply, double pixelScale = 2.0, long previewBudget = 33554432L)
	{
		previews = new KeptPictures<WriteableBitmap>(12, previewBudget);
		this.store = store;
		this.files = files;
		this.buy = buy;
		this.apply = apply;
		this.width = width;
		this.pixelScale = ((pixelScale > 0.0) ? pixelScale : 1.0);
		height = Math.Round(width / 1.5384615384615385);
		u = width / 1200.0;
		base.Width = width;
		base.Height = height;
		base.Clip = new RectangleGeometry
		{
			Rect = new Rect(0.0, 0.0, width, height)
		};
		base.Background = new SolidColorBrush(Colors.Black);
		base.RequestedTheme = ElementTheme.Dark;
		base.Children.Add(painting);
		painting.Tapped += delegate
		{
			TogglePanel();
		};
		island = new Border
		{
			Width = 256.0 * u,
			Height = 35.0 * u,
			CornerRadius = new CornerRadius(0.0, 0.0, 15.0 * u, 15.0 * u),
			Background = new SolidColorBrush(Colors.Black),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			IsHitTestVisible = false
		};
		base.Children.Add(island);
		panel.HorizontalAlignment = HorizontalAlignment.Center;
		panel.VerticalAlignment = VerticalAlignment.Bottom;
		panel.Margin = new Thickness(0.0, 0.0, 0.0, 16.0 * u);
		panel.RenderTransform = panelShift;
		base.Children.Add(panel);
		bringBack = BringBack();
		base.Children.Add(bringBack);
		menuLayer.Background = new SolidColorBrush(Colors.Transparent);
		menuLayer.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			e.Handled = true;
			CloseMenu();
		};
		menuLayer.RightTapped += delegate(object _, RightTappedRoutedEventArgs e)
		{
			e.Handled = true;
			CloseMenu();
		};
		base.Children.Add(menuLayer);
		onPicked = delegate(Wallpaper w)
		{
			if (!closed)
			{
				Picked(w);
			}
		};
		store.Changed += Draw;
		store.Picked += onPicked;
	}

	public void Detach()
	{
		store.Changed -= Draw;
		store.Picked -= onPicked;
		Forget();
	}

	public async Task LoadThumbnail(Wallpaper w)
	{
		int at = opening;
		string key = $"thumb-{w.Id}@{at}";
		if (files == null || closed || thumbs.ContainsKey(w.Id) || !fetching.Add(key))
		{
			return;
		}
		try
		{
			(int, int) thumbCover = ThumbCover;
			WriteableBitmap writeableBitmap = await Pictures.DecodeBitmapFileAsync(coverW: thumbCover.Item1, coverH: thumbCover.Item2, path: await files.FileAsync("thumb", w.Id), maxPixels: 400);
			if (!(writeableBitmap == null) && at == opening)
			{
				thumbs[w.Id] = writeableBitmap;
				if (tiles.TryGetValue(w.Id, out FrameworkElement value))
				{
					SetTileImage(value, w.Id);
				}
				if (store.Selected?.Id == w.Id)
				{
					DrawPicture();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"wallpapers: thumb {w.Id} ({ex.Message})");
		}
		finally
		{
			fetching.Remove(key);
		}
	}

	public async Task LoadPreview(Wallpaper w)
	{
		int at = opening;
		string key = $"preview-{w.Id}@{at}";
		if (files == null || closed || previews.Touch(w.Id) || !fetching.Add(key))
		{
			return;
		}
		try
		{
			WriteableBitmap writeableBitmap = await Pictures.DecodeBitmapFileAsync(coverW: (int)Math.Ceiling(width * pixelScale), coverH: (int)Math.Ceiling(height * pixelScale), path: await files.FileAsync("preview", w.Id), maxPixels: 2000);
			if (!(writeableBitmap == null) && at == opening)
			{
				previews.Add(w.Id, writeableBitmap, 4L * (long)writeableBitmap.PixelWidth * writeableBitmap.PixelHeight);
				if (store.Selected?.Id == w.Id)
				{
					DrawPicture();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"wallpapers: preview {w.Id} ({ex.Message})");
		}
		finally
		{
			fetching.Remove(key);
		}
	}

	private async Task Picked(Wallpaper w)
	{
		int at = opening;
		await LoadPreview(w);
		foreach (Wallpaper item in store.Neighbours(w).ToList())
		{
			if (at != opening)
			{
				return;
			}
			await LoadPreview(item);
		}
	}

	public async Task LoadThumbnails(IEnumerable<Wallpaper> list)
	{
		int at = opening;
		HashSet<string> near = NearView();
		foreach (Wallpaper[] item in list.Where((Wallpaper w) => near == null || near.Contains(w.Id)).Chunk(4))
		{
			if (at != opening)
			{
				return;
			}
			await Task.WhenAll(item.Select(LoadThumbnail));
		}
	}

	private HashSet<string>? NearView(int reach = 1)
	{
		if (PlainRow || scroller == null || rowList.Count == 0)
		{
			return null;
		}
		double num = TileSize.Width + 11.0 * u;
		double num2 = scroller.HorizontalOffset - 16.0 * u;
		int val = (int)Math.Floor(num2 / num) - reach * 8;
		int val2 = (int)Math.Ceiling((num2 + scroller.ViewportWidth) / num) + reach * 8;
		HashSet<string> hashSet = new HashSet<string>();
		for (int i = Math.Max(0, val); i <= Math.Min(rowList.Count - 1, val2); i++)
		{
			hashSet.Add(rowList[i].Id);
		}
		return hashSet;
	}

	private void ThumbsNearView()
	{
		if (closed)
		{
			return;
		}
		HashSet<string> hashSet = NearView();
		if (hashSet == null)
		{
			return;
		}
		HashSet<string> hashSet2 = NearView(2);
		if (hashSet2 == null)
		{
			return;
		}
		foreach (Wallpaper row in rowList)
		{
			if (hashSet.Contains(row.Id) && !thumbs.ContainsKey(row.Id))
			{
				LoadThumbnail(row);
			}
		}
		foreach (string item in thumbs.Keys.ToList())
		{
			if (!hashSet2.Contains(item) && !(item == store.Selected?.Id))
			{
				thumbs.Remove(item);
				if (tiles.TryGetValue(item, out FrameworkElement value) && value is Grid grid && grid.Children[0] is Border border)
				{
					border.Background = W(0.08);
				}
			}
		}
	}

	public void Forget()
	{
		CloseMenu();
		opening++;
		closed = true;
		thumbs.Clear();
		previews.Clear();
		tiles.Clear();
		marks.Clear();
		shownPicture = (glassFor = (structure = ""));
		painting.Children.Clear();
		panel.Children.Clear();
		glassHost = null;
		barHost = new Border();
		scroller = null;
		rowList = Array.Empty<Wallpaper>();
		leftEdge = (rightEdge = null);
		edgeLeft = (edgeRight = null);
		tabStrip = null;
		tabStripIn = null;
		tabsScroller = null;
		tabsLeftFade = (tabsRightFade = null);
		glassUnder = null;
		island.Child = null;
		islandArt = null;
		Pictures.ForgetShadows();
	}

	public void SetArtwork(byte[]? bytes)
	{
		if (bytes != islandArt)
		{
			islandArt = bytes;
			DrawIsland();
		}
	}

	private void Draw()
	{
		if (!closed)
		{
			DrawPicture();
			DrawPanel();
		}
	}

	public void Redraw()
	{
		if (!closed)
		{
			DrawPanel();
		}
	}

	public void Opened()
	{
		closed = false;
	}

	internal List<object> HeldBitmaps()
	{
		List<object> list = new List<object>();
		foreach (WriteableBitmap value in thumbs.Values)
		{
			list.Add(value);
		}
		list.AddRange(previews.Order.Select(previews.Get).OfType<object>());
		return list;
	}

	private Pixels? Soft(string id)
	{
		WriteableBitmap writeableBitmap = thumbs.GetValueOrDefault(id) ?? previews.Get(id);
		if ((object)writeableBitmap == null)
		{
			return null;
		}
		return Pictures.PixelsOf(writeableBitmap);
	}

	private void DrawPicture()
	{
		string text = store.Selected?.Id ?? "";
		string text2 = text + (previews.Contains(text) ? "+" : "");
		if (text2 == shownPicture)
		{
			return;
		}
		shownPicture = text2;
		WriteableBitmap writeableBitmap = previews.Get(text) ?? thumbs.GetValueOrDefault(text);
		if (writeableBitmap == null)
		{
			return;
		}
		Image image = new Image
		{
			Source = writeableBitmap,
			Stretch = Stretch.UniformToFill,
			Width = width,
			Height = height,
			Opacity = 0.0
		};
		painting.Children.Add(image);
		Ease(image, "Opacity", 0.0, 1.0, 0.28, delegate
		{
			while (painting.Children.Count > 1 && painting.Children[0] != image)
			{
				painting.Children.RemoveAt(0);
			}
		});
		DrawGlass();
	}

	private async Task DrawIsland()
	{
		island.Child = null;
		byte[] art = islandArt;
		if (art == null)
		{
			return;
		}
		int at = opening;
		Pixels pixels = await Pictures.DecodeAsync(art, 80);
		if (!(pixels == null) && at == opening && art == islandArt)
		{
			Grid grid = new Grid
			{
				Padding = new Thickness(13.0 * u, 0.0, 13.0 * u, 0.0)
			};
			grid.Children.Add(new Border
			{
				Width = 20.0 * u,
				Height = 20.0 * u,
				CornerRadius = new CornerRadius(5.0 * u),
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Center,
				Background = new ImageBrush
				{
					ImageSource = Pictures.Bitmap(pixels),
					Stretch = Stretch.UniformToFill
				}
			});
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 2.0 * u,
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Center
			};
			Color c = Pictures.Of(CoverColors.Average(pixels.Bgra));
			double[] array = new double[5] { 7.0, 13.0, 9.0, 15.0, 6.0 };
			foreach (double num in array)
			{
				stackPanel.Children.Add(new Border
				{
					Width = 2.5 * u,
					Height = num * u,
					CornerRadius = new CornerRadius(1.25 * u),
					Background = Look.Brush(c),
					VerticalAlignment = VerticalAlignment.Center
				});
			}
			grid.Children.Add(stackPanel);
			island.Child = grid;
		}
	}

	private void DrawPanel()
	{
		bool panelHidden = store.PanelHidden;
		panel.Visibility = (panelHidden ? Visibility.Collapsed : Visibility.Visible);
		panel.Opacity = 1.0;
		panelShift.Y = 0.0;
		bringBack.Visibility = ((!panelHidden) ? Visibility.Collapsed : Visibility.Visible);
		bringBack.Opacity = 1.0;
		string text = $"{store.State}|{store.Category}|{store.LockedCount}|{PlainRow}|{string.Join(",", store.Shown.Select((Wallpaper w) => w.Id))}";
		if (text == structure)
		{
			barHost.Child = Bar();
			foreach (KeyValuePair<string, (Border, Border, Border, ScaleTransform)> mark in marks)
			{
				mark.Deconstruct(out var key, out var value);
				(Border, Border, Border, ScaleTransform) tuple = value;
				string text2 = key;
				Border item = tuple.Item1;
				Border item2 = tuple.Item2;
				Border item3 = tuple.Item3;
				ScaleTransform item4 = tuple.Item4;
				bool flag = store.Selected?.Id == text2;
				item.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
				item2.Visibility = ((!(store.OnDesktop == text2)) ? Visibility.Collapsed : Visibility.Visible);
				item3.Visibility = ((!(store.OnLock == text2)) ? Visibility.Collapsed : Visibility.Visible);
				if (flag && item4.ScaleX != 1.0)
				{
					Spring(item4, 1.0);
				}
			}
			ScrollToSelected(animate: true);
			DrawGlass();
			return;
		}
		structure = text;
		panel.Children.Clear();
		tiles.Clear();
		marks.Clear();
		scroller = null;
		panelW = width - 32.0 * u;
		panel.Width = panelW;
		StackPanel stackPanel = new StackPanel
		{
			Padding = new Thickness(0.0, 13.0, 0.0, 8.0)
		};
		barHost = new Border();
		barHost.Child = Bar();
		stackPanel.Children.Add(barHost);
		if (store.State == WallpaperGallery.Phase.Ready)
		{
			FrameworkElement frameworkElement = Strip();
			frameworkElement.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
			stackPanel.Children.Add(frameworkElement);
		}
		else
		{
			Grid grid = Status();
			grid.Height = 118.0 * u;
			grid.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
			stackPanel.Children.Add(grid);
		}
		stackPanel.Measure(new Size(panelW, double.PositiveInfinity));
		panelH = Math.Ceiling(stackPanel.DesiredSize.Height);
		panel.Height = panelH;
		CornerRadius cornerRadius = new CornerRadius(24.0 * u);
		panel.Children.Add(Pictures.Shadow(panelW, panelH, 24.0 * u, 22.0, 0.34, 12.0));
		glassHost = new Grid();
		panel.Children.Add(new Border
		{
			CornerRadius = cornerRadius,
			Background = Look.Brush(Look.Gray(0.12)),
			Child = glassHost
		});
		glassFor = "";
		DrawGlass();
		panel.Children.Add(stackPanel);
		panel.Children.Add(new Border
		{
			CornerRadius = cornerRadius,
			BorderBrush = W(0.3),
			BorderThickness = new Thickness(0.5),
			IsHitTestVisible = false
		});
	}

	private void DrawGlass()
	{
		if (glassHost == null)
		{
			return;
		}
		Wallpaper selected = store.Selected;
		if ((object)selected == null || glassFor == selected.Id + panelH)
		{
			return;
		}
		Pixels pixels = Soft(selected.Id);
		if ((object)pixels == null)
		{
			return;
		}
		glassFor = selected.Id + panelH;
		int num = (int)Math.Ceiling(width / 4.0);
		int num2 = (int)Math.Ceiling(height / 4.0);
		double num3 = Math.Max((double)num / (double)pixels.Width, (double)num2 / (double)pixels.Height);
		int num4 = (int)Math.Round((double)num / num3);
		int num5 = (int)Math.Round((double)num2 / num3);
		Pixels pixels2 = SoftImage.Saturate(SoftImage.Blur(SoftImage.Resize(SoftImage.Crop(pixels, (pixels.Width - num4) / 2, (pixels.Height - num5) / 2, num4, num5), num, num2), 4.25), 1.6);
		byte[] bgra = pixels2.Bgra;
		for (int i = 0; i < bgra.Length; i += 4)
		{
			for (int j = 0; j < 3; j++)
			{
				bgra[i + j] = (byte)Math.Round((double)(int)bgra[i + j] * 0.66 + 7.803);
			}
		}
		double num6 = (width - panelW) / 2.0;
		double num7 = height - 16.0 * u - panelH;
		Pixels pixels3 = SoftImage.Crop(pixels2, (int)Math.Round(num6 / 4.0), (int)Math.Round(num7 / 4.0), (int)Math.Ceiling(panelW / 4.0), (int)Math.Ceiling(panelH / 4.0));
		Border layer = new Border
		{
			Background = new ImageBrush
			{
				ImageSource = Pictures.Bitmap(pixels3),
				Stretch = Stretch.Fill
			},
			Opacity = 0.0
		};
		Grid host = glassHost;
		host.Children.Add(layer);
		Ease(layer, "Opacity", 0.0, 1.0, 0.28, delegate
		{
			while (host.Children.Count > 1 && host.Children[0] != layer)
			{
				host.Children.RemoveAt(0);
			}
		});
		WriteableBitmap writeableBitmap = Edge(pixels3, 0.0, 0.012, fadeIn: false);
		WriteableBitmap writeableBitmap2 = Edge(pixels3, 0.93, 1.0, fadeIn: true);
		edgeLeft = writeableBitmap;
		edgeRight = writeableBitmap2;
		SetEdges();
		glassUnder = pixels3;
		DrawTabFades();
	}

	private WriteableBitmap? Edge(Pixels glass, double from, double to, bool fadeIn)
	{
		if (stripH <= 0.0)
		{
			return null;
		}
		int num = (int)Math.Floor(from * (double)glass.Width);
		int x = Math.Max(num + 1, (int)Math.Ceiling(to * (double)glass.Width));
		int num2 = (int)Math.Floor(stripTop / 4.0);
		int y = Math.Max(num2 + 1, (int)Math.Ceiling((stripTop + stripH) / 4.0));
		return Band(glass, num, x, num2, y, fadeIn);
	}

	private static WriteableBitmap Band(Pixels glass, int x0, int x1, int y0, int y1, bool fadeIn)
	{
		Pixels pixels = SoftImage.Crop(glass, x0, y0, x1 - x0, y1 - y0);
		for (int i = 0; i < pixels.Height; i++)
		{
			for (int j = 0; j < pixels.Width; j++)
			{
				double num = ((double)j + 0.5) / (double)pixels.Width;
				double num2 = (fadeIn ? num : (1.0 - num));
				int num3 = (i * pixels.Width + j) * 4;
				for (int k = 0; k < 4; k++)
				{
					pixels.Bgra[num3 + k] = (byte)Math.Round((double)(int)pixels.Bgra[num3 + k] * num2);
				}
			}
		}
		return Pictures.Bitmap(pixels);
	}

	private void SetEdges()
	{
		if (leftEdge != null)
		{
			leftEdge.Source = edgeLeft;
		}
		if (rightEdge != null)
		{
			rightEdge.Source = edgeRight;
		}
	}

	private Grid Bar()
	{
		Grid grid = new Grid
		{
			Height = 32.0,
			Margin = new Thickness(12.0, 0.0, 14.0, 0.0)
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		bool num = store.State == WallpaperGallery.Phase.Ready;
		if (num && store.LockedCount == 0)
		{
			grid.Children.Add(Tabs());
			tabStripIn = grid;
		}
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0)
		};
		TextBlock textBlock = Kit.Text(store.Problem ?? store.Selected?.Title ?? "", 12.5, Kit.Regular, (store.Problem == null) ? W(0.78) : Look.Brush(Look.Rgba(1.0, 0.74, 0.68)));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.Margin = new Thickness(0.0, 0.0, 10.0, 0.0);
		stackPanel.Children.Add(textBlock);
		if (num)
		{
			Border border = Kit.Tap(new Border
			{
				Width = 30.0,
				Height = 30.0,
				CornerRadius = new CornerRadius(15.0),
				Background = W(0.16),
				Child = Kit.Icon("chevron.down", 11.0, W(0.85)),
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
			}, delegate
			{
				SetPanel(hidden: true);
			});
			ToolTipService.SetToolTip(border, L("SeeWhole"));
			stackPanel.Children.Add(border);
			stackPanel.Children.Add(SetButton());
		}
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		return grid;
	}

	private Grid Tabs()
	{
		string text = store.Category + "|" + string.Join("|", store.Categories);
		if (tabStrip != null && text == tabsKey)
		{
			tabStripIn?.Children.Remove(tabStrip);
			tabStripIn = null;
			return tabStrip;
		}
		tabsKey = text;
		StackPanel row = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 2.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		FrameworkElement picked = null;
		foreach (var item3 in new(string, string)[1] { (L("All"), null) }.Concat(store.Categories.Select((string c) => (c: c, Item2: c))))
		{
			string item = item3.Item1;
			string item2 = item3.Item2;
			Border border = Tab(item, item2);
			if (store.Category == item2)
			{
				picked = border;
			}
			row.Children.Add(border);
		}
		ScrollViewer scroller = new ScrollViewer
		{
			Content = row,
			HorizontalScrollMode = ScrollMode.Enabled,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
			VerticalScrollMode = ScrollMode.Disabled,
			VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		scroller.PointerWheelChanged += delegate(object _, PointerRoutedEventArgs e)
		{
			if (!(scroller.ScrollableWidth <= 0.0))
			{
				int mouseWheelDelta = e.GetCurrentPoint(scroller).Properties.MouseWheelDelta;
				scroller.ChangeView(scroller.HorizontalOffset - (double)mouseWheelDelta, null, null);
				e.Handled = true;
			}
		};
		scroller.ViewChanged += delegate
		{
			if (scroller == tabsScroller)
			{
				tabsOffset = scroller.HorizontalOffset;
			}
			SetTabFades();
		};
		scroller.Loaded += delegate
		{
			double num = Math.Clamp(tabsOffset, 0.0, scroller.ScrollableWidth);
			if (picked != null && picked.ActualWidth > 0.0)
			{
				double x = picked.TransformToVisual(row).TransformPoint(new Point(0f, 0f)).X;
				if (x - 28.0 < num)
				{
					num = x - 28.0;
				}
				else if (x + picked.ActualWidth + 28.0 > num + scroller.ViewportWidth)
				{
					num = x + picked.ActualWidth + 28.0 - scroller.ViewportWidth;
				}
				num = Math.Clamp(num, 0.0, scroller.ScrollableWidth);
			}
			scroller.ChangeView(num, null, null, disableAnimation: true);
			DrawTabFades();
		};
		Grid grid = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Left
		};
		grid.Children.Add(scroller);
		tabsLeftFade = new Image
		{
			Stretch = Stretch.Fill,
			Width = 28.0,
			HorizontalAlignment = HorizontalAlignment.Left,
			IsHitTestVisible = false
		};
		tabsRightFade = new Image
		{
			Stretch = Stretch.Fill,
			Width = 28.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			IsHitTestVisible = false
		};
		grid.Children.Add(tabsLeftFade);
		grid.Children.Add(tabsRightFade);
		grid.SizeChanged += delegate
		{
			DrawTabFades();
		};
		tabStrip = grid;
		tabsScroller = scroller;
		return grid;
	}

	private void DrawTabFades()
	{
		Grid grid = tabStrip;
		if ((object)grid != null && !(tabsLeftFade == null) && !(tabsRightFade == null))
		{
			Pixels pixels = glassUnder;
			if ((object)pixels == null || grid.ActualWidth <= 0.0 || grid.XamlRoot == null)
			{
				Image? image = tabsLeftFade;
				ImageSource source = (tabsRightFade.Source = null);
				image.Source = source;
				return;
			}
			Point point = grid.TransformToVisual(panel).TransformPoint(new Point(0f, 0f));
			double actualWidth = grid.ActualWidth;
			double actualHeight = grid.ActualHeight;
			int num = (int)Math.Floor(point.Y / 4.0);
			int y = Math.Max(num + 1, (int)Math.Ceiling((point.Y + actualHeight) / 4.0));
			int num2 = Q(point.X);
			int num3 = Q(point.X + actualWidth - 28.0);
			tabsLeftFade.Source = Band(pixels, num2, Math.Max(num2 + 1, Q(point.X + 28.0)), num, y, fadeIn: false);
			tabsRightFade.Source = Band(pixels, num3, Math.Max(num3 + 1, Q(point.X + actualWidth)), num, y, fadeIn: true);
			SetTabFades();
		}
		static int Q(double x)
		{
			return (int)Math.Round(x / 4.0);
		}
	}

	private void SetTabFades()
	{
		ScrollViewer scrollViewer = tabsScroller;
		if ((object)scrollViewer != null && !(tabsLeftFade == null) && !(tabsRightFade == null))
		{
			tabsLeftFade.Visibility = ((!(scrollViewer.HorizontalOffset > 0.5)) ? Visibility.Collapsed : Visibility.Visible);
			tabsRightFade.Visibility = ((!(scrollViewer.HorizontalOffset < scrollViewer.ScrollableWidth - 0.5)) ? Visibility.Collapsed : Visibility.Visible);
		}
	}

	private Border Tab(string title, string? value)
	{
		bool flag = store.Category == value;
		TextBlock textBlock = Kit.Text(title, 13.0, flag ? Kit.Semibold : Kit.Medium, flag ? W(1.0) : W(0.76));
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		return Kit.Tap(new Border
		{
			Height = 28.0,
			Padding = new Thickness(13.0, 0.0, 13.0, 0.0),
			CornerRadius = new CornerRadius(14.0),
			Background = (flag ? W(0.2) : new SolidColorBrush(Colors.Transparent)),
			Child = textBlock
		}, delegate
		{
			store.Show(value);
		});
	}

	private Border SetButton()
	{
		string text = store.Selected?.Id;
		bool flag = text != null && store.Applying == text;
		bool flag2 = text != null && store.OnDesktop == text && !flag;
		bool allowed = store.Allowed;
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		SolidColorBrush color = Look.Brush(Colors.Black);
		if (flag)
		{
			stackPanel.Children.Add(new ProgressRing
			{
				Width = 12.0,
				Height = 12.0,
				IsActive = true,
				Foreground = Look.Brush(Look.Gray(0.35)),
				RequestedTheme = ElementTheme.Light
			});
		}
		else if (flag2 && allowed)
		{
			stackPanel.Children.Add(Kit.Icon("checkmark", 11.0, color));
		}
		TextBlock textBlock = Kit.Text((!allowed) ? L("Buy") : (flag ? L("Getting") : (flag2 ? L("OnDesktop") : L("Set"))), 13.0, Kit.Semibold, color);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(textBlock);
		if (!allowed)
		{
			setPill = null;
			return Kit.Tap(new Border
			{
				Height = 32.0,
				Padding = new Thickness(18.0, 0.0, 18.0, 0.0),
				CornerRadius = new CornerRadius(16.0),
				Background = Look.Brush(Colors.White),
				Child = stackPanel
			}, buy);
		}
		Border item = Kit.Tap(new Border
		{
			Padding = new Thickness(18.0, 0.0, 11.0, 0.0),
			Child = stackPanel
		}, delegate
		{
			CloseMenu();
			apply(null, WallpaperTarget.Desktop);
		});
		Border border = Kit.Tap(new Border
		{
			Padding = new Thickness(9.0, 0.0, 13.0, 0.0),
			Child = Kit.Icon("chevron.up", 9.0, color)
		}, ToggleMenu);
		ToolTipService.SetToolTip(border, L("MoreWays"));
		AutomationProperties.SetName(border, L("MoreWays"));
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(item);
		stackPanel2.Children.Add(new Border
		{
			Width = 1.0,
			Height = 16.0,
			Background = Look.Brush(Look.Black(0.14)),
			VerticalAlignment = VerticalAlignment.Center
		});
		stackPanel2.Children.Add(border);
		Border border2 = new Border
		{
			Height = 32.0,
			CornerRadius = new CornerRadius(16.0),
			Background = Look.Brush(Colors.White),
			Child = stackPanel2
		};
		border2.RightTapped += delegate(object _, RightTappedRoutedEventArgs e)
		{
			e.Handled = true;
			OpenMenu();
		};
		setPill = border2;
		return border2;
	}

	private void ToggleMenu()
	{
		if (MenuOpen)
		{
			CloseMenu();
		}
		else
		{
			OpenMenu();
		}
	}

	public void OpenMenu()
	{
		if (closed || store.PanelHidden || !store.Allowed || store.Selected == null || setPill == null)
		{
			return;
		}
		CloseMenu();
		string text = store.Selected?.Id;
		bool flag = text != null && store.OnDesktop == text;
		bool flag2 = text != null && store.OnLock == text;
		bool span = SpanOn();
		StackPanel stackPanel = new StackPanel
		{
			Padding = new Thickness(5.0)
		};
		stackPanel.Children.Add(MenuRow(L("SetDesktop"), flag, delegate
		{
			apply(null, WallpaperTarget.Desktop);
		}));
		stackPanel.Children.Add(MenuRow(L("SetLock"), flag2, delegate
		{
			apply(null, WallpaperTarget.Lock);
		}));
		stackPanel.Children.Add(MenuRow(L("SetBoth"), flag && flag2, delegate
		{
			apply(null, WallpaperTarget.Both);
		}));
		IReadOnlyList<string> readOnlyList;
		try
		{
			readOnlyList = Displays();
		}
		catch (Exception ex)
		{
			Log.Warn("wallpapers: the displays not read (" + ex.Message + ")");
			readOnlyList = Array.Empty<string>();
		}
		if (readOnlyList.Count >= 2)
		{
			stackPanel.Children.Add(MenuLine());
			for (int num = 0; num < readOnlyList.Count; num++)
			{
				string id = readOnlyList[num];
				stackPanel.Children.Add(MenuRow(string.Format(L("OneDisplay"), num + 1), ticked: false, delegate
				{
					apply(id, WallpaperTarget.Desktop);
				}, !span));
			}
		}
		Action<bool> setSpan = SetSpan;
		if (setSpan != null && (readOnlyList.Count >= 2 || span))
		{
			stackPanel.Children.Add(MenuLine());
			stackPanel.Children.Add(MenuRow(L("Span"), span, delegate
			{
				setSpan(!span);
			}));
		}
		stackPanel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
		double num2 = Math.Max(210.0, Math.Ceiling(stackPanel.DesiredSize.Width));
		double num3 = Math.Ceiling(stackPanel.DesiredSize.Height);
		stackPanel.Width = num2;
		if (setPill.ActualWidth <= 0.0)
		{
			UpdateLayout();
		}
		Point point = ((setPill.ActualWidth > 0.0) ? setPill.TransformToVisual(this).TransformPoint(new Point(setPill.ActualWidth, 0.0)) : new Point(width - 16.0 * u - 14.0, height - 16.0 * u - panelH + 13.0));
		double left = Math.Clamp(point.X - num2, 8.0, Math.Max(8.0, width - num2 - 8.0));
		double top = Math.Max(8.0, point.Y - 8.0 - num3);
		CornerRadius cornerRadius = new CornerRadius(10.0);
		Grid grid = new Grid
		{
			Width = num2,
			Height = num3,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(left, top, 0.0, 0.0)
		};
		grid.Children.Add(Pictures.Shadow(num2, num3, 10.0, 16.0, 0.42, 6.0));
		grid.Children.Add(new Border
		{
			CornerRadius = cornerRadius,
			Background = Look.Brush(Look.Gray(0.15, 0.97))
		});
		grid.Children.Add(stackPanel);
		grid.Children.Add(new Border
		{
			CornerRadius = cornerRadius,
			BorderBrush = W(0.22),
			BorderThickness = new Thickness(0.5),
			IsHitTestVisible = false
		});
		grid.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			e.Handled = true;
		};
		grid.RightTapped += delegate(object _, RightTappedRoutedEventArgs e)
		{
			e.Handled = true;
		};
		menuLayer.Children.Add(grid);
		menuLayer.Visibility = Visibility.Visible;
		grid.Opacity = 0.0;
		Kit.Fade(grid, 1.0, 0.12);
	}

	public void CloseMenu()
	{
		if (MenuOpen || menuLayer.Children.Count != 0)
		{
			menuLayer.Visibility = Visibility.Collapsed;
			menuLayer.Children.Clear();
			menuRows.Clear();
			menuAt = -1;
		}
	}

	public void MoveMenu(int step)
	{
		if (menuRows.Count != 0)
		{
			Highlight((menuAt >= 0) ? Math.Clamp(menuAt + step, 0, menuRows.Count - 1) : ((step <= 0) ? (menuRows.Count - 1) : 0));
		}
	}

	public void PickMenu()
	{
		if (menuAt >= 0 && menuAt < menuRows.Count)
		{
			Action item = menuRows[menuAt].Pick;
			CloseMenu();
			item();
		}
	}

	public void PoseMenu()
	{
		OpenMenu();
		MoveMenu(1);
	}

	private void Highlight(int at)
	{
		menuAt = at;
		for (int i = 0; i < menuRows.Count; i++)
		{
			menuRows[i].Row.Background = ((i == at) ? W(0.14) : new SolidColorBrush(Colors.Transparent));
		}
	}

	private Border MenuRow(string text, bool ticked, Action pick, bool enabled = true)
	{
		SolidColorBrush color = W(enabled ? 0.92 : 0.36);
		Grid grid = new Grid
		{
			Height = 28.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(22.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		if (ticked)
		{
			grid.Children.Add(Kit.Icon("checkmark", 10.0, color));
		}
		TextBlock textBlock = Kit.Text(text, 13.0, Kit.Regular, color);
		textBlock.VerticalAlignment = VerticalAlignment.Center;
		textBlock.Margin = new Thickness(2.0, 0.0, 18.0, 0.0);
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		Border border = new Border
		{
			CornerRadius = new CornerRadius(6.0),
			Padding = new Thickness(4.0, 0.0, 4.0, 0.0),
			Child = grid,
			Background = new SolidColorBrush(Colors.Transparent)
		};
		AutomationProperties.SetName(border, text);
		if (!enabled)
		{
			return border;
		}
		int index = menuRows.Count;
		menuRows.Add((border, pick));
		border.PointerEntered += delegate
		{
			Highlight(index);
		};
		border.PointerExited += delegate
		{
			if (menuAt == index)
			{
				Highlight(-1);
			}
		};
		return Kit.Tap(border, delegate
		{
			CloseMenu();
			pick();
		});
	}

	private static Border MenuLine()
	{
		return new Border
		{
			Height = 1.0,
			Margin = new Thickness(8.0, 4.0, 8.0, 4.0),
			Background = W(0.12)
		};
	}

	private FrameworkElement Strip()
	{
		Size tileSize = TileSize;
		double spacing = 11.0 * u;
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = spacing,
			Padding = new Thickness(16.0 * u, 6.0, (double)((store.LockedCount > 0 && !PlainRow) ? 70 : 16) * u, 6.0)
		};
		IEnumerable<Wallpaper> enumerable;
		if (!PlainRow)
		{
			IEnumerable<Wallpaper> shown = store.Shown;
			enumerable = shown;
		}
		else
		{
			enumerable = store.Shown.Take(9);
		}
		IEnumerable<Wallpaper> enumerable2 = enumerable;
		IReadOnlyList<Wallpaper> readOnlyList2;
		if (!PlainRow)
		{
			List<Wallpaper> list = new List<Wallpaper>();
			list.AddRange(enumerable2);
			IReadOnlyList<Wallpaper> readOnlyList = new global::_003C_003Ez__ReadOnlyList<Wallpaper>(list);
			readOnlyList2 = readOnlyList;
		}
		else
		{
			IReadOnlyList<Wallpaper> readOnlyList = Array.Empty<Wallpaper>();
			readOnlyList2 = readOnlyList;
		}
		rowList = readOnlyList2;
		foreach (Wallpaper item in enumerable2)
		{
			stackPanel.Children.Add(Tile(item, tileSize));
		}
		if (store.LockedCount > 0)
		{
			stackPanel.Children.Add(LockedTile(tileSize));
		}
		stripTop = 53.0;
		stripH = tileSize.Height + 12.0;
		Grid grid = new Grid
		{
			Height = stripH,
			Width = panelW
		};
		if (PlainRow)
		{
			grid.Clip = new RectangleGeometry
			{
				Rect = new Rect(0.0, 0.0, panelW, stripH)
			};
			Canvas canvas = new Canvas
			{
				Width = panelW,
				Height = stripH
			};
			canvas.Children.Add(stackPanel);
			grid.Children.Add(canvas);
		}
		else
		{
			scroller = new ScrollViewer
			{
				Content = stackPanel,
				HorizontalScrollMode = ScrollMode.Enabled,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
				VerticalScrollMode = ScrollMode.Disabled,
				VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
			};
			scroller.PointerWheelChanged += delegate(object _, PointerRoutedEventArgs e)
			{
				int mouseWheelDelta = e.GetCurrentPoint(scroller).Properties.MouseWheelDelta;
				scroller.ChangeView(scroller.HorizontalOffset - (double)mouseWheelDelta, null, null);
				e.Handled = true;
			};
			scroller.ViewChanged += delegate
			{
				ThumbsNearView();
			};
			scroller.Loaded += delegate
			{
				ScrollToSelected(animate: false);
				ThumbsNearView();
			};
			grid.Children.Add(scroller);
		}
		leftEdge = new Image
		{
			Stretch = Stretch.Fill,
			Width = panelW * 0.012,
			HorizontalAlignment = HorizontalAlignment.Left,
			IsHitTestVisible = false
		};
		rightEdge = new Image
		{
			Stretch = Stretch.Fill,
			Width = panelW * 0.07,
			HorizontalAlignment = HorizontalAlignment.Right,
			IsHitTestVisible = false
		};
		grid.Children.Add(leftEdge);
		grid.Children.Add(rightEdge);
		SetEdges();
		return grid;
	}

	public void ScrollToSelected(bool animate)
	{
		if (!(scroller == null))
		{
			Wallpaper selected = store.Selected;
			if ((object)selected != null && tiles.TryGetValue(selected.Id, out FrameworkElement value))
			{
				double val = value.TransformToVisual((UIElement)scroller.Content).TransformPoint(new Point(0f, 0f)).X + value.ActualWidth / 2.0 - scroller.ViewportWidth / 2.0;
				scroller.ChangeView(Math.Max(0.0, val), null, null, !animate);
			}
		}
	}

	private FrameworkElement Tile(Wallpaper item, Size size)
	{
		double num = 12.0 * u;
		bool flag = store.Selected?.Id == item.Id;
		bool shown = store.OnDesktop == item.Id;
		bool shown2 = store.OnLock == item.Id;
		CornerRadius cornerRadius = new CornerRadius(num);
		Grid grid = new Grid
		{
			Width = size.Width,
			Height = size.Height
		};
		Border item2 = new Border
		{
			CornerRadius = cornerRadius,
			Background = W(0.08)
		};
		grid.Children.Add(item2);
		Border border = Mark("checkmark", L("OnDesktop"), shown);
		Border border2 = Mark("lock.fill", L("OnLock"), shown2);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 4.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(6.0)
		};
		stackPanel.Children.Add(border2);
		stackPanel.Children.Add(border);
		grid.Children.Add(stackPanel);
		grid.Children.Add(new Border
		{
			CornerRadius = cornerRadius,
			BorderBrush = W(0.22),
			BorderThickness = new Thickness(0.5)
		});
		Border border3 = new Border
		{
			CornerRadius = new CornerRadius(num + 4.0),
			BorderBrush = Look.Brush(Colors.White),
			BorderThickness = new Thickness(2.5),
			Margin = new Thickness(-4.5),
			IsHitTestVisible = false,
			Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible)
		};
		grid.Children.Add(border3);
		ScaleTransform grow = new ScaleTransform();
		grid.RenderTransform = grow;
		grid.RenderTransformOrigin = new Point(0.5, 0.5);
		grid.PointerEntered += delegate
		{
			if (store.Selected?.Id != item.Id)
			{
				Spring(grow, 1.035);
			}
		};
		grid.PointerExited += delegate
		{
			Spring(grow, 1.0);
		};
		ToolTipService.SetToolTip(grid, item.Title);
		tiles[item.Id] = grid;
		marks[item.Id] = (border3, border, border2, grow);
		SetTileImage(grid, item.Id);
		if (PlainRow && !thumbs.ContainsKey(item.Id))
		{
			LoadThumbnail(item);
		}
		return Kit.Tap(grid, delegate
		{
			store.Select(item);
		});
	}

	private static Border Mark(string sign, string tip, bool shown)
	{
		Border obj = new Border
		{
			Width = 18.0,
			Height = 18.0,
			CornerRadius = new CornerRadius(9.0),
			Background = Look.Brush(Colors.White),
			Child = Kit.Icon(sign, 9.0, Look.Brush(Colors.Black)),
			Visibility = ((!shown) ? Visibility.Collapsed : Visibility.Visible)
		};
		ToolTipService.SetToolTip(obj, tip);
		return obj;
	}

	private void SetTileImage(FrameworkElement tile, string id)
	{
		if (tile is Grid grid && grid.Children[0] is Border border && thumbs.TryGetValue(id, out WriteableBitmap value))
		{
			bool flag = border.Background is ImageBrush;
			border.Background = new ImageBrush
			{
				ImageSource = value,
				Stretch = Stretch.UniformToFill
			};
			if (!flag && !PlainRow)
			{
				border.Opacity = 0.0;
				Ease(border, "Opacity", 0.0, 1.0, 0.2);
			}
		}
	}

	private FrameworkElement LockedTile(Size size)
	{
		CornerRadius cornerRadius = new CornerRadius(12.0 * u);
		Grid obj = new Grid
		{
			Width = size.Width * 1.25,
			Height = size.Height,
			Children = 
			{
				(UIElement)new Border
				{
					CornerRadius = cornerRadius,
					Background = W(0.1)
				},
				(UIElement)new Border
				{
					CornerRadius = cornerRadius,
					Background = Look.Brush(Look.Black(0.35))
				}
			}
		};
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 5.0 * u,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		FrameworkElement frameworkElement = Kit.Icon("lock.fill", 15.0 * u, W(1.0));
		frameworkElement.HorizontalAlignment = HorizontalAlignment.Center;
		stackPanel.Children.Add(frameworkElement);
		TextBlock textBlock = Kit.Text(string.Format(L("More"), store.LockedCount), 12.5 * u, Kit.Semibold, W(1.0));
		textBlock.HorizontalAlignment = HorizontalAlignment.Center;
		stackPanel.Children.Add(textBlock);
		TextBlock textBlock2 = Kit.Text(L("Unlock"), 11.0 * u, Kit.Semibold, Look.Brush(Colors.Black));
		textBlock2.VerticalAlignment = VerticalAlignment.Center;
		stackPanel.Children.Add(new Border
		{
			Height = 22.0 * u,
			Padding = new Thickness(11.0 * u, 0.0, 11.0 * u, 0.0),
			CornerRadius = new CornerRadius(11.0 * u),
			Background = Look.Brush(Colors.White),
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 2.0 * u, 0.0, 0.0),
			Child = textBlock2
		});
		obj.Children.Add(stackPanel);
		obj.Children.Add(new Border
		{
			CornerRadius = cornerRadius,
			BorderBrush = W(0.28),
			BorderThickness = new Thickness(0.5),
			IsHitTestVisible = false
		});
		ToolTipService.SetToolTip(obj, L("UnlockHelp"));
		return Kit.Tap(obj, buy);
	}

	private Grid Status()
	{
		Grid grid = new Grid
		{
			HorizontalAlignment = HorizontalAlignment.Stretch
		};
		if (store.State == WallpaperGallery.Phase.Failed)
		{
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 12.0,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			TextBlock textBlock = Kit.Text(L("Failed"), 13.0, Kit.Regular, W(0.85));
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			stackPanel.Children.Add(textBlock);
			TextBlock textBlock2 = Kit.Text(L("TryAgain"), 13.0, Kit.Semibold, Look.Brush(Colors.Black));
			textBlock2.VerticalAlignment = VerticalAlignment.Center;
			stackPanel.Children.Add(Kit.Tap(new Border
			{
				Height = 30.0,
				Padding = new Thickness(16.0, 0.0, 16.0, 0.0),
				CornerRadius = new CornerRadius(15.0),
				Background = Look.Brush(Colors.White),
				Child = textBlock2
			}, delegate
			{
				store.OpenAsync();
			}));
			grid.Children.Add(stackPanel);
		}
		else
		{
			grid.Children.Add(new ProgressRing
			{
				Width = 18.0,
				Height = 18.0,
				IsActive = true,
				Foreground = W(0.7),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			});
		}
		return grid;
	}

	private Border BringBack()
	{
		Grid grid = new Grid
		{
			Width = 36.0,
			Height = 36.0
		};
		grid.Children.Add(new Ellipse
		{
			Fill = Look.Brush(Look.Black(0.42))
		});
		grid.Children.Add(new Ellipse
		{
			Stroke = W(0.3),
			StrokeThickness = 0.5
		});
		grid.Children.Add(Kit.Icon("chevron.up", 12.0, W(1.0)));
		Border obj = new Border
		{
			Child = grid,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Bottom,
			Margin = new Thickness(0.0, 0.0, 0.0, 18.0 * u),
			Visibility = Visibility.Collapsed
		};
		ToolTipService.SetToolTip(obj, L("ShowPanel"));
		return Kit.Tap(obj, delegate
		{
			SetPanel(hidden: false);
		});
	}

	public void TogglePanel()
	{
		SetPanel(!store.PanelHidden);
	}

	private void SetPanel(bool hidden)
	{
		if (store.State != WallpaperGallery.Phase.Ready && hidden)
		{
			return;
		}
		if (hidden)
		{
			CloseMenu();
		}
		store.PanelHidden = hidden;
		double num = panelH + 16.0 * u;
		if (hidden)
		{
			bringBack.Visibility = Visibility.Visible;
			bringBack.Opacity = 0.0;
			Kit.Fade(bringBack, 1.0, 0.25);
			SpringTo(panelShift, "Y", 0.0, num);
			Ease(panel, "Opacity", 1.0, 0.0, 0.25, delegate
			{
				if (store.PanelHidden)
				{
					panel.Visibility = Visibility.Collapsed;
				}
			});
		}
		else
		{
			bringBack.Visibility = Visibility.Collapsed;
			panel.Visibility = Visibility.Visible;
			SpringTo(panelShift, "Y", num, 0.0);
			Ease(panel, "Opacity", 0.0, 1.0, 0.25);
		}
	}

	private static void Ease(DependencyObject target, string property, double from, double to, double seconds, Action? then = null)
	{
		DoubleAnimation doubleAnimation = new DoubleAnimation
		{
			From = from,
			To = to,
			Duration = TimeSpan.FromSeconds(seconds),
			EasingFunction = new SineEase
			{
				EasingMode = EasingMode.EaseInOut
			}
		};
		Storyboard.SetTarget(doubleAnimation, target);
		Storyboard.SetTargetProperty(doubleAnimation, property);
		Storyboard storyboard = new Storyboard();
		storyboard.Children.Add(doubleAnimation);
		if (then != null)
		{
			storyboard.Completed += delegate
			{
				then();
			};
		}
		storyboard.Begin();
	}

	private static void SpringTo(DependencyObject target, string property, double from, double to, Spring? with = null)
	{
		Spring spring = with ?? PanelSpring;
		DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames();
		double y = from - to;
		double num = Math.Min(spring.SettleTime(y, 0.0), 1.5);
		for (double num2 = 0.0; num2 <= num; num2 += 1.0 / 60.0)
		{
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(num2),
				Value = to + spring.At(num2, y, 0.0).Offset
			});
		}
		doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
		{
			KeyTime = TimeSpan.FromSeconds(num + 1.0 / 60.0),
			Value = to
		});
		Storyboard.SetTarget(doubleAnimationUsingKeyFrames, target);
		Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, property);
		Storyboard storyboard = new Storyboard();
		storyboard.Children.Add(doubleAnimationUsingKeyFrames);
		storyboard.Begin();
	}

	private static void Spring(ScaleTransform grow, double to)
	{
		SpringTo(grow, "ScaleX", grow.ScaleX, to, HoverSpring);
		SpringTo(grow, "ScaleY", grow.ScaleY, to, HoverSpring);
	}
}
