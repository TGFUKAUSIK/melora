using System;

namespace Melora.Platform.Audio;

internal readonly struct PropertyKey
{
	public readonly Guid FormatId;

	public readonly uint PropertyId;

	public PropertyKey(Guid fmtid, uint pid)
	{
		FormatId = fmtid;
		PropertyId = pid;
	}
}
