namespace Melora.Platform.Hardware;

public readonly record struct SampleCost(double WallMs, double Mcycles, int GpuInstances);
