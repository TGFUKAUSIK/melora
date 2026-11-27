namespace Melora.Hardware;

public readonly record struct GpuAdapter(uint LuidHigh, uint LuidLow, int Phys);
