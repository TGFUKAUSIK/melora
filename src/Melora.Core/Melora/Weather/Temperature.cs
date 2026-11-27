using System;
using System.Globalization;

namespace Melora.Weather;

public static class Temperature
{
	public static bool Fahrenheit { get; set; } = !SafeMetric();

	private static bool SafeMetric()
	{
		try
		{
			return RegionInfo.CurrentRegion.IsMetric;
		}
		catch (ArgumentException)
		{
			return true;
		}
	}

	public static string Text(double celsius)
	{
		return $"{(int)Math.Round(Fahrenheit ? (celsius * 9.0 / 5.0 + 32.0) : celsius, MidpointRounding.AwayFromZero)}°";
	}
}
