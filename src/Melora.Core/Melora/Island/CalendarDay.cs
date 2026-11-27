using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Melora.Island;

public sealed record CalendarDay(DateTime Date, string Letter, int Number, bool Today, int Offset)
{
	public static IReadOnlyList<CalendarDay> Around(DateTime day, DateTime today, int each = 3)
	{
		return Enumerable.Range(-each, 2 * each + 1).Select(delegate(int i)
		{
			DateTime dateTime = day.Date.AddDays(i);
			return new CalendarDay(dateTime, dateTime.ToString("ddd", CultureInfo.InvariantCulture).Substring(0, 1), dateTime.Day, dateTime == today.Date, i);
		}).ToList();
	}
}
