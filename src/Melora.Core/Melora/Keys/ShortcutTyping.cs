using System;
using System.Collections.Generic;

namespace Melora.Keys;

public static class ShortcutTyping
{
	public const uint Alt = 1u;

	public const uint Ctrl = 2u;

	public const uint Shift = 4u;

	public const uint Win = 8u;

	public static bool MayType(uint modifiers)
	{
		if ((modifiers & 3) == 3)
		{
			return (modifiers & 8) == 0;
		}
		return false;
	}

	public static void KeyState(uint modifiers, uint vk, Span<byte> state)
	{
		state.Clear();
		state[17] = (state[162] = (state[18] = (state[165] = 128)));
		if ((modifiers & 4) != 0)
		{
			state[16] = (state[160] = 128);
		}
		state[(int)(vk & 0xFF)] = 128;
	}

	public static string? Typed(int n, ReadOnlySpan<char> buffer)
	{
		if (n < 0)
		{
			if (buffer.Length <= 0 || buffer[0] == '\0' || char.IsControl(buffer[0]))
			{
				return "\u00b4";
			}
			return buffer.Slice(0, 1).ToString();
		}
		if (n == 0)
		{
			return null;
		}
		ReadOnlySpan<char> readOnlySpan = buffer.Slice(0, Math.Min(n, buffer.Length));
		ReadOnlySpan<char> readOnlySpan2 = readOnlySpan;
		for (int i = 0; i < readOnlySpan2.Length; i++)
		{
			if (char.IsControl(readOnlySpan2[i]))
			{
				return null;
			}
		}
		return readOnlySpan.ToString();
	}

	public static string? FirstTyped<T>(uint modifiers, IEnumerable<T> layouts, Func<T, string?> typedOn)
	{
		if (!MayType(modifiers))
		{
			return null;
		}
		foreach (T layout in layouts)
		{
			string text = typedOn(layout);
			if (text != null && text.Length > 0)
			{
				return text;
			}
		}
		return null;
	}

	public static string Key(string name, string keys)
	{
		return name + ":" + keys.Trim();
	}
}
