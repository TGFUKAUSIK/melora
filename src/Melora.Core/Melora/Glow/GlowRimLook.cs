using Melora.Desktop;

namespace Melora.Glow;

public readonly record struct GlowRimLook(Rgb Primary, Rgb Secondary, double Stroke, double Reach, double Power, double Phase, double Arc, double Time, double Corner, double NotchWidth, double NotchHeight)
{
	public double NotchRound { get; init; } = 9.0;

	public double NotchJoin { get; init; } = 11.700000000000001;

	public GlowRimLook Dipping(in GlowNotch notch)
	{
		return this with
		{
			NotchWidth = notch.Width,
			NotchHeight = notch.Height,
			NotchRound = notch.Round,
			NotchJoin = notch.Join
		};
	}
}
