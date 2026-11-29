using System;
using System.Globalization;

namespace Melora.Diagnostics;

public static class GraphicsRestart
{
	public static readonly TimeSpan Fuse = TimeSpan.FromHours(6);

	public static readonly TimeSpan AskAgainAfter = TimeSpan.FromSeconds(20L);

	public const string File = "graphics-restart.txt";

	public static bool May(DateTimeOffset now, DateTimeOffset? last)
	{
		if (last.HasValue)
		{
			DateTimeOffset valueOrDefault = last.GetValueOrDefault();
			if (!(now - valueOrDefault >= Fuse))
			{
				return valueOrDefault > now + TimeSpan.FromMinutes(5L);
			}
		}
		return true;
	}

	public static string Write(DateTimeOffset at)
	{
		return at.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
	}

	public static DateTimeOffset? Read(string? text)
	{
		if (!long.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		try
		{
			return DateTimeOffset.FromUnixTimeMilliseconds(result);
		}
		catch (ArgumentOutOfRangeException)
		{
			return null;
		}
	}
}
