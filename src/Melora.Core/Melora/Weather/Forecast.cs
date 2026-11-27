using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace Melora.Weather;

public sealed record Forecast(string? Place, DateTimeOffset Fetched, IReadOnlyList<ForecastHour> Hours)
{
	public ForecastHour? Now(DateTimeOffset date)
	{
		return Hours.LastOrDefault((ForecastHour h) => h.Time <= date) ?? Hours.FirstOrDefault();
	}

	public IReadOnlyList<ForecastHour> Upcoming(int count, DateTimeOffset from)
	{
		return Hours.Where((ForecastHour h) => h.Time > from).Take(count).ToList();
	}

	public (double High, double Low)? Range(DateTimeOffset from)
	{
		List<double> list = (from h in Hours
			where h.Time >= @from.AddHours(-1.0) && h.Time < @from.AddDays(1.0)
			select h.Temp).ToList();
		if (list.Count != 0)
		{
			return (list.Max(), list.Min());
		}
		return null;
	}

	public string Summary(DateTimeOffset date, bool hour24)
	{
		ForecastHour forecastHour = Now(date);
		if ((object)forecastHour == null)
		{
			return "";
		}
		List<ForecastHour> source = Hours.Where((ForecastHour h) => h.Time > date && h.Time < date.AddHours(12.0)).ToList();
		if (forecastHour.Wet)
		{
			string text = Kind(forecastHour.Symbol);
			ForecastHour forecastHour2 = source.FirstOrDefault((ForecastHour h) => !h.Wet);
			if ((object)forecastHour2 == null)
			{
				return text + " for hours";
			}
			return text + " until " + Clock(forecastHour2.Time, hour24);
		}
		ForecastHour forecastHour3 = source.FirstOrDefault((ForecastHour h) => h.Wet);
		if ((object)forecastHour3 == null)
		{
			return "No rain soon";
		}
		return Kind(forecastHour3.Symbol) + " at " + Clock(forecastHour3.Time, hour24);
	}

	private static string Kind(string symbol)
	{
		if (!symbol.Contains("snow"))
		{
			if (!symbol.Contains("sleet"))
			{
				if (!symbol.Contains("thunder"))
				{
					if (!symbol.Contains("showers"))
					{
						return "Rain";
					}
					return "Showers";
				}
				return "Storms";
			}
			return "Sleet";
		}
		return "Snow";
	}

	public static string Clock(DateTimeOffset t, bool hour24)
	{
		if (!hour24)
		{
			return t.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture);
		}
		return t.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
	}

	public static string Hour(DateTimeOffset t, bool hour24)
	{
		if (!hour24)
		{
			return t.ToLocalTime().ToString("h tt", CultureInfo.InvariantCulture);
		}
		return t.ToLocalTime().ToString("HH", CultureInfo.InvariantCulture);
	}

	public static Forecast Demo(DateTimeOffset now)
	{
		DateTimeOffset start = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, now.Offset);
		List<ForecastHour> hours = new(double, string)[12]
		{
			(14.0, "partlycloudy_day"),
			(15.0, "partlycloudy_day"),
			(15.0, "cloudy"),
			(13.0, "lightrain"),
			(12.0, "rain"),
			(12.0, "rain"),
			(12.0, "cloudy"),
			(11.0, "fair_day"),
			(10.0, "clearsky_night"),
			(9.0, "clearsky_night"),
			(8.0, "clearsky_night"),
			(8.0, "partlycloudy_night")
		}.Select(((double t, string s) s, int i) => new ForecastHour(start.AddHours(i), s.t, s.s, s.s.Contains("rain") ? 0.8 : 0.0)).ToList();
		return new Forecast("Berlin", now, hours);
	}

	public static Forecast? Parse(string json, string? place, DateTimeOffset fetched)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			List<ForecastHour> list = new List<ForecastHour>();
			foreach (JsonElement item in jsonDocument.RootElement.GetProperty("properties").GetProperty("timeseries").EnumerateArray())
			{
				if (DateTimeOffset.TryParse(item.GetProperty("time").GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result))
				{
					JsonElement property = item.GetProperty("data");
					if (property.GetProperty("instant").GetProperty("details").TryGetProperty("air_temperature", out var value) && property.TryGetProperty("next_1_hours", out var value2))
					{
						string symbol = value2.GetProperty("summary").GetProperty("symbol_code").GetString() ?? "";
						JsonElement value3;
						JsonElement value4;
						double rain = ((value2.TryGetProperty("details", out value3) && value3.TryGetProperty("precipitation_amount", out value4)) ? value4.GetDouble() : 0.0);
						list.Add(new ForecastHour(result, value.GetDouble(), symbol, rain));
					}
				}
			}
			return (list.Count == 0) ? null : new Forecast(place, fetched, list);
		}
		catch (Exception ex) when (((ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is FormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public string ToJson()
	{
		return JsonSerializer.Serialize(this, ForecastJson.Default.Forecast);
	}

	public static Forecast? FromJson(string json)
	{
		try
		{
			return JsonSerializer.Deserialize(json, ForecastJson.Default.Forecast);
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
