using System;

namespace Melora.Island;

public static class BigWidgets
{
	public static string Symbol(BigWidget w)
	{
		return w switch
		{
			BigWidget.Calendar => "calendar", 
			BigWidget.Weather => "cloud.sun.fill", 
			BigWidget.Notes => "note.text", 
			BigWidget.Timer => "timer", 
			_ => "checklist", 
		};
	}

	public static BigWidget Parse(string? s)
	{
		if (!Enum.TryParse<BigWidget>(s, ignoreCase: true, out var result))
		{
			return BigWidget.Calendar;
		}
		return result;
	}

	public static string Key(BigWidget w)
	{
		return w.ToString().ToLowerInvariant();
	}
}
