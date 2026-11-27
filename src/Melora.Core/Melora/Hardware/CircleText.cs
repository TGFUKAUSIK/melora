using System.Globalization;
using Melora.Localization;
using Melora.Mirror;

namespace Melora.Hardware;

public static class CircleText
{
	public static string Name(HardwareReadout r)
	{
		return Strings.Get("Hw." + r);
	}

	public static (string Big, string Caption, string? Second) Centre(HardwareReadout shown, HardwareSnapshot? s, CultureInfo? culture = null)
	{
		string item = Name(shown);
		if (s == null || !s.Has(shown))
		{
			return (Big: "–", Caption: item, Second: null);
		}
		return shown switch
		{
			HardwareReadout.Cpu => (Big: HardwareUnits.Percent(s.Cpu.Value, culture), Caption: item, Second: null), 
			HardwareReadout.Gpu => (Big: HardwareUnits.Percent(s.Gpu.Value, culture), Caption: item, Second: HardwareUnits.Celsius(s.GpuTemperature, culture)), 
			HardwareReadout.Ram => (Big: HardwareUnits.Percent(s.Ram.Value, culture), Caption: item, Second: (s.RamTotal != 0) ? Strings.Format("Hw.Memory", HardwareUnits.Gigabytes(s.RamUsed, culture), HardwareUnits.Gigabytes(s.RamTotal, culture)) : null), 
			HardwareReadout.Disk => (Big: HardwareUnits.Percent(s.Disk.Value, culture), Caption: item, Second: null), 
			_ => (Big: "", Caption: item, Second: null), 
		};
	}

	public static (string Down, string Up) NetworkLines(HardwareSnapshot? s, CultureInfo? culture = null)
	{
		if ((object)s != null)
		{
			double? down = s.Down;
			if (down.HasValue)
			{
				double valueOrDefault = down.GetValueOrDefault();
				double? up = s.Up;
				if (up.HasValue)
				{
					double valueOrDefault2 = up.GetValueOrDefault();
					return (Down: Strings.Format("Hw.Down", Rate(valueOrDefault, culture)), Up: Strings.Format("Hw.Up", Rate(valueOrDefault2, culture)));
				}
			}
		}
		return (Down: Strings.Format("Hw.Down", "–"), Up: Strings.Format("Hw.Up", "–"));
	}

	public static string Rate(double bytesPerSecond, CultureInfo? culture = null)
	{
		var (text, rateUnit) = HardwareUnits.Rate(bytesPerSecond, culture);
		return text + " " + Strings.Get("Hw." + rateUnit);
	}

	public static string Accessible(CircleFace face, HardwareReadout shown, HardwareSnapshot? s, CultureInfo? culture = null, MirrorLook mirror = MirrorLook.Off)
	{
		if (face == CircleFace.Mirror)
		{
			return Strings.Get((mirror == MirrorLook.NoAccess) ? "M9.Big.NoAccess" : "M9.Big.Mirror");
		}
		object obj;
		if (shown == HardwareReadout.Network)
		{
			if ((object)s != null)
			{
				double? down = s.Down;
				if (down.HasValue)
				{
					double valueOrDefault = down.GetValueOrDefault();
					double? up = s.Up;
					if (up.HasValue)
					{
						double valueOrDefault2 = up.GetValueOrDefault();
						obj = Strings.Format("Hw.NetworkSpoken", Rate(valueOrDefault, culture), Rate(valueOrDefault2, culture));
						goto IL_0080;
					}
				}
			}
			obj = "–";
			goto IL_0080;
		}
		(string Big, string Caption, string? Second) tuple = Centre(shown, s, culture);
		string item = tuple.Big;
		string item2 = tuple.Second;
		string text = ((item2 != null) ? (item + ", " + item2) : item);
		goto IL_00b1;
		IL_00b1:
		return Strings.Format("Hw.Accessible", Name(shown), text);
		IL_0080:
		text = (string)obj;
		goto IL_00b1;
	}

	public static string Tip(CircleFace face, HardwareReadout shown, HardwareSnapshot? s, MirrorLook mirror, MirrorTrouble? trouble, CultureInfo? culture = null)
	{
		string text = ((face != CircleFace.Mirror || mirror != MirrorLook.NoAccess) ? Strings.Get("Hw.Flip") : (trouble switch
		{
			MirrorTrouble.Denied => Strings.Get("M9.Big.MirrorDenied"), 
			MirrorTrouble.NoCamera => Strings.Get("M9.Big.MirrorNoCamera"), 
			MirrorTrouble.Busy => Strings.Get("M9.Big.MirrorBusy"), 
			_ => Strings.Get("Hw.Flip"), 
		}));
		string text2 = text;
		return Accessible(face, shown, s, culture, mirror) + "\n" + text2;
	}
}
