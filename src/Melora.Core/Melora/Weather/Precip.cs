using System.Runtime.CompilerServices;

namespace Melora.Weather;

public sealed record Precip(PrecipKind Kind, double Intensity, bool Thunder)
{
	public bool Falling
	{
		get
		{
			if (Kind != PrecipKind.None)
			{
				return Intensity > 0.0;
			}
			return false;
		}
	}

	public static readonly Precip Dry = new Precip(PrecipKind.None, 0.0, Thunder: false);

	[CompilerGenerated]
	private Precip(Precip original)
	{
		Kind = original.Kind;
		Intensity = original.Intensity;
		Thunder = original.Thunder;
	}
}
