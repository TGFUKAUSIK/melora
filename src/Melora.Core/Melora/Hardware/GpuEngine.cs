namespace Melora.Hardware;

public readonly record struct GpuEngine(int Pid, GpuAdapter Adapter, int Engine, string Type);
