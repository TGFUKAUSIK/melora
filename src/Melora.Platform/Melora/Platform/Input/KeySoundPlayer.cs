using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using Melora.Keys;
using Vortice.Multimedia;
using Vortice.XAudio2;

namespace Melora.Platform.Input;

public sealed class KeySoundPlayer : IDisposable
{
	private readonly record struct Key(bool Press, KeyKind Kind, KeySet Set, double Volume, double At);

	private readonly BlockingCollection<Key> keys = new BlockingCollection<Key>(64);

	private readonly object start = new object();

	private Thread? worker;

	private readonly object gate = new object();

	private readonly Dictionary<string, KeyBank> banks = new Dictionary<string, KeyBank>();

	private readonly Dictionary<float[], (GCHandle pin, AudioBuffer buffer, float peak)> buffers = new Dictionary<float[], (GCHandle, AudioBuffer, float)>(ReferenceEqualityComparer.Instance);

	private readonly Random random = new Random();

	private IXAudio2? engine;

	private IXAudio2MasteringVoice? master;

	private readonly IXAudio2SourceVoice?[] voices = new IXAudio2SourceVoice[8];

	private int next;

	private double lastPress;

	private double lastSound;

	private readonly Stopwatch clock = Stopwatch.StartNew();

	private Timer? idle;

	private float loudness = 1f;

	private readonly SoundOutputGate output = new SoundOutputGate();

	public void SetLoudness(double volume)
	{
		loudness = (float)Math.Pow(10.0, 18.0 * volume * volume / 20.0);
	}

	public void Press(KeyKind kind, KeySet set, double volume)
	{
		Enqueue(new Key(Press: true, kind, set, volume, clock.Elapsed.TotalSeconds));
	}

	public void Release(KeyKind kind, KeySet set, double volume)
	{
		Enqueue(new Key(Press: false, kind, set, volume, clock.Elapsed.TotalSeconds));
	}

	public void Warm(KeySet set)
	{
		lock (gate)
		{
			Bank(set);
		}
	}

	private void Enqueue(Key key)
	{
		if (worker == null)
		{
			lock (start)
			{
				if (keys.IsAddingCompleted)
				{
					return;
				}
				if (worker == null)
				{
					worker = new Thread(Work)
					{
						Name = "Melora.keysound",
						IsBackground = true
					};
					worker.Start();
				}
			}
		}
		try
		{
			keys.TryAdd(key);
		}
		catch (InvalidOperationException)
		{
		}
	}

	private void Work()
	{
		foreach (Key item in keys.GetConsumingEnumerable())
		{
			try
			{
				lock (gate)
				{
					if (item.Press)
					{
						PlayPress(item);
					}
					else
					{
						PlayRelease(item);
					}
				}
			}
			catch (Exception e)
			{
				try
				{
					lock (gate)
					{
						if (output.PlayFailed())
						{
							Log.Error("keys: sound (the next failures go unlogged until a key plays or the output changes)", e);
						}
						Close();
					}
				}
				catch (Exception)
				{
				}
			}
		}
	}

	public void Reset()
	{
		lock (gate)
		{
			output.Reset();
			if (!(engine == null))
			{
				Close();
				idle?.Dispose();
				idle = null;
			}
		}
	}

	private void PlayPress(Key key)
	{
		double gap = key.At - lastPress;
		lastPress = key.At;
		var (list, num, num2) = Bank(key.Set).For(key.Kind, press: true);
		if (list.Count != 0)
		{
			var (index, num3) = KeyBank.Pick(list.Count, gap, random.Next(-1, 2));
			Play(list[index], (float)key.Volume * num2 * num3 * (0.92f + 0.13f * random.NextSingle()), num * Jitter(key.Set));
		}
	}

	private void PlayRelease(Key key)
	{
		var (list, num, num2) = Bank(key.Set).For(key.Kind, press: false);
		if (list.Count != 0)
		{
			Play(list[random.Next(list.Count)], (float)key.Volume * num2 * (0.85f + 0.15f * random.NextSingle()), num * Jitter(key.Set));
		}
	}

	private float Jitter(KeySet set)
	{
		if (set.Folder != null)
		{
			return 0.975f + 0.05f * random.NextSingle();
		}
		return 1f;
	}

