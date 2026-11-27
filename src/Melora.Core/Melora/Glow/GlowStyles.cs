namespace Melora.Glow;

public static class GlowStyles
{
	public static readonly GlowStyle[] All = new GlowStyle[4]
	{
		GlowStyle.Rim,
		GlowStyle.Edges,
		GlowStyle.Corners,
		GlowStyle.Sides
	};

	public static string Raw(GlowStyle s)
	{
		return s switch
		{
			GlowStyle.Edges => "edges", 
			GlowStyle.Corners => "corners", 
			GlowStyle.Sides => "sides", 
			_ => "rim", 
		};
	}

	public static GlowStyle Parse(string? raw)
	{
		switch (raw)
		{
		case "edges":
		case "stage":
			return GlowStyle.Edges;
		case "corners":
			return GlowStyle.Corners;
		case "sides":
			return GlowStyle.Sides;
		default:
			return GlowStyle.Rim;
		}
	}

	public static GlowMotion ParseMotion(string? raw)
	{
		if (!(raw == "steady"))
		{
			return GlowMotion.Music;
		}
		return GlowMotion.Steady;
	}
}
