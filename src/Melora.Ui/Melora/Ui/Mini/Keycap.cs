using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.UI;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Melora.Ui.Mini;

public static class Keycap
{
	public sealed record Colors(Color Shine, Color Top, Color Side, Color Legend);

	public static readonly Colors Graphite = new Colors(Hex(4868945u), Hex(3882049u), Hex(2434602u), Hex(15592941u));

	private static Color Hex(uint v)
	{
		return Color.FromArgb(byte.MaxValue, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
	}

	public static Grid Make(Colors c, double size, BuddyMood mood, Point look = default(Point))
	{
		double num = size * 0.24;
		Grid obj = new Grid
		{
			Width = size,
			Height = size,
			Children = { (UIElement)new Border
			{
				CornerRadius = new CornerRadius(num),
				Background = new SolidColorBrush(c.Side),
				BorderBrush = Look.Brush(Look.Black(0.2)),
				BorderThickness = new Thickness(0.5)
			} }
		};
		Grid grid = new Grid
		{
			Width = size * 0.78,
			Height = size * 0.74,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			RenderTransform = new TranslateTransform
			{
				Y = (0.0 - size) * 0.068
			}
		};
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(num * 0.75),
			Background = new LinearGradientBrush
			{
				StartPoint = new Point(0f, 0f),
				EndPoint = new Point(0f, 1f),
				GradientStops = 
				{
					new GradientStop
					{
						Color = c.Shine,
						Offset = 0.0
					},
					new GradientStop
					{
						Color = c.Top,
						Offset = 1.0
					}
				}
			}
		});
		Canvas canvas = new Canvas
		{
			Width = 0.0,
			Height = 0.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		double num2 = 1.15 * size / 50.0;
		canvas.RenderTransform = new CompositeTransform
		{
			ScaleX = num2,
			ScaleY = num2,
			TranslateX = look.X * num2,
			TranslateY = look.Y * num2
		};
		Face(canvas, mood, new SolidColorBrush(c.Legend));
		grid.Children.Add(canvas);
		obj.Children.Add(grid);
		return obj;
	}

	private static void Face(Canvas f, BuddyMood mood, Brush ink)
	{
		double[] array;
		if ((mood == BuddyMood.Typing || mood == BuddyMood.Celebrating) ? true : false)
		{
			array = new double[2] { -9.5, 9.5 };
			foreach (double cx in array)
			{
				Put(f, new Ellipse
				{
					Width = 4.4,
					Height = 2.4,
					Fill = Look.Brush(Look.Rgba(1.0, 0.42, 0.5, 0.38))
				}, cx, 2.8);
			}
		}
		array = new double[2] { -6.5, 6.5 };
		foreach (double num in array)
		{
			switch (mood)
			{
			case BuddyMood.Resting:
				Put(f, new Rectangle
				{
					Width = 3.6,
					Height = 5.4,
					RadiusX = 1.8,
					RadiusY = 1.8,
					Fill = ink
				}, num, -2.6);
				break;
			case BuddyMood.Typing:
				Put(f, new Rectangle
				{
					Width = 3.6,
					Height = 4.4,
					RadiusX = 1.8,
					RadiusY = 1.8,
					Fill = ink
				}, num, -2.6);
				break;
			case BuddyMood.Record:
				Put(f, Star(ink), num, -2.6);
				break;
			case BuddyMood.Celebrating:
				f.Children.Add(Line(Chevron(), ink, 1.5, num, -2.6));
				break;
			case BuddyMood.Sleepy:
				f.Children.Add(Line(Quad(new Point(-2.4, -0.4), new Point(0.0, 1.8), new Point(2.4, -0.4)), ink, 1.3, num, -2.6));
				break;
			}
		}
		switch (mood)
		{
		case BuddyMood.Resting:
			f.Children.Add(Line(Smile(), ink, 1.3, 0.0, 5.0));
			break;
		case BuddyMood.Typing:
			f.Children.Add(Filled(OpenSmile(2.8, 4.8), ink, 0.0, 5.0));
			break;
		case BuddyMood.Sleepy:
			Put(f, new Ellipse
			{
				Width = 3.7,
				Height = 3.7,
				Stroke = ink,
				StrokeThickness = 1.1
			}, 0.0, 5.0);
			break;
		default:
			f.Children.Add(Filled(OpenSmile(3.8, 6.6), ink, 0.0, 5.0));
			break;
		}
	}

	private static void Put(Canvas f, FrameworkElement e, double cx, double cy)
	{
		Canvas.SetLeft(e, cx - e.Width / 2.0);
		Canvas.SetTop(e, cy - e.Height / 2.0);
		f.Children.Add(e);
	}

	private static Path Line(PathGeometry g, Brush ink, double width, double x, double y)
	{
		return new Path
		{
			Data = g,
			Stroke = ink,
			StrokeThickness = width,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round,
			StrokeLineJoin = PenLineJoin.Round,
			RenderTransform = new TranslateTransform
			{
				X = x,
				Y = y
			}
		};
	}

	private static Path Filled(PathGeometry g, Brush ink, double x, double y)
	{
		return new Path
		{
			Data = g,
			Fill = ink,
			RenderTransform = new TranslateTransform
			{
				X = x,
				Y = y
			}
		};
	}

	private static PathGeometry Smile()
	{
		return Quad(new Point(-2.8, -0.6), new Point(0f, 2f), new Point(2.8, -0.6));
	}

	private static PathGeometry Chevron()
	{
		PathFigure pathFigure = new PathFigure
		{
			StartPoint = new Point(-2.4, 1.1)
		};
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(0.0, -1.3)
		});
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(2.4, 1.1)
		});
		return new PathGeometry
		{
			Figures = { pathFigure }
		};
	}

	private static PathGeometry OpenSmile(double w, double d)
	{
		PathFigure pathFigure = new PathFigure
		{
			StartPoint = new Point(0.0 - w, -1.0),
			IsClosed = true,
			IsFilled = true
		};
		pathFigure.Segments.Add(new LineSegment
		{
			Point = new Point(w, -1.0)
		});
		pathFigure.Segments.Add(new QuadraticBezierSegment
		{
			Point1 = new Point(0.0, -1.0 + d),
			Point2 = new Point(0.0 - w, -1.0)
		});
		return new PathGeometry
		{
			Figures = { pathFigure }
		};
	}

	private static PathGeometry Quad(Point a, Point c, Point b)
	{
		PathFigure pathFigure = new PathFigure
		{
			StartPoint = a
		};
		pathFigure.Segments.Add(new QuadraticBezierSegment
		{
			Point1 = c,
			Point2 = b
		});
		return new PathGeometry
		{
			Figures = { pathFigure }
		};
	}

	private static Path Star(Brush ink)
	{
		PathFigure pathFigure = new PathFigure
		{
			IsClosed = true,
			IsFilled = true
		};
		for (int i = 0; i < 10; i++)
		{
			double num = ((i % 2 == 0) ? 3.4 : 1.4);
			double num2 = -Math.PI / 2.0 + (double)i * Math.PI / 5.0;
			Point point = new Point(3.4 + num * Math.Cos(num2), 3.4 + num * Math.Sin(num2));
			if (i == 0)
			{
				pathFigure.StartPoint = point;
				continue;
			}
			pathFigure.Segments.Add(new LineSegment
			{
				Point = point
			});
		}
		return new Path
		{
			Data = new PathGeometry
			{
				Figures = { pathFigure }
			},
			Fill = ink,
			Width = 6.8,
			Height = 6.8
		};
	}
}
