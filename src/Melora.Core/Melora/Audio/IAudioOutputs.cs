using System;
using System.Collections.Generic;

namespace Melora.Audio;

public interface IAudioOutputs : IDisposable
{
	IReadOnlyList<OutputDevice> Outputs { get; }

	string? DefaultId { get; }

	double Volume { get; }

	bool Muted { get; }

	event Action? OutputsChanged;

	event Action<double, bool, bool>? VolumeChanged;

	void SetDefault(string id);

	void SetVolume(double level);

	void SetMuted(bool muted);
}
