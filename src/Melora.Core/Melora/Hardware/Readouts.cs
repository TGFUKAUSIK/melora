using System;

namespace Melora.Hardware;

public static class Readouts
{
	private static readonly HardwareReadout[] Order = Enum.GetValues<HardwareReadout>();

	public static HardwareReadout Shown(HardwareReadout picked, HardwareSnapshot? s)
	{
		if (s == null || s.Has(picked))
		{
			return picked;
		}
		return Next(picked, s);
	}

	public static HardwareReadout Next(HardwareReadout from, HardwareSnapshot? s)
	{
		int num = Array.IndexOf(Order, from);
		for (int i = 1; i <= Order.Length; i++)
		{
			HardwareReadout hardwareReadout = Order[(num + i) % Order.Length];
			if (s == null || s.Has(hardwareReadout))
			{
				return hardwareReadout;
			}
		}
		return from;
	}

	public static string Key(HardwareReadout r)
	{
		return r.ToString().ToLowerInvariant();
	}

	public static HardwareReadout Parse(string? key)
	{
		if (!Enum.TryParse<HardwareReadout>(key, ignoreCase: true, out var result) || !Enum.IsDefined(result))
		{
			return HardwareReadout.Cpu;
		}
		return result;
	}

	public static string FaceKey(CircleFace f)
	{
		if (f != CircleFace.Hardware)
		{
			return "mirror";
		}
		return "hardware";
	}

	public static CircleFace ParseFace(string? key)
	{
		if (!string.Equals(key, "hardware", StringComparison.OrdinalIgnoreCase))
		{
			return CircleFace.Mirror;
		}
		return CircleFace.Hardware;
	}
}
