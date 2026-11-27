using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Melora.Audio;

public sealed class TimerDucker(IAppMixer mixer, DuckFile file, Func<DateTimeOffset> now)
{
	private sealed class Entry(DuckedApp app)
	{
		public readonly DuckedApp app;

		public double FadeFrom = app.Before;

		public double LastSet = app.Before;

		public double Lo = app.Before;

		public double Hi = app.Before;

		public bool Theirs;

		public bool Seen = true;
	}

	private enum Phase
	{
		Idle,
		Down,
		Held,
		Up
	}

	public static readonly TimeSpan StepEvery = TimeSpan.FromMilliseconds(16L);

	private Phase phase;

	private List<Entry> entries = new List<Entry>();

	private IReadOnlyList<DuckedApp> carried = Array.Empty<DuckedApp>();

	private DateTimeOffset fadeStart;

	private DateTimeOffset holdEnd;

	public bool Ducking => phase != Phase.Idle;

	public bool Waiting { get; private set; }

	public TimeSpan? Ring(string? ownKey, double alarmVolume, TimeSpan hold)
	{
		DateTimeOffset dateTimeOffset = now();
		if (phase != Phase.Idle)
		{
			holdEnd = dateTimeOffset + hold;
			if (phase == Phase.Up)
			{
				StartFade(Phase.Down, dateTimeOffset);
			}
			return Step();
		}
		(IReadOnlyList<DuckedApp>, IReadOnlyList<DuckedApp>) tuple = RecoverList();
		IReadOnlyList<DuckedApp> restored = tuple.Item1;
		IReadOnlyList<DuckedApp> item = tuple.Item2;
		List<DuckedApp> list = TimerDuck.Plan(mixer.Apps, ownKey, alarmVolume).Select(delegate(DuckedApp a)
		{
			DuckedApp duckedApp = restored.FirstOrDefault((DuckedApp r) => r.Key == a.Key);
			return ((object)duckedApp == null) ? a : new DuckedApp(a.Key, duckedApp.Before, duckedApp.Before * 0.35);
		}).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		entries = list.Select((DuckedApp a) => new Entry(a)
		{
			Lo = (restored.Any((DuckedApp r) => r.Key == a.Key) ? a.Ducked : a.Before)
		}).ToList();
		carried = item;
		DuckFile duckFile = file;
		List<DuckedApp> list2 = list;
		int num = 0;
		DuckedApp[] array = new DuckedApp[item.Count + list2.Count];
		foreach (DuckedApp item2 in item)
		{
			array[num] = item2;
			num++;
		}
		Span<DuckedApp> span = CollectionsMarshal.AsSpan(list2);
		span.CopyTo(new Span<DuckedApp>(array).Slice(num, span.Length));
		num += span.Length;
		duckFile.Write(new global::_003C_003Ez__ReadOnlyArray<DuckedApp>(array), dateTimeOffset);
		holdEnd = dateTimeOffset + hold;
		StartFade(Phase.Down, dateTimeOffset);
		return Step();
	}

	public TimeSpan? Release()
	{
		Phase phase = this.phase;
		if ((uint)(phase - 1) <= 1u)
		{
			StartFade(Phase.Up, now());
		}
		if (this.phase != Phase.Idle)
		{
			return Step();
		}
		return null;
	}

	public TimeSpan? Step()
	{
		DateTimeOffset dateTimeOffset = now();
		switch (phase)
		{
		case Phase.Idle:
			return null;
		case Phase.Held:
			if (dateTimeOffset < holdEnd)
			{
				return holdEnd - dateTimeOffset;
			}
			StartFade(Phase.Up, dateTimeOffset);
			break;
		}
		double num = (dateTimeOffset - fadeStart) / TimerDuck.Fade;
		Dictionary<string, double> dictionary = Levels();
		foreach (Entry item in entries.Where((Entry e) => !e.Theirs))
		{
			item.Seen = dictionary.TryGetValue(item.app.Key, out var value);
			if (item.Seen)
			{
				if (!TimerDuck.StillOurs(value, item.Lo, item.Hi))
				{
					item.Theirs = true;
					continue;
				}
				item.LastSet = TimerDuck.Level(item.FadeFrom, (phase == Phase.Down) ? item.app.Ducked : item.app.Before, num);
				Entry entry = item;
				double lo = Math.Min(item.Lo, item.LastSet);
				double hi = Math.Max(item.Hi, item.LastSet);
				item.Lo = lo;
				entry.Hi = hi;
				mixer.SetVolume(item.app.Key, item.LastSet);
			}
		}
		if (num < 1.0)
		{
			return StepEvery;
		}
		if (phase == Phase.Down)
		{
			phase = Phase.Held;
			return (holdEnd > dateTimeOffset) ? (holdEnd - dateTimeOffset) : TimeSpan.Zero;
		}
		Finish();
		return null;
	}

	public void PutBackNow()
	{
		if (phase == Phase.Idle)
		{
			return;
		}
		Dictionary<string, double> dictionary = Levels();
		foreach (Entry item in entries.Where((Entry e) => !e.Theirs))
		{
			item.Seen = dictionary.TryGetValue(item.app.Key, out var value);
			if (item.Seen && TimerDuck.StillOurs(value, item.Lo, item.Hi))
			{
				mixer.SetVolume(item.app.Key, item.app.Before);
			}
		}
		Finish();
	}

	public void Recover()
	{
		if (phase == Phase.Idle)
		{
			RecoverList();
		}
	}

	private (IReadOnlyList<DuckedApp> Restored, IReadOnlyList<DuckedApp> Wait) RecoverList()
	{
		(IReadOnlyList<DuckedApp> Apps, DateTimeOffset At) tuple = file.Read();
		IReadOnlyList<DuckedApp> item = tuple.Apps;
		DateTimeOffset item2 = tuple.At;
		Waiting = false;
		if (item.Count == 0)
		{
			return (Restored: Array.Empty<DuckedApp>(), Wait: Array.Empty<DuckedApp>());
		}
		(IReadOnlyList<DuckedApp> Restore, IReadOnlyList<DuckedApp> Wait) tuple2 = TimerDuck.Recover(item, item2, now(), mixer.Apps);
		IReadOnlyList<DuckedApp> item3 = tuple2.Restore;
		IReadOnlyList<DuckedApp> item4 = tuple2.Wait;
		Waiting = item4.Count > 0;
		foreach (DuckedApp item5 in item3)
		{
			mixer.SetVolume(item5.Key, item5.Before);
		}
		if (item3.Count > 0 || item4.Count != item.Count)
		{
			file.Write(item4, item2);
		}
		return (Restored: item3, Wait: item4);
	}

	private void StartFade(Phase to, DateTimeOffset t)
	{
		phase = to;
		fadeStart = t;
		foreach (Entry entry in entries)
		{
			entry.FadeFrom = entry.LastSet;
		}
	}

	private void Finish()
	{
		phase = Phase.Idle;
		List<DuckedApp> list = carried.Concat(from e in entries
			where !e.Theirs && !e.Seen
			select e.app).ToList();
		file.Write(list, now());
		entries = new List<Entry>();
		carried = Array.Empty<DuckedApp>();
		Waiting = list.Count > 0;
		if (Waiting)
		{
			RecoverList();
		}
	}

	private Dictionary<string, double> Levels()
	{
		Dictionary<string, double> dictionary = new Dictionary<string, double>(StringComparer.Ordinal);
		foreach (AppAudio app in mixer.Apps)
		{
			dictionary[app.Key] = app.Volume;
		}
		return dictionary;
	}
}