	private KeyBank Bank(KeySet set)
	{
		if (banks.TryGetValue(set.Id, out KeyBank value))
		{
			return value;
		}
		KeyBank keyBank;
		try
		{
			keyBank = ((set.Folder != null) ? KeyBank.Recorded(set.Folder) : KeyBank.Made(set.Made ?? KeyProfile.Thocky));
		}
		catch (Exception e)
		{
			Log.Error("keys: the set " + set.Id, e);
			keyBank = KeyBank.Made(KeyProfile.Thocky);
		}
		return banks[set.Id] = keyBank;
	}

	private void Play(float[] take, float gain, float speed)
	{
		if (EnsureEngine())
		{
			IXAudio2SourceVoice? obj = voices[next];
			next = (next + 1) % voices.Length;
			obj.Stop();
			obj.FlushSourceBuffers();
			obj.SetFrequencyRatio(speed, 0u);
			(AudioBuffer buffer, float peak) tuple = Buffer(take);
			var (buffer, _) = tuple;
			obj.SetVolume(Math.Min(val2: 0.98f / Math.Max(tuple.peak, 0.001f), val1: gain * loudness));
			obj.SubmitSourceBuffer(buffer);
			obj.Start();
			lastSound = clock.Elapsed.TotalSeconds;
			output.Played();
		}
	}

	private (AudioBuffer buffer, float peak) Buffer(float[] take)
	{
		if (buffers.TryGetValue(take, out (GCHandle, AudioBuffer, float) value))
		{
			return (buffer: value.Item2, peak: value.Item3);
		}
		GCHandle item = GCHandle.Alloc(take, GCHandleType.Pinned);
		AudioBuffer audioBuffer = new AudioBuffer(item.AddrOfPinnedObject(), (uint)(take.Length * 4), BufferFlags.EndOfStream);
		float num = ((take.Length == 0) ? 1f : ((IEnumerable<float>)take).Max((Func<float, float>)Math.Abs));
		buffers[take] = (item, audioBuffer, num);
		return (buffer: audioBuffer, peak: num);
	}

	private bool EnsureEngine()
	{
		if (engine != null)
		{
			return true;
		}
		double totalSeconds = clock.Elapsed.TotalSeconds;
		if (!output.MayTry(totalSeconds))
		{
			return false;
		}
		try
		{
			engine = XAudio2.XAudio2Create();
			master = engine.CreateMasteringVoice();
			WaveFormat sourceFormat = WaveFormat.CreateIeeeFloatWaveFormat(48000, 1);
			for (int i = 0; i < voices.Length; i++)
			{
				voices[i] = engine.CreateSourceVoice(sourceFormat, VoiceFlags.None, 2f);
			}
			if (idle == null)
			{
				idle = new Timer(delegate
				{
					StopIfIdle();
				}, null, TimeSpan.FromSeconds(15L), TimeSpan.FromSeconds(15L));
			}
			if (output.Opened())
			{
				Log.Info("keys: the sound output answers again");
			}
			return true;
		}
		catch (Exception ex)
		{
			if (output.Failed(totalSeconds))
			{
				Log.Warn($"keys: no sound output (0x{ex.HResult:X8}): the keys stay quiet until the default output changes", ex);
			}
			Close();
			return false;
		}
	}

	private void StopIfIdle()
	{
		try
		{
			lock (gate)
			{
				if (!(engine == null) && !(clock.Elapsed.TotalSeconds - lastSound <= 60.0))
				{
					Log.Info("keys: the sound engine rests (a quiet minute)");
					Close();
					idle?.Dispose();
					idle = null;
				}
			}
		}
		catch (Exception e)
		{
			try
			{
				Log.Error("keys: idle", e);
			}
			catch (Exception)
			{
			}
		}
	}

	private void Close()
	{
		IXAudio2SourceVoice[] array = voices;
		foreach (IXAudio2SourceVoice iXAudio2SourceVoice in array)
		{
			try
			{
				iXAudio2SourceVoice?.DestroyVoice();
			}
			catch (Exception)
			{
			}
		}
		Array.Clear(voices);
		try
		{
			master?.DestroyVoice();
		}
		catch (Exception)
		{
		}
		master = null;
		try
		{
			engine?.Dispose();
		}
		catch (Exception)
		{
		}
		engine = null;
	}

	public void Dispose()
	{
		lock (start)
		{
			keys.CompleteAdding();
		}
		worker?.Join(TimeSpan.FromSeconds(2L));
		lock (gate)
		{
			idle?.Dispose();
			idle = null;
			Close();
			foreach (var value in buffers.Values)
			{
				value.pin.Free();
			}
			buffers.Clear();
		}
	}
}
