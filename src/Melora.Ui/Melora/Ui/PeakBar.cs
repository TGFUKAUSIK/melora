using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Melora.Ui.Mini;
using WinRT;
using Windows.Foundation;
using Windows.UI;

namespace Melora.Ui;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
internal sealed class PeakBar : Grid
{
	private readonly ScaleTransform scale = new ScaleTransform
	{
		ScaleX = 0.0
	};

	private double shown;

	public string Key { get; init; } = "";

	public double Volume { get; set; } = 1.0;

	public bool Muted { get; set; }

	public PeakBar(Look look, bool compact)
	{
		base.Height = (compact ? 2.0 : 2.5);
		base.Margin = (compact ? new Thickness(0.0, 0.0, 0.0, 0.0) : new Thickness(7.5, 1.0, 7.5, 0.0));
		base.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(1.25),
			Background = look.PrimaryBrush(compact ? 0.08 : 0.07)
		});
		base.Children.Add(new Border
		{
			CornerRadius = new CornerRadius(1.25),
			Background = (compact ? look.PrimaryBrush(0.55) : Look.Brush(Color.FromArgb(150, look.Accent.R, look.Accent.G, look.Accent.B))),
			RenderTransform = scale,
			RenderTransformOrigin = new Point(0.0, 0.5)
		});
	}

	public void Take(double peak, bool at = false)
	{
		double num = (Muted ? 0.0 : (Math.Clamp(peak, 0.0, 1.0) * Math.Clamp(Volume, 0.0, 1.0)));
		shown = ((at || num >= shown) ? num : Math.Max(num, shown - 0.1));
		scale.ScaleX = shown;
	}
}
