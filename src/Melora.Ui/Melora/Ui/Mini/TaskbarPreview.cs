using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Taskbar;
using WinRT;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.UI;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class TaskbarPreview : Grid
{
	public const double BarHeight = 24.0;

	private static Task<(BitmapImage? sharp, BitmapImage? soft)>? wallpaper;

	private static string? wallpaperKey;

	private readonly Image sharp = new Image
	{
		Stretch = Stretch.UniformToFill,
		VerticalAlignment = VerticalAlignment.Bottom
	};

	private readonly Image soft = new Image
	{
		Stretch = Stretch.UniformToFill,
		VerticalAlignment = VerticalAlignment.Bottom
	};

	private readonly Grid bar = new Grid
	{
		Height = 24.0,
		VerticalAlignment = VerticalAlignment.Bottom
	};

	private readonly Rectangle tint = new Rectangle();

	private readonly Rectangle pulse = new Rectangle
	{
		Opacity = 0.0
	};

	private readonly Rectangle sheen = new Rectangle();

	private readonly Rectangle line = new Rectangle
	{
		Height = 0.5,
		VerticalAlignment = VerticalAlignment.Top
	};

	private readonly RectangleGeometry under = new RectangleGeometry();

	private Storyboard? beating;

	private readonly bool ownWallpaper;

	private int loads;

	private string? shownKey;

	public TaskbarPreview(double height, bool line11, bool wallpaper = true)
	{
		base.Height = height;
		base.CornerRadius = new CornerRadius(9.0);
		base.Background = Fallback();
		base.Children.Add(sharp);
		soft.Clip = under;
		base.Children.Add(soft);
		bar.Children.Add(tint);
		bar.Children.Add(pulse);
		bar.Children.Add(sheen);
		line.Fill = Look.Brush(Look.White(0.1));
		line.Visibility = ((!line11) ? Visibility.Collapsed : Visibility.Visible);
		bar.Children.Add(line);
		bar.Children.Add(Buttons(24.0));
		base.Children.Add(bar);
		base.SizeChanged += delegate
		{
			Layout();
		};
		soft.SizeChanged += delegate
		{
			Layout();
		};
		ownWallpaper = wallpaper;
		if (wallpaper)
		{
			LoadAsync();
		}
	}

	private async Task LoadAsync()
	{
		int mine = ++loads;
		(Task<(BitmapImage?, BitmapImage?)> Picture, string? Key) tuple = Wallpaper();
		Task<(BitmapImage, BitmapImage)> item = tuple.Picture;
		string item2 = tuple.Key;
		shownKey = item2;
		var (source, source2) = await item;
		if (mine == loads)
		{
			sharp.Source = source;
			soft.Source = source2;
		}
	}

	public void WallpaperChanged()
	{
		if (ownWallpaper && DesktopPicture.Now()?.Key != shownKey)
		{
			LoadAsync();
		}
	}

	private static (Task<(BitmapImage?, BitmapImage?)> Picture, string? Key) Wallpaper()
	{
		(string, string)? tuple = DesktopPicture.Now();
		if (wallpaper == null || tuple?.Item2 != wallpaperKey)
		{
			wallpaperKey = tuple?.Item2;
			wallpaper = LoadWallpaper(tuple?.Item1);
		}
		return (Picture: wallpaper, Key: wallpaperKey);
	}

	private void Layout()
	{
		base.Clip = new RectangleGeometry
		{
			Rect = new Rect(0.0, 0.0, base.ActualWidth, base.ActualHeight)
		};
		double num = ((soft.ActualHeight > 0.0) ? soft.ActualHeight : base.ActualHeight);
		double width = ((soft.ActualWidth > 0.0) ? soft.ActualWidth : base.ActualWidth);
		under.Rect = new Rect(0.0, num - 24.0, width, 24.0);
	}

	public void Show(TaskbarMode mode, uint argb, Color? cover, bool hideLine)
	{
		var (fill, flag, color) = Paint(mode, argb, cover);
		tint.Fill = fill;
		soft.Opacity = (flag ? 1 : 0);
		sheen.Fill = Look.Brush((mode == TaskbarMode.Acrylic) ? Look.White(0.06) : Look.White(0.0));
		if (line.Visibility == Visibility.Visible || hideLine)
		{
			line.Opacity = ((!hideLine) ? 1 : 0);
		}
		if (mode != TaskbarMode.Beat || !(beating != null) || !(pulse.Fill is SolidColorBrush solidColorBrush) || !(solidColorBrush.Color == color))
		{
			beating?.Stop();
			beating = null;
			pulse.Opacity = 0.0;
			if (mode == TaskbarMode.Beat)
			{
				pulse.Fill = Look.Brush(color);
				DoubleAnimation doubleAnimation = new DoubleAnimation
				{
					From = 0.0,
					To = 1.0,
					Duration = TimeSpan.FromSeconds(0.25),
					AutoReverse = true,
					RepeatBehavior = RepeatBehavior.Forever,
					EasingFunction = new SineEase
					{
						EasingMode = EasingMode.EaseOut
					}
				};
				Storyboard.SetTarget(doubleAnimation, pulse);
				Storyboard.SetTargetProperty(doubleAnimation, "Opacity");
				beating = new Storyboard();
				beating.Children.Add(doubleAnimation);
				beating.Begin();
			}
		}
	}

	public static (Brush fill, bool blurred, Color glow) Paint(TaskbarMode mode, uint argb, Color? cover)
	{
		uint? obj;
		if (cover.HasValue)
		{
			Color valueOrDefault = cover.GetValueOrDefault();
			obj = TaskbarColor.From(byte.MaxValue, valueOrDefault.R, valueOrDefault.G, valueOrDefault.B);
		}
		else
		{
			obj = null;
		}
		uint? cover2 = obj;
		TaskbarAppearance taskbarAppearance = TaskbarLooks.Resolve(mode, argb, cover2, 0.0);
		(SolidColorBrush, bool, Color) tuple;
		switch (mode)
		{
		case TaskbarMode.Normal:
			tuple = (Look.Brush(LightTaskbar() ? Look.Rgba(0.93, 0.93, 0.94, 0.86) : Look.Rgba(0.13, 0.13, 0.14, 0.86)), true, default(Color));
			break;
		case TaskbarMode.Beat:
			tuple = (Look.Brush(C(taskbarAppearance.Argb)), true, C(TaskbarLooks.Pulse(argb, 1.0)));
			break;
		default:
		{
			SolidColorBrush item = Look.Brush(C(taskbarAppearance.Argb));
			TaskbarMode mode2 = taskbarAppearance.Mode;
			bool item2 = (uint)(mode2 - 3) <= 1u;
			tuple = (item, item2, default(Color));
			break;
		}
		}
		(SolidColorBrush, bool, Color) tuple2 = tuple;
		return (fill: tuple2.Item1, blurred: tuple2.Item2, glow: tuple2.Item3);
		static Color C(uint v)
		{
			return Color.FromArgb(TaskbarColor.A(v), (byte)(v >> 16), (byte)(v >> 8), (byte)v);
		}
	}

	internal static bool LightTaskbar()
	{
		if (MiniShell.PosedDark.HasValue)
		{
			return false;
		}
		try
		{
			return Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "SystemUsesLightTheme", 0) is int num && num == 1;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static Grid Buttons(double height)
	{
		Grid grid = new Grid();
		double num = height / 24.0;
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 5.0 * num,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		Grid grid2 = new Grid
		{
			Width = 11.0 * num,
			Height = 11.0 * num
		};
		for (int i = 0; i < 4; i++)
		{
			grid2.Children.Add(new Border
			{
				Width = 5.0 * num,
				Height = 5.0 * num,
				CornerRadius = new CornerRadius(0.8 * num),
				Background = Look.Brush(Look.Rgba(0.3, 0.65, 1.0)),
				HorizontalAlignment = ((i % 2 != 0) ? HorizontalAlignment.Right : HorizontalAlignment.Left),
				VerticalAlignment = ((i >= 2) ? VerticalAlignment.Bottom : VerticalAlignment.Top)
			});
		}
		stackPanel.Children.Add(grid2);
		Color[] array = new Color[4]
		{
			Look.Rgba(0.95, 0.75, 0.25),
			Look.Rgba(0.2, 0.55, 0.95),
			Look.Rgba(0.25, 0.8, 0.45),
			Look.Rgba(0.92, 0.35, 0.3)
		};
		foreach (Color c in array)
		{
			stackPanel.Children.Add(new Border
			{
				Width = 11.0 * num,
				Height = 11.0 * num,
				CornerRadius = new CornerRadius(2.5 * num),
				Background = Look.Brush(c)
			});
		}
		grid.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 2.0 * num,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 8.0 * num, 0.0)
		};
		stackPanel2.Children.Add(new Border
		{
			Width = 18.0 * num,
			Height = 2.5 * num,
			CornerRadius = new CornerRadius(1.2 * num),
			Background = Look.Brush(Look.White(0.75)),
			HorizontalAlignment = HorizontalAlignment.Right
		});
		stackPanel2.Children.Add(new Border
		{
			Width = 24.0 * num,
			Height = 2.5 * num,
			CornerRadius = new CornerRadius(1.2 * num),
			Background = Look.Brush(Look.White(0.5))
		});
		grid.Children.Add(stackPanel2);
		return grid;
	}

	public static LinearGradientBrush Fallback()
	{
		return new LinearGradientBrush
		{
			StartPoint = new Point(0f, 0f),
			EndPoint = new Point(1f, 1f),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Look.Rgba(0.98, 0.62, 0.38),
					Offset = 0.0
				},
				new GradientStop
				{
					Color = Look.Rgba(0.78, 0.36, 0.52),
					Offset = 0.5
				},
				new GradientStop
				{
					Color = Look.Rgba(0.25, 0.27, 0.55),
					Offset = 1.0
				}
			}
		};
	}

	private static async Task<(BitmapImage?, BitmapImage?)> LoadWallpaper(string? path)
	{
		_ = 2;
		try
		{
			if (path == null)
			{
				return (null, null);
			}
			byte[] bytes = await File.ReadAllBytesAsync(path);
			return (await Read(900), await Read(32));
			async Task<BitmapImage> Read(int width)
			{
				BitmapImage image = new BitmapImage
				{
					DecodePixelWidth = width
				};
				using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
				await stream.WriteAsync(bytes.AsBuffer());
				stream.Seek(0uL);
				await image.SetSourceAsync(stream);
				return image;
			}
		}
		catch (Exception e)
		{
			Log.Error("mini: taskbar wallpaper", e);
			return (null, null);
		}
	}
}
