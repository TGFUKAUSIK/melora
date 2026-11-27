namespace Melora.Hardware;

public sealed record HardwareSnapshot
{
	public double? Cpu { get; init; }

	public double? Gpu { get; init; }

	public double? Ram { get; init; }

	public double? Disk { get; init; }

	public double? GpuTemperature { get; init; }

	public ulong RamUsed { get; init; }

	public ulong RamTotal { get; init; }

	public double? Down { get; init; }

	public double? Up { get; init; }

	public bool Has(HardwareReadout r)
	{
		return r switch
		{
			HardwareReadout.Cpu => Cpu.HasValue, 
			HardwareReadout.Gpu => Gpu.HasValue, 
			HardwareReadout.Ram => Ram.HasValue, 
			HardwareReadout.Disk => Disk.HasValue, 
			_ => Down.HasValue && Up.HasValue, 
		};
	}
}
