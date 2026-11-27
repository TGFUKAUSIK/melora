using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using WinRT;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class MacSlider : Grid, ISlide
{
	private readonly Rectangle fill;

	private readonly Ellipse knob;

	private readonly TranslateTransform at = new TranslateTransform();

	private const double Knob = 15.0;

	public double Value { get; private set; }

	public bool Dragging { get; private set; }

	private double Span => Math.Max(0.0, (double.IsNaN(base.Width) ? base.ActualWidth : base.Width) - 15.0);

	public event Action<double>? Changed;

	public MacSlider(Look look, double width, double value)
	{
		if (!double.IsNaN(width))
		{
			base.Width = width;
		}
		base.Height = 18.0;
		base.Background = new SolidColorBrush(Colors.Transparent);
		base.Children.Add(new Rectangle
		{
			Height = 4.0,
			RadiusX = 2.0,
			RadiusY = 2.0,
			Fill = look.PrimaryBrush(look.Dark ? 0.16 : 0.1),
			VerticalAlignment = VerticalAlignment.Center
		});
		fill = new Rectangle
		{
			Height = 4.0,
			RadiusX = 2.0,
			RadiusY = 2.0,
			Fill = Look.Brush(look.Accent),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center
		};
		base.Children.Add(fill);
		knob = new Ellipse
		{
			Width = 15.0,
			Height = 15.0,
			Fill = new SolidColorBrush(Colors.White),
			Stroke = Look.Brush(Look.Black(0.12)),
			StrokeThickness = 0.5,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			RenderTransform = at
		};
		base.Children.Add(knob);
		Set(value);
		base.SizeChanged += delegate
		{
			Set(Value);
		};
		base.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			Dragging = true;
			CapturePointer(e.Pointer);
			Drag(e.GetCurrentPoint(this).Position.X);
			e.Handled = true;
		};
		base.PointerMoved += delegate(object _, PointerRoutedEventArgs e)
		{
			if (Dragging)
			{
				Drag(e.GetCurrentPoint(this).Position.X);
			}
		};
		base.PointerReleased += delegate(object _, PointerRoutedEventArgs e)
		{
			Dragging = false;
			ReleasePointerCaptures();
			e.Handled = true;
		};
		base.PointerCaptureLost += delegate
		{
			Dragging = false;
		};
	}

	private void Drag(double x)
	{
		if (!(Span <= 0.0))
		{
			double num = Math.Clamp((x - 7.5) / Span, 0.0, 1.0);
			if (!(Math.Abs(num - Value) < 0.001))
			{
				Set(num);
				this.Changed?.Invoke(num);
			}
		}
	}

	public void Set(double v)
	{
		Value = v;
		double num = v * Span;
		at.X = num;
		fill.Width = num + 7.5;
	}
}
