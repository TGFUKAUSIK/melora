using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Melora.Hardware;

public static class GpuEngines
{
	public static bool TryParse(string instance, out GpuEngine engine)
	{
		engine = default(GpuEngine);
		string[] array = instance.Split('_');
		if (array.Length < 11 || array[0] != "pid" || array[2] != "luid" || array[5] != "phys" || array[7] != "eng" || array[9] != "engtype")
		{
			return false;
		}
		if (!int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		if (!Hex(array[3], out var v) || !Hex(array[4], out var v2))
		{
			return false;
		}
		if (!int.TryParse(array[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
		{
			return false;
		}
		if (!int.TryParse(array[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3))
		{
			return false;
		}
		engine = new GpuEngine(result, new GpuAdapter(v, v2, result2), result3, string.Join('_', array[10..]));
		return true;
		static bool Hex(string s, out uint reference)
		{
			reference = 0u;
			if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
			{
				return uint.TryParse(s.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out reference);
			}
			return false;
		}
	}

	public static bool Counts(string type)
	{
		if (!type.Equals("3D", StringComparison.OrdinalIgnoreCase) && !type.StartsWith("Compute", StringComparison.OrdinalIgnoreCase) && !type.StartsWith("Graphics", StringComparison.OrdinalIgnoreCase))
		{
			return type.Equals("Cuda", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static (GpuAdapter Adapter, double Percent)? Busiest(IEnumerable<(string Instance, double Value)> samples)
	{
		Dictionary<(GpuAdapter, int), double> dictionary = new Dictionary<(GpuAdapter, int), double>();
		foreach (var (instance, num) in samples)
		{
			if (TryParse(instance, out var engine) && Counts(engine.Type) && double.IsFinite(num))
			{
				dictionary.TryGetValue((engine.Adapter, engine.Engine), out var value);
				dictionary[(engine.Adapter, engine.Engine)] = value + Math.Max(0.0, num);
			}
		}
		if (dictionary.Count == 0)
		{
			return null;
		}
		return (from kv in dictionary
			group Math.Min(100.0, kv.Value) by kv.Key.Item1 into g
			select (Adapter: g.Key, Percent: g.Max()) into a
			orderby a.Percent descending, a.Adapter.LuidHigh, a.Adapter.LuidLow, a.Adapter.Phys
			select a).First();
	}
}
