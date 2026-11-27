using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;
using WinRT;
using Windows.UI;

namespace Melora.Ui.Mini;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
public sealed class MacSwitch : Grid
{
	private readonly Look look;

	private readonly Border track;

	private readonly Rectangle knob;

	private readonly TranslateTransform shift = new TranslateTransform();

	private readonly double travel;

	public bool IsOn { get; private set; }

	public event Action<bool>? Toggled;

	public MacSwitch(Look look, bool on, bool mini = false)
	{
		this.look = look;
		double num = (mini ? 36 : 44);
		double num2 = (mini ? 16 : 20);
		double num3 = (mini ? 21.5 : 26.0);
		double num4 = (mini ? 13.5 : 16.5);
		double num5 = (num2 - num4) / 2.0;
		travel = num - num3 - 2.0 * num5;
		base.Width = num;
		base.Height = num2;
		track = new Border
		{
			CornerRadius = new CornerRadius(num2 / 2.0),
			BorderThickness = new Thickness(0.5)
		};
		knob = new Rectangle
		{
			Width = num3,
			Height = num4,
			RadiusX = num4 / 2.0,
			RadiusY = num4 / 2.0,
			Fill = new SolidColorBrush(Colors.White),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(num5, 0.0, 0.0, 0.0),
			RenderTransform = shift,
			Stroke = Look.Brush(Look.Black(0.12)),
			StrokeThickness = 0.5
		};
		base.Children.Add(track);
		base.Children.Add(knob);
		Set(on, animate: false);
		Kit.Tap(this, delegate
		{
			Set(!IsOn, animate: true);
			this.Toggled?.Invoke(IsOn);
		});
	}

	public void Set(bool on, bool animate)
	{
		bool flag = on != IsOn;
		IsOn = on;
		Color color = (on ? look.Accent : (look.Dark ? Look.White(0.17) : Look.Black(0.09)));
		track.BorderBrush = Look.Brush(on ? Colors.Transparent : (look.Dark ? Look.White(0.08) : Look.Black(0.08)));
		double num = (on ? travel : 0.0);
		if (!animate || !flag)
		{
			track.Background = Look.Brush(color);
			shift.X = num;
			return;
		}
		SolidColorBrush solidColorBrush = (track.Background as SolidColorBrush) ?? Look.Brush(color);
		track.Background = solidColorBrush;
		CubicEase easingFunction = new CubicEase
		{
			EasingMode = EasingMode.EaseInOut
		};
		DoubleAnimation doubleAnimation = new DoubleAnimation
		{
			To = num,
			Duration = TimeSpan.FromSeconds(0.15),
			EasingFunction = easingFunction
		};
		Storyboard.SetTarget(doubleAnimation, shift);
		Storyboard.SetTargetProperty(doubleAnimation, "X");
		ColorAnimation colorAnimation = new ColorAnimation
		{
			To = color,
			Duration = TimeSpan.FromSeconds(0.15),
			EasingFunction = easingFunction
		};
		Storyboard.SetTarget(colorAnimation, solidColorBrush);
		Storyboard.SetTargetProperty(colorAnimation, "Color");
		Storyboard storyboard = new Storyboard();
		storyboard.Children.Add(doubleAnimation);
		storyboard.Children.Add(colorAnimation);
		storyboard.Begin();
	}
}
