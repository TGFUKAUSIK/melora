using System;

namespace Melora.Keys;

public static class ShortcutKeys
{
	public static (uint modifiers, uint vk)? Parse(string text)
	{
		uint num = 0u;
		uint? num2 = null;
		string[] array = text.Split('+', StringSplitOptions.TrimEntries);
		foreach (string text2 in array)
		{
			switch (text2.ToLowerInvariant())
			{
			case "ctrl":
			case "control":
				num |= 2;
				continue;
			case "alt":
				num |= 1;
				continue;
			case "shift":
				num |= 4;
				continue;
			case "meta":
			case "windows":
			case "win":
				num |= 8;
				continue;
			}
			if (num2.HasValue || text2.Length == 0)
			{
				return null;
			}
			num2 = Key(text2);
			if (!num2.HasValue)
			{
				return null;
			}
		}
		if (num2.HasValue)
		{
			uint valueOrDefault = num2.GetValueOrDefault();
			if (num != 0 || (valueOrDefault >= 112 && valueOrDefault <= 135))
			{
				return (num, valueOrDefault);
			}
		}
		return null;
	}

	private static uint? Key(string name)
	{
		if (name.Length == 1)
		{
			char c = char.ToUpperInvariant(name[0]);
			bool flag;
			switch (c)
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case 'A':
			case 'B':
			case 'C':
			case 'D':
			case 'E':
			case 'F':
			case 'G':
			case 'H':
			case 'I':
			case 'J':
			case 'K':
			case 'L':
			case 'M':
			case 'N':
			case 'O':
			case 'P':
			case 'Q':
			case 'R':
			case 'S':
			case 'T':
			case 'U':
			case 'V':
			case 'W':
			case 'X':
			case 'Y':
			case 'Z':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				return c;
			}
			return c switch
			{
				';' => 186u, 
				'=' => 187u, 
				',' => 188u, 
				'-' => 189u, 
				'.' => 190u, 
				'/' => 191u, 
				'`' => 192u, 
				'[' => 219u, 
				'\\' => 220u, 
				']' => 221u, 
				'\'' => 222u, 
				_ => null, 
			};
		}
		string text = name.ToLowerInvariant();
		if (text[0] == 'f' && int.TryParse(text.AsSpan(1), out var result) && result >= 1 && result <= 24)
		{
			return (uint)(112 + result - 1);
		}
		switch (text)
		{
		case "space":
			return 32u;
		case "enter":
		case "return":
			return 13u;
		case "tab":
			return 9u;
		case "escape":
		case "esc":
			return 27u;
		case "left":
			return 37u;
		case "up":
			return 38u;
		case "right":
			return 39u;
		case "down":
			return 40u;
		case "home":
			return 36u;
		case "end":
			return 35u;
		case "pageup":
		case "pgup":
			return 33u;
		case "pgdn":
		case "pagedown":
			return 34u;
		case "insert":
		case "ins":
			return 45u;
		case "delete":
		case "del":
			return 46u;
		case "backspace":
			return 8u;
		case "pause":
			return 19u;
		case "multiply":
			return 106u;
		case "add":
			return 107u;
		case "subtract":
			return 109u;
		case "decimal":
			return 110u;
		case "divide":
			return 111u;
		default:
			if (text.StartsWith("numberpad", StringComparison.Ordinal) && text.Length == 10)
			{
				char c2 = text[9];
				if (c2 >= '0' && c2 <= '9')
				{
					return (uint)(96 + text[9] - 48);
				}
			}
			return null;
		}
	}
}
