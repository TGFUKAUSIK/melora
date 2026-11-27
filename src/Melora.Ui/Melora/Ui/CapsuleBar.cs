using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Melora.Ui.Mini;
using WinRT;

namespace Melora.Ui;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
internal sealed class CapsuleBar : Grid, ISlide
{
	private readonly Border track;

	private readonly Border fill;

	public double Value { get; private set; }

	public bool Dragging { get; private set; }

	public event Action<double>? Changed;

	public CapsuleBar(Look look, double value)
	{
		base.Height = 16.0;
		base.Background = new SolidColorBrush(Colors.Transparent);
		track = new Border
		{
			Height = 4.0,
			CornerRadius = new CornerRadius(3.0),
			Background = look.PrimaryBrush(0.25),
			VerticalAlignment = VerticalAlignment.Center
		};
		fill = new Border
		{
			Height = 4.0,
			CornerRadius = new CornerRadius(3.0),
			Background = look.PrimaryBrush(0.9),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center
		};
		base.Children.Add(track);
		base.Children.Add(fill);
		Set(value);
		base.SizeChanged += delegate
		{
			Set(Value);
		};
		base.PointerPressed += delegate(object _, PointerRoutedEventArgs e)
		{
			Dragging = true;
			Thick(held: true);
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
			Let();
			ReleasePointerCaptures();
			e.Handled = true;
		};
		base.PointerCaptureLost += delegate
		{
			Let();
		};
	}

	private void Let()
	{
		if (Dragging)
		{
			Dragging = false;
			Thick(held: false);
		}
	}

	private void Thick(bool held)
	{
		Border[] array = new Border[2] { track, fill };
		foreach (Border target in array)
		{
			DoubleAnimation doubleAnimation = new DoubleAnimation
			{
				To = (held ? 6 : 4),
				Duration = TimeSpan.FromSeconds(0.15),
				EnableDependentAnimation = true,
				EasingFunction = new QuadraticEase
				{
					EasingMode = EasingMode.EaseOut
				}
			};
			Storyboard.SetTarget(doubleAnimation, target);
			Storyboard.SetTargetProperty(doubleAnimation, "Height");
			Storyboard storyboard = new Storyboard();
			storyboard.Children.Add(doubleAnimation);
			storyboard.Begin();
		}
	}

	private void Drag(double x)
	{
		if (!(base.ActualWidth <= 0.0))
		{
			double num = Math.Clamp(x / base.ActualWidth, 0.0, 1.0);
			if (!(Math.Abs(num - Value) < 0.001))
			{
				Set(num);
				this.Changed?.Invoke(num);
			}
		}
	}

	internal void Raise(double v)
	{
		this.Changed?.Invoke(v);
	}

	public void Set(double v)
	{
		Value = v;
		fill.Width = Math.Max(fill.Height, base.ActualWidth * v);
	}
}
