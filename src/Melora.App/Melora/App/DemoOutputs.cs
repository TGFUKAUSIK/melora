using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Melora.Audio;

namespace Melora.App;

internal sealed class DemoOutputs : IAudioOutputs, IDisposable
{
	private readonly List<OutputDevice> outputs;

	public IReadOnlyList<OutputDevice> Outputs => outputs;

	public string? DefaultId { get; private set; }

	public double Volume { get; private set; }

	public bool Muted { get; private set; }

	public event Action? OutputsChanged;

	public event Action<double, bool, bool>? VolumeChanged;

	public void SetDefault(string id)
	{
		DefaultId = id;
		this.OutputsChanged?.Invoke();
	}

	public void SetVolume(double level)
	{
		Volume = Math.Clamp(level, 0.0, 1.0);
		this.VolumeChanged?.Invoke(Volume, Muted, arg3: true);
	}

	public void SetMuted(bool muted)
	{
		Muted = muted;
		this.VolumeChanged?.Invoke(Volume, Muted, arg3: true);
	}

	public void Dispose()
	{
	}

	public DemoOutputs()
	{
		int num = 3;
		List<OutputDevice> list = new List<OutputDevice>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<OutputDevice> span = CollectionsMarshal.AsSpan(list);
		span[0] = new OutputDevice("demo:speakers", "Speakers", OutputKind.Speakers);
		span[1] = new OutputDevice("demo:headphones", "Headphones", OutputKind.Headphones);
		span[2] = new OutputDevice("demo:monitor", "DELL U2723QE", OutputKind.DisplayPort);
		outputs = list;
		DefaultId = "demo:speakers";
		Volume = 0.42;
	}
}
