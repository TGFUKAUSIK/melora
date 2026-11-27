using System;
using System.Linq;

namespace Melora.Weather;

public static class Precipitation
{
	public const double Light = 0.45;

	public const double Plain = 0.7;

	public const double Heavy = 1.0;

	public static readonly TimeSpan Stale = TimeSpan.FromHours(2);

	public static Precip Of(string? symbol)
	{
		if (string.IsNullOrWhiteSpace(symbol))
		{
			return Precip.Dry;
		}
		string text = symbol.Trim().ToLowerInvariant().Split('_')[0];
		bool flag = text.Contains("snow");
		bool num = text.Contains("sleet");
		bool flag2 = text.Contains("rain") || text.Contains("drizzle");
		PrecipKind precipKind = ((num || (flag && flag2)) ? PrecipKind.Sleet : (flag ? PrecipKind.Snow : (flag2 ? PrecipKind.Rain : PrecipKind.None)));
		bool flag3 = text.Contains("thunder");
		if (precipKind == PrecipKind.None && flag3)
		{
			precipKind = PrecipKind.Rain;
		}
		if (precipKind == PrecipKind.None)
		{
			return Precip.Dry;
		}
		double intensity = ((text.StartsWith("light", StringComparison.Ordinal) || text.Contains("drizzle")) ? 0.45 : (text.StartsWith("heavy", StringComparison.Ordinal) ? 1.0 : 0.7));
		return new Precip(precipKind, intensity, flag3);
	}

	public static Precip Now(Forecast? forecast, DateTimeOffset now)
	{
		ForecastHour forecastHour = forecast?.Now(now);
		if ((object)forecastHour == null || !(now - forecastHour.Time < Stale))
		{
			return Precip.Dry;
		}
		return Of(forecastHour.Symbol);
	}

	public static DateTimeOffset? NextLook(Forecast? forecast, DateTimeOffset now)
	{
		if (forecast == null)
		{
			return null;
		}
		DateTimeOffset? dateTimeOffset = forecast.Hours.FirstOrDefault((ForecastHour h) => h.Time > now)?.Time;
		ForecastHour forecastHour = forecast.Now(now);
		if ((object)forecastHour != null && forecastHour.Time <= now && forecastHour.Time + Stale > now)
		{
			if (dateTimeOffset.HasValue)
			{
				DateTimeOffset value = forecastHour.Time + Stale;
				DateTimeOffset? dateTimeOffset2 = dateTimeOffset;
				if (!(value < dateTimeOffset2))
				{
					goto IL_00e4;
				}
			}
			dateTimeOffset = forecastHour.Time + Stale;
		}
		goto IL_00e4;
		IL_00e4:
		return dateTimeOffset;
	}
}
