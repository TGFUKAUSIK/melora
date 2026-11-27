namespace Melora.Weather;

public static class WeatherSymbol
{
	public static string Of(string code)
	{
		bool flag = code.EndsWith("_night") || code.EndsWith("_polartwilight");
		string text = code.Split('_')[0];
		if (text.Contains("thunder"))
		{
			return "cloud.bolt.rain.fill";
		}
		if (text.Contains("sleet"))
		{
			return "cloud.sleet.fill";
		}
		if (text.Contains("snow"))
		{
			if (!text.Contains("showers"))
			{
				return "cloud.snow.fill";
			}
			if (!flag)
			{
				return "cloud.sun.rain.fill";
			}
			return "cloud.moon.rain.fill";
		}
		if (text.Contains("showers"))
		{
			if (!flag)
			{
				return "cloud.sun.rain.fill";
			}
			return "cloud.moon.rain.fill";
		}
		if (text.Contains("heavyrain"))
		{
			return "cloud.heavyrain.fill";
		}
		if (text.Contains("rain"))
		{
			if (!text.StartsWith("light"))
			{
				return "cloud.rain.fill";
			}
			return "cloud.drizzle.fill";
		}
		return text switch
		{
			"clearsky" => flag ? "moon.stars.fill" : "sun.max.fill", 
			"fair" => flag ? "moon.fill" : "sun.min.fill", 
			"partlycloudy" => flag ? "cloud.moon.fill" : "cloud.sun.fill", 
			"fog" => "cloud.fog.fill", 
			_ => "cloud.fill", 
		};
	}

	public static bool Sunny(string sf)
	{
		if (sf == "sun.max.fill" || sf == "sun.min.fill")
		{
			return true;
		}
		return false;
	}
}
