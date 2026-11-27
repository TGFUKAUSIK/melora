using System;
using System.Linq;

namespace Melora.Weather;

public sealed record ForecastHour(DateTimeOffset Time, double Temp, string Symbol, double Rain)
{
	public bool Wet
	{
		get
		{
			if (!(Rain >= 0.1))
			{
				return new string[4] { "rain", "snow", "sleet", "drizzle" }.Any(Symbol.Contains);
			}
			return true;
		}
	}
}
