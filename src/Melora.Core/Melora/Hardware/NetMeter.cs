using System.Collections.Generic;

namespace Melora.Hardware;

public sealed class NetMeter
{
	private Dictionary<ulong, (ulong In, ulong Out)> last = new Dictionary<ulong, (ulong, ulong)>();

	private long lastAt = -1L;

	public (double Down, double Up)? Sample(IEnumerable<NetRow> rows, long nowMs)
	{
		Dictionary<ulong, (ulong, ulong)> dictionary = new Dictionary<ulong, (ulong, ulong)>();
		foreach (NetRow item in NetInterfaces.Counted(rows))
		{
			dictionary[item.Luid] = (item.In, item.Out);
		}
		(double, double)? result = null;
		if (lastAt >= 0 && nowMs > lastAt)
		{
			double num = 0.0;
			double num2 = 0.0;
			double num3 = (double)(nowMs - lastAt) / 1000.0;
			foreach (var (key, tuple2) in dictionary)
			{
				if (last.TryGetValue(key, out (ulong, ulong) value))
				{
					num += (double)NetInterfaces.Delta(value.Item1, tuple2.Item1).GetValueOrDefault();
					num2 += (double)NetInterfaces.Delta(value.Item2, tuple2.Item2).GetValueOrDefault();
				}
			}
			result = (num / num3, num2 / num3);
		}
		last = dictionary;
		lastAt = nowMs;
		return result;
	}
}
