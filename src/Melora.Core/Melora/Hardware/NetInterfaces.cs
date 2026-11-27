using System.Collections.Generic;
using System.Linq;

namespace Melora.Hardware;

public static class NetInterfaces
{
	public const uint SoftwareLoopback = 24u;

	public const uint Tunnel = 131u;

	public static IEnumerable<NetRow> Counted(IEnumerable<NetRow> rows)
	{
		List<NetRow> source = rows.Where((NetRow r) => r.Up && !r.Filter && r.Type != 24).ToList();
		if (!source.Any((NetRow r) => r.Hardware))
		{
			return source.Where((NetRow r) => r.Type != 131);
		}
		return source.Where((NetRow r) => r.Hardware);
	}

	public static ulong? Delta(ulong before, ulong after)
	{
		if (after >= before)
		{
			return after - before;
		}
		if (before <= uint.MaxValue && before > int.MaxValue)
		{
			return uint.MaxValue - before + after + 1;
		}
		return null;
	}
}
