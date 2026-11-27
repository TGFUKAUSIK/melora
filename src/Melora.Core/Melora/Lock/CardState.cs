namespace Melora.Lock;

public sealed record CardState(bool ShowDevices = false, int Outputs = 0, int DeviceTop = 0, bool Shuffle = false, bool Output = true, double Duration = 0.0);
