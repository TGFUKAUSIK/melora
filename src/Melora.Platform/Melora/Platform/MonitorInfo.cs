namespace Melora.Platform;

public sealed record MonitorInfo(nint Handle, string Device, Native.RECT Bounds, Native.RECT Work, double Scale, bool Primary, int TopTaskbar);
