using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Melora.Imaging;
using Windows.Foundation;
using Windows.UI;

namespace Melora.Ui.Mini;

public static class Art
{
	private static readonly ConcurrentDictionary<(double, double, double, double), byte[]> coverShadows = new ConcurrentDictionary<(double, double, double, double), byte[]>();

	private const double ShadowReach = 0.2;

	private const int PxPerPt = 2;

	private static readonly (double At, double A)[] Wedges = new(double, double)[10]
	{
		(0.0, 0.0),
		(0.11, 0.08),
		(0.15, 0.0),
		(0.44, 0.0),
		(0.5, 0.05),
		(0.55, 0.0),
		(0.76, 0.0),
		(0.81, 0.065),
		(0.86, 0.0),
		(1.0, 0.0)
	};

	private static readonly (double At, double A)[] Sheen = new(double, double)[7]
	{
		(0.0, 0.0),
		(0.11, 0.14),
		(0.17, 0.0),
		(0.5, 0.0),
		(0.59, 0.09),
		(0.66, 0.0),
		(1.0, 0.0)
	};

	private static readonly ConcurrentDictionary<(char, int), byte[]> painted = new ConcurrentDictionary<(char, int), byte[]>();

	public static Border Cover(Look look, ImageSource? art, double side, double radius)
	{
		return new Border
		{
			Width = side,
			Height = side,
			CornerRadius = new CornerRadius(radius),
			Background = ((art != null) ? ((Brush)new ImageBrush
			{
				ImageSource = art,
				Stretch = Stretch.UniformToFill
			}) : ((Brush)Look.Brush(Look.Gray(0.3))))
		};
	}

	public static Canvas CoverShadow(double side, double corner, double radius = 7.0, double opacity = 0.3, double dy = 4.0)
	{
		double reach = Math.Ceiling(radius * 1.5);
		double box = side + 2.0 * reach;
		int px = Math.Max(1, (int)Math.Ceiling(box * 2.0));
		byte[] orAdd = coverShadows.GetOrAdd((side, corner, radius, opacity), delegate
		{
			double num = (double)px / box;
			byte[] array = new byte[px * px * 4];
			for (int i = 0; i < px; i++)
			{
				for (int j = 0; j < px; j++)
				{
					double num2 = ((double)j + 0.5) / num - reach;
					double num3 = ((double)i + 0.5) / num - reach;
					double num4 = Math.Clamp(num2, corner, side - corner);
					double num5 = Math.Clamp(num3, corner, side - corner);
					if (num2 >= 0.0 && num3 >= 0.0 && num2 <= side && num3 <= side && (num2 - num4) * (num2 - num4) + (num3 - num5) * (num3 - num5) <= corner * corner)
					{
						array[(i * px + j) * 4 + 3] = (byte)Math.Round(255.0 * opacity);
					}
				}
			}
			return SoftImage.Blur(new Pixels(px, px, array), radius / 2.0 * num).Bgra;
		});
		WriteableBitmap writeableBitmap = new WriteableBitmap(px, px);
		using (Stream stream = writeableBitmap.PixelBuffer.AsStream())
		{
			stream.Write(orAdd, 0, orAdd.Length);
		}
		writeableBitmap.Invalidate();
		Image image = new Image
		{
			Source = writeableBitmap,
			Width = box,
			Height = box,
			Stretch = Stretch.Fill,
			IsHitTestVisible = false
		};
		Canvas.SetLeft(image, 0.0 - reach);
		Canvas.SetTop(image, 0.0 - reach + dy);
		return new Canvas
		{
			Width = side,
			Height = side,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false,
			Children = { (UIElement)image }
		};
	}

