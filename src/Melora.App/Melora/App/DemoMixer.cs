using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Melora.Audio;

namespace Melora.App;

internal sealed class DemoMixer : IAppMixer, IDisposable
{
	private readonly List<AppAudio> apps;

	private int beat;

	public IReadOnlyList<AppAudio> Apps => apps;

	public bool PerAppOutputSupported => true;

	public event Action? AppsChanged;

	private void Edit(string key, Func<AppAudio, AppAudio> change)
	{
		int num = apps.FindIndex((AppAudio a) => a.Key == key);
		if (num >= 0)
		{
			apps[num] = change(apps[num]);
			this.AppsChanged?.Invoke();
		}
	}

	public void SetVolume(string key, double level)
	{
		Edit(key, (AppAudio a) => a with
		{
			Volume = Math.Clamp(level, 0.0, 1.0)
		});
	}

	public void SetMuted(string key, bool muted)
	{
		Edit(key, (AppAudio a) => a with
		{
			Muted = muted
		});
	}

	public void SetOutput(string key, string? outputId)
	{
		Edit(key, (AppAudio a) => a with
		{
			OutputId = outputId
		});
	}

	public string? KeyForProcess(int processId)
	{
		return "demo:chrome";
	}

	public IReadOnlyDictionary<string, double> ReadPeaks()
	{
		beat++;
		return new Dictionary<string, double>
		{
			["demo:spotify"] = 0.35 + 0.3 * Math.Abs(Math.Sin((double)beat * 0.31)),
			["demo:chrome"] = 0.2 + 0.15 * Math.Abs(Math.Sin((double)beat * 0.47))
		};
	}

	public double ReadMasterPeak()
	{
		return 0.4 + 0.25 * Math.Abs(Math.Sin((double)beat * 0.31));
	}

	public void Dispose()
	{
	}

	public DemoMixer()
	{
		int num = 4;
		List<AppAudio> list = new List<AppAudio>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<AppAudio> span = CollectionsMarshal.AsSpan(list);
		span[0] = new AppAudio("demo:spotify", "Spotify", null, 0.8, Muted: false, null, Active: true);
		span[1] = new AppAudio("demo:chrome", "Google Chrome", null, 0.55, Muted: false, null, Active: true);
		span[2] = new AppAudio("demo:discord", "Discord", null, 0.7, Muted: false, "demo:headphones", Active: false);
		span[3] = new AppAudio("demo:system", "System Sounds", null, 1.0, Muted: false, null, Active: false);
		apps = list;
	}
}
