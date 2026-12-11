using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using Melora.Animation;
using Melora.Symbols;
using Windows.Foundation;
using Windows.UI;
using Windows.UI.Text;

using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Melora.Ui.Mini;

public static class Kit
{
	private sealed class ColorEase
	{
		public Color To;

		public Storyboard? Running;
	}

	public static readonly FontFamily Inter = new FontFamily("ms-appx:///Assets/Fonts/Inter.ttf#Inter");

	public static readonly FontFamily IconsFilled = new FontFamily("ms-appx:///Assets/Fonts/FluentSystemIcons-Filled.ttf#FluentSystemIcons-Filled");

	public static readonly FontFamily IconsRegular = new FontFamily("ms-appx:///Assets/Fonts/FluentSystemIcons-Regular.ttf#FluentSystemIcons-Regular");

	public static readonly FontWeight Regular = W(400);

	public static readonly FontWeight Medium = W(500);

	public static readonly FontWeight Semibold = W(600);

	public static readonly FontWeight Bold = W(700);

	private static readonly ConditionalWeakTable<SolidColorBrush, ColorEase> colorEases = new ConditionalWeakTable<SolidColorBrush, ColorEase>();

	private static readonly Spring PressSpring = new Spring(0.28, 0.55);

	public static FontWeight W(int weight)
	{
		return new FontWeight
		{
			Weight = (ushort)weight
		};
	}

	public static TextBlock Text(string s, double size, FontWeight weight, Brush color, bool wrap = false)
	{
		return new TextBlock
		{
			Text = (wrap ? NoLoneWord(s) : s),
			FontFamily = Inter,
			FontSize = size,
			FontWeight = weight,
			Foreground = color,
			TextWrapping = ((!wrap) ? TextWrapping.NoWrap : TextWrapping.Wrap),
			TextTrimming = ((!wrap) ? TextTrimming.CharacterEllipsis : TextTrimming.None),
			TextLineBounds = TextLineBounds.Full,
			IsTextScaleFactorEnabled = false
		};
	}

