using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Melora.Diagnostics;
using Melora.Island;
using Melora.Platform;
using WinRT;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class ShapePicture : Grid
{
	private sealed class PathSink : IslandOutline.ISink
	{
		private PathFigure figure = new PathFigure();

		public PathGeometry Geometry { get; } = new PathGeometry();

		public void Begin(Vector2 p)
		{
			figure = new PathFigure
			{
				StartPoint = new Point(p.X, p.Y),
				IsClosed = true,
				IsFilled = true
			};
		}

		public void Line(Vector2 p)
		{
			figure.Segments.Add(new LineSegment
			{
				Point = new Point(p.X, p.Y)
			});
		}

		public void Cubic(Vector2 c1, Vector2 c2, Vector2 end)
		{
			figure.Segments.Add(new BezierSegment
			{
				Point1 = new Point(c1.X, c1.Y),
				Point2 = new Point(c2.X, c2.Y),
				Point3 = new Point(end.X, end.Y)
			});
		}

		public void End()
		{
			Geometry.Figures.Add(figure);
		}
	}

	private static Task<BitmapImage?>? wallpaper;

	private static string? wallpaperKey;

	private readonly bool floating;

	private string? shownKey;

	private int draws;

	public ShapePicture(bool floating)
	{
		this.floating = floating;
		base.Background = new LinearGradientBrush
		{
			StartPoint = new Point(0f, 0f),
			EndPoint = new Point(0f, 1f),
			GradientStops = 
			{
				new GradientStop
				{
					Color = Look.Rgba(0.36, 0.42, 0.56),
					Offset = 0.0
				},
				new GradientStop
				{
					Color = Look.Rgba(0.2, 0.2, 0.3),
					Offset = 1.0
				}
			}
		};
		base.SizeChanged += delegate
		{
			Draw();
		};
	}

	private async Task Draw()
	{
		double w = base.ActualWidth;
		double h = base.ActualHeight;
		if (w <= 0.0)
		{
			return;
		}
		int mine = ++draws;
		bool num = Environment.GetCommandLineArgs().Any((string a) => a.StartsWith("--render-", StringComparison.Ordinal));
		BitmapImage bitmapImage = null;
		if (!num)
		{
			(Task<BitmapImage?> Picture, string? Key) tuple = Wallpaper();
			Task<BitmapImage> item = tuple.Picture;
			string item2 = tuple.Key;
			shownKey = item2;
			bitmapImage = await item;
		}
		if (mine == draws)
		{
			base.Children.Clear();
			MonitorInfo monitorInfo = Monitors.Primary();
			double num2 = (double)monitorInfo.Bounds.Width / monitorInfo.Scale;
			double num3 = (double)monitorInfo.Bounds.Height / monitorInfo.Scale;
			double num4 = w / 400.0;
			base.Clip = new RectangleGeometry
			{
				Rect = new Windows.Foundation.Rect(0.0, 0.0, w, h)
			};
			if (bitmapImage != null)
			{
				base.Children.Add(new Image
				{
					Source = bitmapImage,
					Stretch = Stretch.UniformToFill,
					Width = num2 * num4,
					Height = num3 * num4,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Top
				});
			}
			NotchGeometry notchGeometry = NotchGeometry.For(num2, floating ? IslandShapeChoice.Floating : IslandShapeChoice.Classic, (double)monitorInfo.TopTaskbar / monitorInfo.Scale);
			bool hasNotch = notchGeometry.HasNotch;
			Melora.Island.Size size = Melora.Island.Island.Size(notchGeometry.NotchSize, IslandMode.Closed);
			double num5 = Melora.Island.Island.Corner(IslandMode.Closed, hasNotch, size.Height);
			double num6 = Melora.Island.Island.Flare(IslandMode.Closed, hasNotch);
			double num7 = (size.Width + 2.0 * num6) * num4;
			double num8 = size.Height * num4;
			Grid grid = new Grid
			{
				Width = num7,
				Height = num8,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, notchGeometry.Top * num4, 0.0, 0.0)
			};
			PathSink pathSink = new PathSink();
			if (hasNotch)
			{
				IslandOutline.Classic(pathSink, num7, num8, num6 * num4, num5 * num4);
			}
			else
			{
				IslandOutline.Rounded(pathSink, num7, num8, num5 * num4);
			}
			grid.Children.Add(new Microsoft.UI.Xaml.Shapes.Path
			{
				Data = pathSink.Geometry,
				Fill = Look.Brush(Look.Black(1.0))
			});
			double num9 = 15.0 * num4;
			grid.Children.Add(new Ellipse
			{
				Width = num9,
				Height = num9,
				Fill = Look.Brush(Look.Gray(0.28)),
				HorizontalAlignment = HorizontalAlignment.Left,
				Margin = new Thickness((num6 + 12.0) * num4, 0.0, 0.0, 0.0)
			});
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 1.6 * num4,
				HorizontalAlignment = HorizontalAlignment.Right,
				Margin = new Thickness(0.0, 0.0, (num6 + 12.0) * num4, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			double[] array = new double[5] { 5.0, 9.0, 6.0, 8.0, 4.0 };
			foreach (double num11 in array)
			{
				stackPanel.Children.Add(new Border
				{
					Width = 2.0 * num4,
					Height = num11 * num4,
					CornerRadius = new CornerRadius(num4),
					Background = Look.Brush(Look.White(0.75)),
					VerticalAlignment = VerticalAlignment.Center
				});
			}
			grid.Children.Add(stackPanel);
			base.Children.Add(grid);
		}
	}

	public void WallpaperChanged()
	{
		if (base.ActualWidth > 0.0 && DesktopPicture.Now()?.Key != shownKey)
		{
			Draw();
		}
	}

	private static (Task<BitmapImage?> Picture, string? Key) Wallpaper()
	{
		(string, string)? tuple = DesktopPicture.Now();
		if (wallpaper == null || tuple?.Item2 != wallpaperKey)
		{
			wallpaperKey = tuple?.Item2;
			wallpaper = LoadWallpaper(tuple?.Item1);
		}
		return (Picture: wallpaper, Key: wallpaperKey);
	}

	private static async Task<BitmapImage?> LoadWallpaper(string? path)
	{
		_ = 2;
		try
		{
			if (path == null)
			{
				return null;
			}
			byte[] source = await File.ReadAllBytesAsync(path);
			BitmapImage image = new BitmapImage
			{
				DecodePixelWidth = 900
			};
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			await stream.WriteAsync(source.AsBuffer());
			stream.Seek(0uL);
			await image.SetSourceAsync(stream);
			return image;
		}
		catch (Exception e)
		{
			Log.Error("mini: wallpaper", e);
			return null;
		}
	}
}
