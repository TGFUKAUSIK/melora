using System.Globalization;

namespace Melora.Taskbar;

public static class TaskbarColor
{
	public static uint Parse(string? s, uint fallback = 0u)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return fallback;
		}
		string text = s.Trim().TrimStart('#');
		if (!uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result))
		{
			return fallback;
		}
		return text.Length switch
		{
			8 => result, 
			6 => 0xFF000000u | result, 
			_ => fallback, 
		};
	}

	public static string Format(uint argb)
	{
		return "#" + argb.ToString("X8", CultureInfo.InvariantCulture);
	}

	public static byte A(uint argb)
	{
		return (byte)(argb >> 24);
	}

	public static uint Rgb(uint argb)
	{
		return argb & 0xFFFFFF;
	}

	public static uint WithAlpha(uint argb, byte a)
	{
		return (uint)(a << 24) | (argb & 0xFFFFFF);
	}

	public static uint From(byte a, byte r, byte g, byte b)
	{
		return (uint)((a << 24) | (r << 16) | (g << 8) | b);
	}
}
