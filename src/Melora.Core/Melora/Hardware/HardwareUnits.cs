using System;
using System.Globalization;

namespace Melora.Hardware;

public static class HardwareUnits
{
	public static string Percent(double p, CultureInfo? culture = null)
	{
		return Math.Round(Math.Clamp(p, 0.0, 100.0)).ToString("0", culture ?? CultureInfo.CurrentCulture) + "%";
	}

	public static (string Number, RateUnit Unit) Rate(double bytesPerSecond, CultureInfo? culture = null)
	{
		CultureInfo cultureInfo = culture ?? CultureInfo.CurrentCulture;
		double num = Math.Max(0.0, double.IsFinite(bytesPerSecond) ? bytesPerSecond : 0.0) / 1024.0;
		if (num < 999.5)
		{
			return (Number: Math.Round(num).ToString("0", cultureInfo), Unit: RateUnit.KBs);
		}
		double num2 = num / 1024.0;
		if (num2 < 9.95)
		{
			return (Number: num2.ToString("0.0", cultureInfo), Unit: RateUnit.MBs);
		}
		if (num2 < 999.5)
		{
			return (Number: Math.Round(num2).ToString("0", cultureInfo), Unit: RateUnit.MBs);
		}
		double num3 = num2 / 1024.0;
		return (Number: (num3 < 9.95) ? num3.ToString("0.0", cultureInfo) : Math.Round(num3).ToString("0", cultureInfo), Unit: RateUnit.GBs);
	}

	public static string Gigabytes(ulong bytes, CultureInfo? culture = null)
	{
		double num = (double)bytes / 1073741824.0;
		if (!(num < 99.95))
		{
			return Math.Round(num).ToString("0", culture ?? CultureInfo.CurrentCulture);
		}
		return num.ToString("0.0", culture ?? CultureInfo.CurrentCulture);
	}

	public static string? Celsius(double? c, CultureInfo? culture = null)
	{
		if (c.HasValue)
		{
			double valueOrDefault = c.GetValueOrDefault();
			if (valueOrDefault > 0.0 && valueOrDefault < 150.0)
			{
				return Math.Round(valueOrDefault).ToString("0", culture ?? CultureInfo.CurrentCulture) + "°C";
			}
		}
		return null;
	}
}
