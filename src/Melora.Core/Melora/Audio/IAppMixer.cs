using System;
using System.Collections.Generic;

namespace Melora.Audio;

public interface IAppMixer : IDisposable
{
	IReadOnlyList<AppAudio> Apps { get; }

	bool PerAppOutputSupported { get; }

	event Action? AppsChanged;

	void SetVolume(string key, double level);

	void SetMuted(string key, bool muted);

	void SetOutput(string key, string? outputId);

	string? KeyForProcess(int processId);

	IReadOnlyDictionary<string, double> ReadPeaks();

	double ReadMasterPeak();
}