	public static Grid Mark(double side)
	{
		Grid host = new Grid
		{
			Width = side,
			Height = side
		};
		host.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(side * 0.22),
			Background = new LinearGradientBrush
			{
				StartPoint = new Point(0.0, 0.0),
				EndPoint = new Point(1.0, 1.0),
				GradientStops = 
				{
					new GradientStop
					{
						Color = Look.Rgba(0.13, 0.14, 0.22),
						Offset = 0.0
					},
					new GradientStop
					{
						Color = Look.Rgba(0.06, 0.06, 0.1),
						Offset = 1.0
					}
				}
			},
			BorderBrush = Look.Brush(Look.White(0.14)),
			BorderThickness = new Thickness(Math.Max(0.6, side * 0.012))
		});
		StackPanel bars = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = side * 0.055,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		double[] heights = new double[5] { 0.3, 0.45, 0.56, 0.4, 0.24 };
		Color[] tints = new Color[5]
		{
			Look.Rgba(0.62, 0.42, 1.0),
			Look.Rgba(0.58, 0.43, 1.0),
			Look.Rgba(0.54, 0.45, 1.0),
			Look.Rgba(0.38, 0.58, 1.0),
			Look.Rgba(0.22, 0.82, 1.0)
		};
		double width = side * 0.105;
		for (int i = 0; i < heights.Length; i++)
		{
			bars.Children.Add(new Border
			{
				Width = width,
				Height = side * heights[i],
				CornerRadius = new CornerRadius(width / 2.0),
				Background = Look.Brush(tints[i]),
				VerticalAlignment = VerticalAlignment.Center
			});
		}
		host.Children.Add(bars);
		return host;
	}

	public static Grid Vinyl(ImageSource? art, double d, bool spinning)
	{
		Grid grid = new Grid
		{
			Width = d,
			Height = d
		};
		double num = d * 0.2;
		grid.Children.Add(Layer('s', d, d + 2.0 * num, new Thickness(0.0 - num)));
		Grid grid2 = new Grid
		{
			Width = d,
			Height = d,
			RenderTransformOrigin = new Point(0.5, 0.5)
		};
		grid.Children.Add(grid2);
		grid2.Children.Add(new Ellipse
		{
			Fill = Look.Brush(Look.Gray(0.06))
		});
		double num2 = Math.Max(0.4, d * 0.005);
		for (int i = 0; i < 17; i++)
		{
			double num3 = d * (double)(4 + i * 2) / 120.0;
			grid2.Children.Add(new Ellipse
			{
				Width = d - 2.0 * num3 + num2,
				Height = d - 2.0 * num3 + num2,
				Stroke = Look.Brush(Look.White((i % 4 == 0) ? 0.06 : 0.025)),
				StrokeThickness = num2
			});
		}
		grid2.Children.Add(Layer('w', d, d, new Thickness(0.0)));
		double num4 = d * 0.36;
		grid2.Children.Add(new Ellipse
		{
			Width = num4,
			Height = num4,
			Fill = ((art != null) ? ((Brush)new ImageBrush
			{
				ImageSource = art,
				Stretch = Stretch.UniformToFill
			}) : ((Brush)Look.Brush(Look.Gray(0.35))))
		});
		double width = d * 0.075;
		double num5 = Math.Max(1.2, d * 0.02);
		grid2.Children.Add(new Rectangle
		{
			Width = width,
			Height = num5,
			RadiusX = num5 / 2.0,
			RadiusY = num5 / 2.0,
			Fill = Look.Brush(Look.White(0.85)),
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, d / 2.0 - d * 0.135 - num5 / 2.0, 0.0, 0.0)
		});
		double num6 = d * 0.035;
		grid2.Children.Add(new Ellipse
		{
			Width = num6,
			Height = num6,
			Fill = Look.Brush(Look.Gray(0.85))
		});
		RotateTransform target = (RotateTransform)(grid2.RenderTransform = new RotateTransform());
		if (spinning)
		{
			DoubleAnimation doubleAnimation = new DoubleAnimation
			{
				From = 0.0,
				To = 360.0,
				Duration = TimeSpan.FromSeconds(1.8),
				RepeatBehavior = RepeatBehavior.Forever
			};
			Storyboard.SetTarget(doubleAnimation, target);
			Storyboard.SetTargetProperty(doubleAnimation, "Angle");
			Storyboard s = new Storyboard();
			s.Children.Add(doubleAnimation);
			grid2.Loaded += delegate
			{
				s.Begin();
			};
			grid2.Unloaded += delegate
			{
				s.Stop();
			};
		}
		grid.Children.Add(Layer('h', d, d, new Thickness(0.0)));
		return grid;
	}

	private static Image Layer(char kind, double d, double side, Thickness margin)
	{
		int px = Math.Max(1, (int)Math.Ceiling(side * 2.0));
		double scale = (double)px / side;
		byte[] orAdd = painted.GetOrAdd((kind, px), ((char, int) _) => Paint(kind, d, side, px, scale));
		WriteableBitmap writeableBitmap = new WriteableBitmap(px, px);
		using (Stream stream = writeableBitmap.PixelBuffer.AsStream())
		{
			stream.Write(orAdd, 0, orAdd.Length);
		}
		writeableBitmap.Invalidate();
		return new Image
		{
			Source = writeableBitmap,
			Width = side,
			Height = side,
			Stretch = Stretch.Fill,
			Margin = margin,
			IsHitTestVisible = false
		};
	}

	private static byte[] Paint(char kind, double d, double side, int px, double scale)
	{
		double num = d / 2.0;
		double num2 = side / 2.0;
		double num3 = d * 0.08 / 2.0;
		byte[] array = new byte[px * px * 4];
		for (int i = 0; i < px; i++)
		{
			for (int j = 0; j < px; j++)
			{
				double num4 = ((double)j + 0.5) / scale - num2;
				double num5 = ((double)i + 0.5) / scale - num2;
				double value;
				if (kind == 's')
				{
					double num6 = Math.Sqrt(num4 * num4 + (num5 - d * 0.065) * (num5 - d * 0.065));
					value = 0.45 * Phi((num - num6) / num3);
				}
				else
				{
					double num7 = Math.Sqrt(num4 * num4 + num5 * num5);
					value = Edge(num - num7, scale);
					value *= ((kind == 'w') ? Ramp(Wedges, Turn(num4, num5, 0.0)) : (Ramp(Sheen, Turn(num4, num5, 35.0)) * Edge(num7 - (num - d * 0.33), scale)));
				}
				byte b = (byte)Math.Round(Math.Clamp(value, 0.0, 1.0) * 255.0);
				int num8 = (i * px + j) * 4;
				if (kind != 's')
				{
					array[num8] = (array[num8 + 1] = (array[num8 + 2] = b));
				}
				array[num8 + 3] = b;
			}
		}
		return array;
	}

	private static double Edge(double inside, double scale)
	{
		return Math.Clamp(inside * scale + 0.5, 0.0, 1.0);
	}

	private static double Turn(double dx, double dy, double start)
	{
		double num = (Math.Atan2(dy, dx) * 180.0 / Math.PI - start) % 360.0;
		return ((num < 0.0) ? (num + 360.0) : num) / 360.0;
	}

	private static double Ramp((double At, double A)[] stops, double t)
	{
		for (int i = 1; i < stops.Length; i++)
		{
			if (t <= stops[i].At)
			{
				var (num, num2) = stops[i - 1];
				var (num3, num4) = stops[i];
				if (!(num3 <= num))
				{
					return num2 + (num4 - num2) * (t - num) / (num3 - num);
				}
				return num4;
			}
		}
		return stops[^1].A;
	}

	private static double Phi(double z)
	{
		double num = Math.Abs(z) / Math.Sqrt(2.0);
		double num2 = 1.0 / (1.0 + 0.3275911 * num);
		double num3 = 1.0 - ((((1.061405429 * num2 - 1.453152027) * num2 + 1.421413741) * num2 - 0.284496736) * num2 + 0.254829592) * num2 * Math.Exp((0.0 - num) * num);
		return 0.5 * (1.0 + ((z < 0.0) ? (0.0 - num3) : num3));
	}
}
