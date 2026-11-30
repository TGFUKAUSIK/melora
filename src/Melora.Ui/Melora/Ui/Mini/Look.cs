using System;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Melora.Ui.Mini;

public sealed class Look(bool dark)
{
	public static readonly Color Blue = Rgba(0.24, 0.52, 1.0);

	public static readonly Color Pink = Rgba(1.0, 0.3, 0.55);

	public static readonly Color Orange = Rgba(1.0, 0.58, 0.12);

	public static readonly Color Teal = Rgba(0.1, 0.74, 0.74);

	public static readonly Color Sky = Rgba(0.25, 0.62, 1.0);

	public static readonly Color Green = Rgba(0.2, 0.78, 0.4);

	public static readonly Color Violet = Rgba(0.62, 0.4, 1.0);

	public static readonly Color Red = Rgba(1.0, 0.42, 0.25);

	public static readonly Color MeloraViolet = Rgba(0.47, 0.31, 0.98);

	public static readonly Color MeloraPink = Rgba(0.92, 0.34, 0.77);

	public bool Dark { get; } = dark;

	public SolidColorBrush Label => Brush(Dark ? White(1.0) : Black(0.85));

	public SolidColorBrush Secondary => Brush(Dark ? White(0.55) : Black(0.5));

	public SolidColorBrush Tertiary => Brush(Dark ? White(0.25) : Black(0.26));

	public Color Accent
	{
		get
		{
			if (!Dark)
			{
				return Rgba(0.35, 0.17, 0.82);
			}
			return Rgba(0.62, 0.46, 1.0);
		}
	}

	public Color AccentTint(double alpha)
	{
		Color c = Accent;
		return Color.FromArgb((byte)Math.Round(Math.Clamp(alpha, 0.0, 1.0) * 255.0), c.R, c.G, c.B);
	}

	public static Color Rgba(double r, double g, double b, double a = 1.0)
	{
		return Color.FromArgb((byte)Math.Round(a * 255.0), (byte)Math.Round(r * 255.0), (byte)Math.Round(g * 255.0), (byte)Math.Round(b * 255.0));
	}

	public static Color White(double a)
	{
		return Rgba(1.0, 1.0, 1.0, a);
	}

	public static Color Black(double a)
	{
		return Rgba(0.0, 0.0, 0.0, a);
	}

	public static Color Gray(double w, double a = 1.0)
	{
		return Rgba(w, w, w, a);
	}

	public static SolidColorBrush Brush(Color c)
	{
		return new SolidColorBrush(c);
	}

	public Color Primary(double a)
	{
		if (!Dark)
		{
			return Black(a);
		}
		return White(a);
	}

	public SolidColorBrush PrimaryBrush(double a)
	{
		return Brush(Primary(a));
	}
}
