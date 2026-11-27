using System;
using System.IO;
using Melora.Diagnostics;
using Melora.Island;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Melora.App;

internal static class TimerAlarm
{
	private static readonly object gate = new object();

	private static MediaPlayer? playing;

	public static void Stop()
	{
		MediaPlayer mediaPlayer;
		lock (gate)
		{
			mediaPlayer = playing;
			playing = null;
		}
		if (mediaPlayer == null)
		{
			return;
		}
		try
		{
			mediaPlayer.Pause();
			mediaPlayer.Dispose();
		}
		catch (Exception ex)
		{
			Log.Info("timer: the alarm didn't stop (" + ex.Message + ")");
		}
	}

	public static string FileOf(string name)
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", name + ".wav");
	}

	public static TimeSpan? Ring(string sound, double volume)
	{
		Stop();
		string text = FileOf(string.IsNullOrWhiteSpace(sound) ? "Alarm01" : sound);
		if (!File.Exists(text))
		{
			text = FileOf("Alarm01");
		}
		TimeSpan? result = null;
		try
		{
			using FileStream s = File.OpenRead(text);
			result = AlarmSounds.WavLength(s);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		try
		{
			MediaPlayer player = new MediaPlayer
			{
				Source = MediaSource.CreateFromUri(new Uri(text)),
				Volume = Math.Clamp(volume, 0.0, 1.0)
			};
			player.MediaEnded += delegate
			{
				bool flag;
				lock (gate)
				{
					flag = (object)playing == player;
					if (flag)
					{
						playing = null;
					}
				}
				if (flag)
				{
					player.Dispose();
				}
			};
			lock (gate)
			{
				playing = player;
			}
			player.Play();
		}
		catch (Exception ex2)
		{
			Log.Info("timer: no alarm sound (" + ex2.Message + ")");
		}
		return result;
	}
}
