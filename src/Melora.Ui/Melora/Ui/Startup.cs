using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.UI.Xaml.Media;
using Melora.Diagnostics;

namespace Melora.Ui;

internal static class Startup
{
	private static readonly DateTime processStart = Process.GetCurrentProcess().StartTime;

	private static readonly List<(string Step, double Ms)> marks = new List<(string, double)>();

	private static bool told;

	public static double Now => (DateTime.Now - processStart).TotalMilliseconds;

	public static IReadOnlyList<(string Step, double Ms)> Marks => marks;

	public static void Mark(string step)
	{
		marks.Add((step, Now));
	}

	public static string Line()
	{
		return string.Join(", ", marks.Select<(string, double), string>(((string Step, double Ms) m) => $"{m.Step} {m.Ms:F0}"));
	}

	public static void FirstFrame(string window)
	{
		if (!told)
		{
			told = true;
			Mark("frame");
			Log.Info($"ui: {window}'s first frame {Now:F0} ms after the process started ({Line()})");
		}
	}

	public static void WatchFirstFrame(string window)
	{
		if (!told)
		{
			NextFrame(delegate
			{
				FirstFrame(window);
			});
		}
	}

	public static void NextFrame(Action then)
	{
		EventHandler<object> h = null;
		h = delegate
		{
			CompositionTarget.Rendering -= h;
			then();
		};
		CompositionTarget.Rendering += h;
	}
}
