using System;
using System.Linq;

namespace Melora.Headphones;

public static class AppleProximity
{
	public const ushort Apple = 76;

	public static HeadphoneDetails? Parse(ReadOnlySpan<byte> data)
	{
		if (data.Length < 9 || data[0] != 7 || data[1] < 6)
		{
			return null;
		}
		int value = (data[4] << 8) | data[3];
		string productId = $"0x{value:X4}";
		bool num = ((data[5] >> 4) & 2) == 0;
		int num2 = data[6] >> 4;
		int num3 = data[6] & 0xF;
		int? num4 = Level(num ? num3 : num2);
		int? num5 = Level(num ? num2 : num3);
		int? num6 = Level(data[7] & 0xF);
		string text = SymbolOf(productId);
		return new HeadphoneDetails((text == "airpodsmax") ? Level(num2) : new int?[2] { num4, num5 }.Where((int? x) => x.HasValue).Min(), text, productId, (text == "airpodsmax") ? ((int?)null) : num4, (text == "airpodsmax") ? ((int?)null) : num5, (text == "airpodsmax") ? ((int?)null) : num6);
		static int? Level(int n)
		{
			if (n > 10)
			{
				return null;
			}
			return n * 10;
		}
	}

	public static string? SymbolOf(string? productId)
	{
		switch (productId?.ToUpperInvariant())
		{
		case "0X200E":
		case "0X2014":
		case "0X2024":
		case "0X2027":
			return "airpodspro";
		case "0X200A":
		case "0X201F":
			return "airpodsmax";
		case "0X200F":
		case "0X2002":
		case "0X2013":
		case "0X2019":
		case "0X201B":
		case "0X2036":
			return "airpods";
		default:
			return null;
		}
	}

	public static bool Earbuds(string symbol)
	{
		if (symbol == "airpods" || symbol == "airpodspro")
		{
			return true;
		}
		return false;
	}

	public static bool ShowsAirPods(string name)
	{
		if (name.Contains("airpods", StringComparison.OrdinalIgnoreCase))
		{
			return !name.Contains("airpods max", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static string? SymbolForName(string name)
	{
		string text = name.ToLowerInvariant();
		if (text.Contains("airpods max"))
		{
			return "airpodsmax";
		}
		if (text.Contains("airpods pro"))
		{
			return "airpodspro";
		}
		if (text.Contains("airpods"))
		{
			return "airpods";
		}
		if (!new string[9] { "headphone", "headset", "buds", "earphone", "beats", "wh-", "wf-", "qc", "earbud" }.Any(text.Contains))
		{
			return null;
		}
		return "headphones";
	}
}
