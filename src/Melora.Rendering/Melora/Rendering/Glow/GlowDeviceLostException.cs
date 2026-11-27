using System;

namespace Melora.Rendering.Glow;

public sealed class GlowDeviceLostException(int reason) : Exception($"the graphics device was lost (0x{reason:X8})")
{
	public int Reason { get; } = reason;
}
