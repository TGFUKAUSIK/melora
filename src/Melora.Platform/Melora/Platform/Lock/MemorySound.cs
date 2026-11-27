using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;

namespace Melora.Platform.Lock;

public static class MemorySound
{
	private static readonly Dictionary<byte[], nint> copies = new Dictionary<byte[], nint>(ReferenceEqualityComparer.Instance);

	private static long playingUntil;

	private const long Tail = 150L;

	public static void Play(byte[] wav)
	{
		nint value;
		lock (copies)
		{
			if (!copies.TryGetValue(wav, out value))
			{
				value = Marshal.AllocHGlobal(wav.Length);
				Marshal.Copy(wav, 0, value, wav.Length);
				copies[wav] = value;
			}
		}
		if (!LockNative.PlaySound(value, 0, 7u))
		{
			Log.Info("sound: nothing to play it on");
		}
		else
		{
			Interlocked.Exchange(ref playingUntil, Environment.TickCount64 + Milliseconds(wav) + 150);
		}
	}

	public static void LetFinish(TimeSpan max)
	{
		long num = Math.Min(Interlocked.Read(in playingUntil) - Environment.TickCount64, (long)max.TotalMilliseconds);
		if (num > 0)
		{
			Thread.Sleep((int)num);
		}
	}

	private static long Milliseconds(byte[] wav)
	{
		if (wav.Length > 44)
		{
			int num = BitConverter.ToInt32(wav, 28);
			if (num > 0)
			{
				return (long)(wav.Length - 44) * 1000L / num;
			}
		}
		return 500L;
	}
}
