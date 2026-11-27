using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Melora.Animation;
using Windows.Foundation;
using Windows.UI;

namespace Melora.Ui.Mini;

internal sealed class PlayerButton
{
	private readonly Grid frame;

	private readonly double size;

	private readonly Brush ink;

	private List<Grid> layers;

	private const double Stagger = 0.06;

	private const double OutTime = 0.16;

	private const double InDelay = 0.08;

	private static readonly Spring GrowSpring = new Spring(0.32, 0.62);

	private readonly Border hover;

	private const double HoverEase = 0.14;

	public string Symbol { get; private set; }

	public FrameworkElement View { get; }

	public PlayerButton(Look look, string sf, double size, Action action)
	{
		PlayerButton playerButton = this;
		this.size = size;
		ink = look.Label;
		Symbol = sf;
		frame = new Grid
		{
			Width = size + 18.0,
			Height = 28.0
		};
		Color color = (look.Dark ? Look.White(1.0) : Look.Black(0.85));
		double num = Math.Max(size + 18.0, 28.0) + 6.0;
		hover = new Border
		{
			Width = num,
			Height = num,
			CornerRadius = new CornerRadius(num * 0.3),
			Background = Look.Brush(Color.FromArgb((byte)Math.Round(0.1 * (double)(int)color.A), color.R, color.G, color.B)),
			Opacity = 0.0,
			IsHitTestVisible = false
		};
		Canvas.SetLeft(hover, (0.0 - num) / 2.0);
		Canvas.SetTop(hover, (0.0 - num) / 2.0);
		frame.Children.Add(new Canvas
		{
			Width = 0.0,
			Height = 0.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false,
			Children = { (UIElement)hover }
		});
		layers = Layers(sf);
		View = Kit.PressGrow(frame, num, color, delegate
		{
			if (Skips(playerButton.Symbol))
			{
				playerButton.Bounce();
			}
			action();
		});
		View.PointerEntered += delegate
		{
			Kit.Fade(playerButton.hover, 1.0, 0.14);
		};
		View.PointerExited += delegate
		{
			Kit.Fade(playerButton.hover, 0.0, 0.14);
		};
		View.PointerCanceled += delegate
		{
			Kit.Fade(playerButton.hover, 0.0, 0.14);
		};
	}

	public void Unhover()
	{
		Kit.Fade(hover, 0.0, 0.0);
	}

	private static bool Skips(string sf)
	{
		if (!sf.StartsWith("forward", StringComparison.Ordinal))
		{
			return sf.StartsWith("backward", StringComparison.Ordinal);
		}
		return true;
	}

	private static bool TwoLayers(string sf)
	{
		switch (sf)
		{
		case "forward.fill":
		case "backward.fill":
		case "pause.fill":
			return true;
		default:
			return false;
		}
	}

	private List<Grid> Layers(string sf)
	{
		List<Grid> list = new List<Grid>();
		int num = ((!TwoLayers(sf)) ? 1 : 2);
		for (int i = 0; i < num; i++)
		{
			Grid layer = new Grid
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				RenderTransform = new ScaleTransform(),
				RenderTransformOrigin = new Point((num == 1) ? 0.5 : ((i == 0) ? 0.25 : 0.75), 0.5)
			};
			layer.Children.Add(Kit.Icon(sf, size, ink));
			bool left;
			if (num == 2)
			{
				left = i == 0;
				Cut(size * 1.15, size * 1.15);
				layer.SizeChanged += delegate(object _, SizeChangedEventArgs e)
				{
					Cut(e.NewSize.Width, e.NewSize.Height);
				};
			}
			frame.Children.Add(layer);
			list.Add(layer);
			void Cut(double w, double h)
			{
				layer.Clip = new RectangleGeometry
				{
					Rect = (left ? new Rect(0.0 - w, 0.0 - h, 1.5 * w, 3.0 * h) : new Rect(w / 2.0, 0.0 - h, 1.5 * w, 3.0 * h))
				};
			}
		}
		if (sf == "backward.fill")
		{
			list.Reverse();
		}
		return list;
	}

	public void Show(string sf)
	{
		if (sf == Symbol)
		{
			return;
		}
		Symbol = sf;
		List<Grid> list = layers;
		layers = Layers(sf);
		for (int i = 0; i < list.Count; i++)
		{
			Grid layer = list[i];
			Run(layer, (double)i * 0.06, 0.16, (double t) => 1.0 - 0.7 * t * t, (double t) => 1.0 - t).Completed += delegate
			{
				frame.Children.Remove(layer);
			};
		}
		for (int num = 0; num < layers.Count; num++)
		{
			double settle = Math.Min(GrowSpring.SettleTime(-0.7, 0.0), 0.6);
			Run(layers[num], 0.08 + (double)num * 0.06, settle, (double t) => (!(t >= 1.0)) ? (1.0 + GrowSpring.At(t * settle, -0.7, 0.0).Offset) : 1.0, (double t) => Math.Min(1.0, t * settle / 0.12));
		}
	}

	public void Bounce()
	{
		for (int i = 0; i < layers.Count; i++)
		{
			Kit.Bounce((ScaleTransform)layers[i].RenderTransform, (double)i * 0.1);
		}
	}

	private static Storyboard Run(Grid layer, double delay, double seconds, Func<double, double> scale, Func<double, double> opacity)
	{
		ScaleTransform obj = (ScaleTransform)layer.RenderTransform;
		Storyboard sb = new Storyboard();
		Frames(obj, "ScaleX", scale);
		Frames(obj, "ScaleY", scale);
		Frames(layer, "Opacity", opacity);
		double scaleX = (obj.ScaleY = scale(1.0));
		obj.ScaleX = scaleX;
		layer.Opacity = opacity(1.0);
		sb.Begin();
		return sb;
		DoubleAnimationUsingKeyFrames Frames(DependencyObject target, string property, Func<double, double> at)
		{
			DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames
			{
				KeyFrames = { (DoubleKeyFrame)new DiscreteDoubleKeyFrame
				{
					KeyTime = TimeSpan.Zero,
					Value = at(0.0)
				} }
			};
			int num2 = Math.Max(2, (int)Math.Ceiling(seconds * 60.0));
			for (int i = 0; i <= num2; i++)
			{
				doubleAnimationUsingKeyFrames.KeyFrames.Add(new LinearDoubleKeyFrame
				{
					KeyTime = TimeSpan.FromSeconds(delay + seconds * (double)i / (double)num2),
					Value = at((double)i / (double)num2)
				});
			}
			Storyboard.SetTarget(doubleAnimationUsingKeyFrames, target);
			Storyboard.SetTargetProperty(doubleAnimationUsingKeyFrames, property);
			sb.Children.Add(doubleAnimationUsingKeyFrames);
			return doubleAnimationUsingKeyFrames;
		}
	}
}
