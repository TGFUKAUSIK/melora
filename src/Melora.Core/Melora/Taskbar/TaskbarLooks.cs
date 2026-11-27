using System;

namespace Melora.Taskbar;

public static class TaskbarLooks
{
	public static readonly TimeSpan AlbumEase = TimeSpan.FromSeconds(0.6);

	public const double BeatDepth = 0.3;

	public static bool? DarkFor(TaskbarAppearance look, double? behind = null)
	{
		TaskbarMode mode = look.Mode;
		if ((mode > TaskbarMode.Acrylic || mode == TaskbarMode.Normal) ? true : false)
		{
			return null;
		}
		uint num = ((look.Mode == TaskbarMode.Opaque) ? 255u : (look.Argb >> 24));
		double num2 = (int)(byte)(look.Argb >> 16);
		double num3 = (int)(byte)(look.Argb >> 8);
		double num4 = (int)(byte)look.Argb;
		double num5 = (0.299 * num2 + 0.587 * num3 + 0.114 * num4) / 255.0;
		if (num >= 128)
		{
			return num5 < 0.5;
		}
		if (behind.HasValue)
		{
			double valueOrDefault = behind.GetValueOrDefault();
			if (double.IsFinite(valueOrDefault))
			{
				double num6 = (double)num / 255.0;
				return num6 * num5 + (1.0 - num6) * Math.Clamp(valueOrDefault, 0.0, 1.0) < 0.5;
			}
		}
		return null;
	}

	public static (TaskbarState State, TaskbarMode Mode, uint Argb) Pick(TaskbarSettings s, TaskbarScene scene)
	{
		for (int num = s.States.Count - 1; num >= 0; num--)
		{
			var (taskbarState, taskbarLookSetting) = s.States[num];
			if (taskbarLookSetting.Enabled && scene.Holds(taskbarState))
			{
				return (State: taskbarState, Mode: TaskbarModes.Parse(taskbarLookSetting.Mode), Argb: TaskbarColor.Parse(taskbarLookSetting.Color));
			}
		}
		return (State: TaskbarState.Desktop, Mode: TaskbarModes.Parse(s.Mode), Argb: TaskbarColor.Parse(s.Color));
	}

	public static TaskbarAppearance Resolve(TaskbarMode mode, uint argb, uint? cover, double beat)
	{
		switch (mode)
		{
		case TaskbarMode.Album:
		{
			uint argb2;
			if (cover.HasValue)
			{
				uint valueOrDefault = cover.GetValueOrDefault();
				argb2 = TaskbarColor.WithAlpha(valueOrDefault, TaskbarColor.A(argb));
			}
			else
			{
				argb2 = argb;
			}
			return new TaskbarAppearance(TaskbarMode.Blur, argb2);
		}
		case TaskbarMode.Beat:
			return new TaskbarAppearance(TaskbarMode.Blur, Pulse(argb, beat));
		case TaskbarMode.Opaque:
			return new TaskbarAppearance(TaskbarMode.Opaque, TaskbarColor.WithAlpha(argb, byte.MaxValue));
		default:
			return new TaskbarAppearance(mode, argb);
		}
	}

	public static uint Pulse(uint argb, double level)
	{
		level = (double.IsFinite(level) ? Math.Clamp(level, 0.0, 1.0) : 0.0);
		byte b = TaskbarColor.A(argb);
		return TaskbarColor.WithAlpha(argb, (byte)Math.Round((double)(int)b + (double)(255 - b) * 0.3 * level));
	}

	public static double EaseInOut(double t)
	{
		t = Math.Clamp(t, 0.0, 1.0);
		double num = 0.0;
		double num2 = 1.0;
		double num3 = t;
		for (int i = 0; i < 24; i++)
		{
			double num4 = Bez(num3, 0.42, 0.58) - t;
			if (Math.Abs(num4) < 1E-06)
			{
				break;
			}
			if (num4 > 0.0)
			{
				num2 = num3;
			}
			else
			{
				num = num3;
			}
			num3 = (num + num2) / 2.0;
		}
		return Bez(num3, 0.0, 1.0);
		static double Bez(double u, double p1, double p2)
		{
			return 3.0 * (1.0 - u) * (1.0 - u) * u * p1 + 3.0 * (1.0 - u) * u * u * p2 + u * u * u;
		}
	}

	public static uint Mix(uint from, uint to, double t)
	{
		t = Math.Clamp(t, 0.0, 1.0);
		return TaskbarColor.From(Ch(24), Ch(16), Ch(8), Ch(0));
		byte Ch(int shift)
		{
			return (byte)Math.Round((double)((from >> shift) & 0xFF) + ((double)((to >> shift) & 0xFF) - (double)((from >> shift) & 0xFF)) * t);
		}
	}
}