	public static string NoLoneWord(string s)
	{
		if (s.IndexOf(' ') < 0)
		{
			return s;
		}
		string[] array = s.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i];
			int num = text.Length;
			while (num > 0 && char.IsWhiteSpace(text[num - 1]))
			{
				num--;
			}
			if (num < 3)
			{
				continue;
			}
			int num2 = text.LastIndexOf(' ', num - 1);
			if (num2 > 0 && num2 < num - 1)
			{
				int num3 = text.LastIndexOf(' ', num2 - 1);
				if (num3 > 0 && text.AsSpan(0, num3).Trim().Length != 0 && num - num3 - 1 <= 24)
				{
					array[i] = text.Substring(0, num2) + "\u00a0" + text.Substring(num2 + 1);
				}
			}
		}
		return string.Join('\n', array);
	}

	public static FrameworkElement Icon(string sf, double size, Brush color)
	{
		Glyph? glyph = Icons.For(sf);
		if (!glyph.HasValue)
		{
			return Drawn(sf, size, color);
		}
		return new FontIcon
		{
			FontFamily = ((glyph.HasValue && !glyph.GetValueOrDefault().Filled) ? IconsRegular : IconsFilled),
			Glyph = (glyph?.Text ?? ""),
			FontSize = size * 1.15,
			Foreground = color,
			IsTextScaleFactorEnabled = false,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
	}

	public static FrameworkElement Icon(Glyph g, double size, Brush color)
	{
		return new FontIcon
		{
			FontFamily = (g.Filled ? IconsFilled : IconsRegular),
			Glyph = g.Text,
			FontSize = size * 1.15,
			Foreground = color,
			IsTextScaleFactorEnabled = false,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
	}

	private static FrameworkElement Drawn(string sf, double size, Brush color)
	{
		double num = size * 1.15;
		switch (sf)
		{
		case "capsule.fill":
			return new Border
			{
				Width = num,
				Height = num * 0.6,
				CornerRadius = new CornerRadius(num * 0.3),
				Background = color,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
		case "rectangle.topthird.inset.filled":
		{
			double width = num;
			double num4 = num * 0.78;
			double num5 = Math.Max(1.0, num * 0.09);
			return new Grid
			{
				Width = width,
				Height = num4,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Children = 
				{
					(UIElement)new Border
					{
						BorderBrush = color,
						BorderThickness = new Thickness(num5),
						CornerRadius = new CornerRadius(num * 0.16)
					},
					(UIElement)new Border
					{
						Background = color,
						Height = (num4 - 4.0 * num5) / 3.0,
						Margin = new Thickness(2.0 * num5, 2.0 * num5, 2.0 * num5, 0.0),
						VerticalAlignment = VerticalAlignment.Top,
						CornerRadius = new CornerRadius(num * 0.06)
					}
				}
			};
		}
		case "opticaldisc":
		case "opticaldisc.fill":
			return Disc(num, color, sf == "opticaldisc.fill");
		case "rectangle.fill":
			return new Border
			{
				Width = num,
				Height = num * 0.72,
				CornerRadius = new CornerRadius(num * 0.14),
				Background = color,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
		case "waveform":
		{
			double num2 = Math.Max(size * 0.08, 1.1);
			StackPanel stackPanel = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = Math.Max(size * 0.175 - num2, 0.5),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			double[] array = new double[6] { 0.23, 0.66, 1.0, 0.52, 0.8, 0.35 };
			foreach (double num3 in array)
			{
				stackPanel.Children.Add(new Rectangle
				{
					Width = num2,
					Height = Math.Max(size * 1.07 * num3, num2),
					RadiusX = num2 / 2.0,
					RadiusY = num2 / 2.0,
					Fill = color,
					VerticalAlignment = VerticalAlignment.Center
				});
			}
			return stackPanel;
		}
		case "slider.vertical.3":
			return Sliders(size, color);
		case "tram.fill":
		{
			double width = num;
			double thick = Math.Max(size * 0.11, 1.1);
			double dot = Math.Max(size * 0.3, 2.2);
			Grid grid = new Grid
			{
				Width = width,
				Height = num * 0.56,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			grid.Children.Add(new Rectangle
			{
				Height = thick,
				RadiusX = thick / 2.0,
				RadiusY = thick / 2.0,
				Fill = color,
				VerticalAlignment = VerticalAlignment.Center
			});
			Ellipse Mark(double align)
			{
				return new Ellipse
				{
					Width = dot,
					Height = dot,
					Stroke = color,
					StrokeThickness = Math.Max(size * 0.09, 1.0),
					Fill = new SolidColorBrush(Colors.Transparent),
					VerticalAlignment = VerticalAlignment.Center,
					HorizontalAlignment = ((align < 0.0) ? HorizontalAlignment.Left : ((align > 0.0) ? HorizontalAlignment.Right : HorizontalAlignment.Center))
				};
			}
			grid.Children.Add(Mark(-1.0));
			grid.Children.Add(Mark(0.0));
			grid.Children.Add(Mark(1.0));
			return grid;
		}
		case "collage":
		{
			Grid grid = new Grid
			{
				Width = num,
				Height = num,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			double width = num * 0.62;
			double height = num * 0.42;
			(double Angle, double X, double Y, double Alpha)[] bits = new(double, double, double, double)[3]
			{
				(-16.0, -0.08, 0.08, 0.4),
				(13.0, 0.08, -0.06, 0.7),
				(0.0, 0.0, 0.0, 1.0)
			};
			foreach (var bit in bits)
			{
				grid.Children.Add(new Border
				{
					Width = width,
					Height = height,
					CornerRadius = new CornerRadius(num * 0.08),
					Background = color,
					Opacity = bit.Alpha,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					Translation = new Vector3((float)(bit.X * num), (float)(bit.Y * num), 0f),
					RenderTransform = new RotateTransform
					{
						Angle = bit.Angle,
						CenterX = width / 2.0,
						CenterY = height / 2.0
					}
				});
			}
			return grid;
		}
		case "globe":
		{
			// No earth glyph in the icon font; draw the meridian grid instead of
			// returning the empty box the default case used to give this name.
			double c = num / 2.0;
			double r = num * 0.42;
			GeometryGroup geometryGroup = new GeometryGroup();
			geometryGroup.Children.Add(new EllipseGeometry
			{
				Center = new Point(c, c),
				RadiusX = r,
				RadiusY = r
			});
			geometryGroup.Children.Add(new EllipseGeometry
			{
				Center = new Point(c, c),
				RadiusX = r * 0.48,
				RadiusY = r
			});
			geometryGroup.Children.Add(new LineGeometry
			{
				StartPoint = new Point(c - r, c),
				EndPoint = new Point(c + r, c)
			});
			return new Path
			{
				Data = geometryGroup,
				Width = num,
				Height = num,
				Stroke = color,
				StrokeThickness = Math.Max(size * 0.09, 1.0),
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
		}
		default:
			return new Grid
			{
				Width = num,
				Height = num
			};
		}
	}

	private static FrameworkElement Disc(double side, Brush color, bool filled)
	{
		double c = side / 2.0;
		double num = side * 0.46;
		double num2 = side * (filled ? 0.1 : 0.13);
		double num3 = Math.Max(0.8, side * 0.085);
		double num4 = side * 0.29;
		(double, double)[] array = new(double, double)[2]
		{
			(200.0, 250.0),
			(20.0, 70.0)
		};
		Path path = new Path
		{
			Width = side,
			Height = side,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		if (filled)
		{
			GeometryGroup geometryGroup = new GeometryGroup
			{
				FillRule = FillRule.EvenOdd
			};
			geometryGroup.Children.Add(new EllipseGeometry
			{
				Center = new Point(c, c),
				RadiusX = num,
				RadiusY = num
			});
			geometryGroup.Children.Add(new EllipseGeometry
			{
				Center = new Point(c, c),
				RadiusX = num2,
				RadiusY = num2
			});
			PathGeometry pathGeometry = new PathGeometry();
			(double, double)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				var (num5, to) = array2[i];
				pathGeometry.Figures.Add(Arc(num5, to, num4 + num3 * 0.45, closeTo: true, num4 - num3 * 0.45));
			}
			geometryGroup.Children.Add(pathGeometry);
			path.Data = geometryGroup;
			path.Fill = color;
		}
		else
		{
			GeometryGroup geometryGroup2 = new GeometryGroup();
			geometryGroup2.Children.Add(new EllipseGeometry
			{
				Center = new Point(c, c),
				RadiusX = num - num3 / 2.0,
				RadiusY = num - num3 / 2.0
			});
			geometryGroup2.Children.Add(new EllipseGeometry
			{
				Center = new Point(c, c),
				RadiusX = num2,
				RadiusY = num2
			});
			PathGeometry pathGeometry2 = new PathGeometry();
			(double, double)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				var (num6, to2) = array2[i];
				pathGeometry2.Figures.Add(Arc(num6, to2, num4));
			}
			geometryGroup2.Children.Add(pathGeometry2);
			path.Data = geometryGroup2;
			path.Stroke = color;
			path.StrokeThickness = num3;
			path.StrokeStartLineCap = PenLineCap.Round;
			path.StrokeEndLineCap = PenLineCap.Round;
		}
		return path;
		PathFigure Arc(double from, double deg, double radius, bool closeTo = false, double inner = 0.0)
		{
			PathFigure pathFigure = new PathFigure
			{
				StartPoint = At(c, radius, from),
				IsClosed = closeTo,
				IsFilled = closeTo
			};
			pathFigure.Segments.Add(new ArcSegment
			{
				Point = At(c, radius, deg),
				Size = new Size(radius, radius),
				SweepDirection = SweepDirection.Clockwise
			});
			if (closeTo)
			{
				pathFigure.Segments.Add(new LineSegment
				{
					Point = At(c, inner, deg)
				});
				pathFigure.Segments.Add(new ArcSegment
				{
					Point = At(c, inner, from),
					Size = new Size(inner, inner),
					SweepDirection = SweepDirection.Counterclockwise
				});
			}
			return pathFigure;
		}
		static Point At(double cx, double rr, double deg)
		{
			return new Point(cx + rr * Math.Cos(deg * Math.PI / 180.0), cx + rr * Math.Sin(deg * Math.PI / 180.0));
		}
	}

	private static FrameworkElement Sliders(double size, Brush color)
	{
		double num = size * 0.92;
		double num2 = Math.Max(num * 0.075, 1.0);
		double num3 = num * 0.1;
		double num4 = num * 0.39;
		double num5 = 2.0 * num4 + 2.0 * (num3 + num2 / 2.0);
		double y = num2 / 2.0;
		double y2 = num - num2 / 2.0;
		GeometryGroup geometryGroup = new GeometryGroup();
		InlineArray3<(double, double)> buffer = default(InlineArray3<(double, double)>);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray3<(double, double)>, (double, double)>(ref buffer, 0) = (num5 / 2.0 - num4, 0.68);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray3<(double, double)>, (double, double)>(ref buffer, 1) = (num5 / 2.0, 0.34);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray3<(double, double)>, (double, double)>(ref buffer, 2) = (num5 / 2.0 + num4, 0.68);
		ReadOnlySpan<(double, double)> readOnlySpan = global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray3<(double, double)>, (double, double)>(in buffer, 3);
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			(double, double) tuple = readOnlySpan[i];
			double item = tuple.Item1;
			double item2 = tuple.Item2;
			double num6 = num * item2;
			geometryGroup.Children.Add(new LineGeometry
			{
				StartPoint = new Point(item, y),
				EndPoint = new Point(item, num6 - num3)
			});
			geometryGroup.Children.Add(new LineGeometry
			{
				StartPoint = new Point(item, num6 + num3),
				EndPoint = new Point(item, y2)
			});
			geometryGroup.Children.Add(new EllipseGeometry
			{
				Center = new Point(item, num6),
				RadiusX = num3,
				RadiusY = num3
			});
		}
		return new Path
		{
			Data = geometryGroup,
			Width = num5,
			Height = num,
			Stroke = color,
			StrokeThickness = num2,
			StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
	}

	public static Border Card(Look look, UIElement content, Thickness padding, bool tint = false, Color? alert = null)
	{
		Color c = (look.Dark ? Look.White(0.08) : Look.White(0.55));
		Color obj;
		if (!alert.HasValue)
		{
			obj = ((!tint) ? Colors.Transparent : (look.Dark ? Look.White(0.06) : Look.White(0.25)));
		}
		else
		{
			Color valueOrDefault = alert.GetValueOrDefault();
			obj = Color.FromArgb((byte)(255.0 * (look.Dark ? 0.2 : 0.14)), valueOrDefault.R, valueOrDefault.G, valueOrDefault.B);
		}
		Color c2 = obj;
		Grid grid = new Grid();
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(13.0),
			Background = Look.Brush(c2),
			Padding = padding,
			Child = content
		});
		grid.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(13.0),
			BorderBrush = Look.Brush(look.AccentTint(look.Dark ? 0.13 : 0.09)),
			BorderThickness = new Thickness(0.5),
			IsHitTestVisible = false
		});
		return new Border
		{
			CornerRadius = new CornerRadius(13.0),
			Background = Look.Brush(c),
			Child = grid
		};
	}

	public static void SetTint(Look look, Border card, bool tint, double seconds = 0.0)
	{
		Border border = (Border)((Grid)card.Child).Children[0];
		Color color = ((!tint) ? Colors.Transparent : (look.Dark ? Look.White(0.06) : Look.White(0.25)));
		if (border.Background is SolidColorBrush brush)
		{
			EaseColor(brush, color, seconds);
		}
		else
		{
			border.Background = Look.Brush(color);
		}
	}

	public static Border SettingIcon(Look look, string sf, double size = 22.0)
	{
		return new Border
		{
			Width = size,
			Height = size,
			CornerRadius = new CornerRadius(size * 0.32),
			Background = Look.Brush(look.Primary(look.Dark ? 0.07 : 0.05)),
			Child = Icon(sf, size * 0.48, look.Secondary)
		};
	}

	public static StackPanel Group(Look look, string? title, string? caption, params UIElement[] rows)
	{
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 7.0
		};
		if (title != null)
		{
			StackPanel stackPanel3 = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 7.0,
				Margin = new Thickness(6.0, 0.0, 0.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel3.Children.Add(new Border
			{
				Width = 2.5,
				Height = 10.0,
				CornerRadius = new CornerRadius(1.25),
				Background = Look.Brush(look.Accent),
				VerticalAlignment = VerticalAlignment.Center
			});
			stackPanel3.Children.Add(Text(title, 11.0, Semibold, look.Secondary));
			stackPanel.Children.Add(stackPanel3);
		}
		StackPanel stackPanel2 = new StackPanel();
		foreach (UIElement item in rows)
		{
			stackPanel2.Children.Add(item);
		}
		stackPanel.Children.Add(Card(look, stackPanel2, new Thickness(0.0)));
		if (caption != null)
		{
			TextBlock textBlock2 = Text(caption, 10.5, Regular, look.Secondary, wrap: true);
			textBlock2.Margin = new Thickness(6.0, 0.0, 6.0, 0.0);
			stackPanel.Children.Add(textBlock2);
		}
		return stackPanel;
	}

	public static Rectangle Divider(Look look)
	{
		return new Rectangle
		{
			Height = 0.5,
			Fill = look.PrimaryBrush(0.1),
			Margin = new Thickness(44.0, 0.0, 0.0, 0.0)
		};
	}

	public static Grid Row(Look look, string title, string? detail, string sf, UIElement? control, out TextBlock detailText)
	{
		Grid grid = new Grid
		{
			MinHeight = ((detail == null) ? 34 : 42),
			Padding = new Thickness(12.0, 0.0, 12.0, 0.0),
			Background = new SolidColorBrush(Colors.Transparent),
			ColumnSpacing = 10.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Border border = SettingIcon(look, sf);
		border.VerticalAlignment = VerticalAlignment.Center;
		grid.Children.Add(border);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 6.0, 0.0)
		};
		stackPanel.Children.Add(Text(title, 12.5, Regular, look.Label));
		detailText = Text(detail ?? "", 10.5, Regular, look.Secondary);
		detailText.TextWrapping = TextWrapping.WrapWholeWords;
		detailText.MaxLines = 2;
		detailText.Visibility = ((detail == null) ? Visibility.Collapsed : Visibility.Visible);
		stackPanel.Children.Add(detailText);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		if (control is FrameworkElement frameworkElement)
		{
			frameworkElement.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(frameworkElement, 2);
			grid.Children.Add(frameworkElement);
		}
		return grid;
	}

	public static Grid Row(Look look, string title, string? detail, string sf, UIElement? control)
	{
		TextBlock detailText;
		return Row(look, title, detail, sf, control, out detailText);
	}

	public static Grid LinkRow(Look look, string title, string? detail, string sf, Action action, UIElement? trailing = null)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		if (trailing != null)
		{
			stackPanel.Children.Add(trailing);
		}
		stackPanel.Children.Add(Icon("chevron.right", 10.0, look.Tertiary));
		Grid grid = Row(look, title, detail, sf, stackPanel);
		Tap(grid, action);
		return grid;
	}

	public static Border Badge(Look look, string text)
	{
		Color c = look.Primary(0.65);
		return new Border
		{
			CornerRadius = new CornerRadius(20.0),
			Padding = new Thickness(4.5, 1.5, 4.5, 1.5),
			Background = Look.Brush(Color.FromArgb((byte)((double)(int)c.A * 0.18), c.R, c.G, c.B)),
			VerticalAlignment = VerticalAlignment.Center,
			Child = Text(text, 8.5, Bold, Look.Brush(c))
		};
	}

	public static Border Button(Look look, string title, Action action, bool enabled = true)
	{
		return Tap(new Border
		{
			Height = 20.0,
			Padding = new Thickness(9.0, 0.0, 9.0, 0.0),
			CornerRadius = new CornerRadius(5.0),
			Background = look.PrimaryBrush(look.Dark ? 0.16 : 0.07),
			BorderBrush = look.PrimaryBrush(look.Dark ? 0.06 : 0.1),
			BorderThickness = new Thickness(0.5),
			VerticalAlignment = VerticalAlignment.Center,
			Opacity = (enabled ? 1.0 : 0.45),
			IsHitTestVisible = enabled,
			Child = new TextBlock
			{
				Text = title,
				FontFamily = Inter,
				FontSize = 11.5,
				Foreground = look.Label,
				VerticalAlignment = VerticalAlignment.Center,
				IsTextScaleFactorEnabled = false
			}
		}, action);
	}

	public static Border LitIcon(Look look, string sf, double side, double symbol, double corner, bool on)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(LitInk(look, on));
		return new Border
		{
			Width = side,
			Height = side,
			CornerRadius = new CornerRadius(corner),
			Background = new SolidColorBrush(LitFill(look, on)),
			Child = Icon(sf, symbol, solidColorBrush),
			Tag = solidColorBrush
		};
	}

	private static Color LitFill(Look look, bool on)
	{
		return look.Primary(on ? 0.9 : 0.1);
	}

	private static Color LitInk(Look look, bool on)
	{
		if (!on)
		{
			return look.Primary(0.8);
		}
		if (!look.Dark)
		{
			return Colors.White;
		}
		return Colors.Black;
	}

	public static void SetLit(Look look, Border b, bool on, double seconds = 0.0)
	{
		if (b.Background is SolidColorBrush brush)
		{
			EaseColor(brush, LitFill(look, on), seconds);
		}
		if (b.Tag is SolidColorBrush brush2)
		{
			EaseColor(brush2, LitInk(look, on), seconds);
		}
	}

	public static void EaseColor(SolidColorBrush brush, Color to, double seconds)
	{
		ColorEase e = colorEases.GetOrCreateValue(brush);
		if ((e.Running == null) ? (brush.Color == to) : (e.To == to))
		{
			return;
		}
		Color color = brush.Color;
		e.Running?.Stop();
		e.Running = null;
		e.To = to;
		if (seconds <= 0.0)
		{
			brush.Color = to;
			return;
		}
		brush.Color = color;
		ColorAnimationUsingKeyFrames colorAnimationUsingKeyFrames = new ColorAnimationUsingKeyFrames
		{
			EnableDependentAnimation = true
		};
		colorAnimationUsingKeyFrames.KeyFrames.Add(new SplineColorKeyFrame
		{
			KeyTime = TimeSpan.FromSeconds(seconds),
			Value = to,
			KeySpline = new KeySpline
			{
				ControlPoint1 = new Point(0.42, 0.0),
				ControlPoint2 = new Point(0.58, 1.0)
			}
		});
		Storyboard.SetTarget(colorAnimationUsingKeyFrames, brush);
		Storyboard.SetTargetProperty(colorAnimationUsingKeyFrames, "Color");
		Storyboard sb = new Storyboard();
		sb.Children.Add(colorAnimationUsingKeyFrames);
		sb.Completed += delegate
		{
			if (!(e.Running != sb))
			{
				brush.Color = to;
				sb.Stop();
				e.Running = null;
			}
		};
		e.Running = sb;
		sb.Begin();
	}

	public static T Tap<T>(T e, Action action) where T : FrameworkElement
	{
		if (e is Panel panel && panel.Background == null)
		{
			panel.Background = new SolidColorBrush(Colors.Transparent);
		}
		if (e is Border border && border.Background == null)
		{
			border.Background = new SolidColorBrush(Colors.Transparent);
		}
		bool down = false;
		e.PointerPressed += delegate(object _, PointerRoutedEventArgs a)
		{
			down = true;
			e.Opacity = 0.7;
			e.CapturePointer(a.Pointer);
			a.Handled = true;
		};
		e.PointerReleased += delegate(object _, PointerRoutedEventArgs a)
		{
			int num;
			if (down)
			{
				Point position = a.GetCurrentPoint(e).Position;
				if (position.X >= 0.0 && position.Y >= 0.0 && position.X <= e.ActualWidth)
				{
					num = ((position.Y <= e.ActualHeight) ? 1 : 0);
					goto IL_007b;
				}
			}
			num = 0;
			goto IL_007b;
			IL_007b:
			down = false;
			e.Opacity = 1.0;
			e.ReleasePointerCaptures();
			a.Handled = true;
			if (num != 0)
			{
				action();
			}
		};
		e.PointerCaptureLost += delegate
		{
			down = false;
			e.Opacity = 1.0;
		};
		return e;
	}

	public static Grid PressGrow(FrameworkElement content, double glow, Color ink, Action action)
	{
		Ellipse light = new Ellipse
		{
			Width = glow,
			Height = glow,
			Fill = Look.Brush(Color.FromArgb((byte)Math.Round(0.13 * (double)(int)ink.A), ink.R, ink.G, ink.B)),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		Canvas.SetLeft(light, (0.0 - glow) / 2.0);
		Canvas.SetTop(light, (0.0 - glow) / 2.0);
		Canvas item = new Canvas
		{
			Width = 0.0,
			Height = 0.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false,
			Children = { (UIElement)light }
		};
		ScaleTransform grow = new ScaleTransform
		{
			ScaleX = 1.0,
			ScaleY = 1.0
		};
		Grid g = new Grid
		{
			Background = new SolidColorBrush(Colors.Transparent),
			RenderTransform = grow,
			RenderTransformOrigin = new Point(0.5, 0.5),
			Children = 
			{
				(UIElement)item,
				(UIElement)content
			}
		};
		Storyboard running = null;
		bool down = false;
		g.PointerPressed += delegate(object _, PointerRoutedEventArgs a)
		{
			down = true;
			g.CapturePointer(a.Pointer);
			To(1.14, lit: true);
			a.Handled = true;
		};
		g.PointerReleased += delegate(object _, PointerRoutedEventArgs a)
		{
			int num;
			if (down)
			{
				Point position = a.GetCurrentPoint(g).Position;
				if (position.X >= 0.0 && position.Y >= 0.0 && position.X <= g.ActualWidth)
				{
					num = ((position.Y <= g.ActualHeight) ? 1 : 0);
					goto IL_006c;
				}
			}
			num = 0;
			goto IL_006c;
			IL_006c:
			down = false;
			g.ReleasePointerCaptures();
			To(1.0, lit: false);
			a.Handled = true;
			if (num != 0)
			{
				action();
			}
		};
		g.PointerCaptureLost += delegate
		{
			if (down)
			{
				down = false;
				To(1.0, lit: false);
			}
		};
		return g;
		void To(double scale, bool lit)
		{
			running?.Stop();
			light.Opacity = (lit ? 1 : 0);
			double y = grow.ScaleX - scale;
			double num = Math.Min(PressSpring.SettleTime(y, 0.0), 0.8);
			Storyboard storyboard = new Storyboard();
			string[] array = new string[2] { "ScaleX", "ScaleY" };
			foreach (string path in array)
			{
				DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames();
				for (double num2 = 0.0; num2 <= num; num2 += 1.0 / 60.0)
				{
					doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
					{
						KeyTime = TimeSpan.FromSeconds(num2),
						Value = scale + PressSpring.At(num2, y, 0.0).Offset
					});
				}
				doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
				{
					KeyTime = TimeSpan.FromSeconds(num + 1.0 / 60.0),
					Value = scale
				});
				Storyboard.SetTarget(doubleAnimationUsingKeyFrames, grow);
				Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, path);
				storyboard.Children.Add(doubleAnimationUsingKeyFrames);
			}
			running = storyboard;
			storyboard.Begin();
		}
	}

	public static void Bounce(ScaleTransform grow, double delay = 0.0)
	{
		Storyboard storyboard = new Storyboard
		{
			BeginTime = TimeSpan.FromSeconds(delay)
		};
		string[] array = new string[2] { "ScaleX", "ScaleY" };
		foreach (string path in array)
		{
			DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames();
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new EasingDoubleKeyFrame
			{
				KeyTime = TimeSpan.Zero,
				Value = 1.0
			});
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new EasingDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(0.12),
				Value = 1.2,
				EasingFunction = new QuadraticEase
				{
					EasingMode = EasingMode.EaseOut
				}
			});
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new EasingDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(0.32),
				Value = 1.0,
				EasingFunction = new BackEase
				{
					EasingMode = EasingMode.EaseOut,
					Amplitude = 0.4
				}
			});
			Storyboard.SetTarget(doubleAnimationUsingKeyFrames, grow);
			Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, path);
			storyboard.Children.Add(doubleAnimationUsingKeyFrames);
		}
		storyboard.Begin();
	}

	public static void Fade(UIElement e, double to, double seconds = 0.18)
	{
		DoubleAnimation doubleAnimation = new DoubleAnimation
		{
			To = to,
			Duration = TimeSpan.FromSeconds(seconds),
			EasingFunction = new QuadraticEase
			{
				EasingMode = EasingMode.EaseOut
			}
		};
		Storyboard.SetTarget(doubleAnimation, e);
		Storyboard.SetTargetProperty(doubleAnimation, "Opacity");
		Storyboard storyboard = new Storyboard();
		storyboard.Children.Add(doubleAnimation);
		storyboard.Begin();
	}

	public static Grid Spinner(bool dark = false)
	{
		Grid grid = new Grid
		{
			Width = 16.0,
			Height = 16.0,
			VerticalAlignment = VerticalAlignment.Center,
			RenderTransformOrigin = new Point(0.5, 0.5)
		};
		for (int i = 0; i < 8; i++)
		{
			grid.Children.Add(new Rectangle
			{
				Width = 2.0,
				Height = 4.5,
				RadiusX = 1.0,
				RadiusY = 1.0,
				Fill = Look.Brush(dark ? Look.Black(0.2 + 0.6 * (double)i / 7.0) : Look.White(0.2 + 0.6 * (double)i / 7.0)),
				VerticalAlignment = VerticalAlignment.Top,
				HorizontalAlignment = HorizontalAlignment.Center,
				RenderTransformOrigin = new Point(0.5, 1.7777777777777777),
				RenderTransform = new RotateTransform
				{
					Angle = 45 * i
				}
			});
		}
		RotateTransform target = (RotateTransform)(grid.RenderTransform = new RotateTransform());
		DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames
		{
			RepeatBehavior = RepeatBehavior.Forever
		};
		for (int j = 0; j <= 8; j++)
		{
			doubleAnimationUsingKeyFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(0.1 * (double)j),
				Value = 45 * j
			});
		}
		Storyboard.SetTarget(doubleAnimationUsingKeyFrames, target);
		Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, "Angle");
		Storyboard board = new Storyboard();
		board.Children.Add(doubleAnimationUsingKeyFrames);
		grid.Loaded += delegate
		{
			board.Begin();
		};
		grid.Unloaded += delegate
		{
			board.Stop();
		};
		return grid;
	}
}
