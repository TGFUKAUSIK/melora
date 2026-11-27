using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Melora.Diagnostics;

namespace Melora.App;

internal static class Guard
{
	private static readonly Dictionary<string, int> failures = new Dictionary<string, int>();

	private const int SaidInFull = 3;

	private const int ThenEvery = 100;

	public static bool Run(string what, Action action)
	{
		long start = UiStalls.Begin();
		try
		{
			action();
			return true;
		}
		catch (Exception e)
		{
			Failed(what, e);
			return false;
		}
		finally
		{
			UiStalls.End(start, what);
		}
	}

	public static Task RunAsync(string what, Func<Task> work)
	{
		long start = UiStalls.Begin();
		try
		{
			return Awaited(what, work());
		}
		catch (Exception e)
		{
			Failed(what, e);
			return Task.CompletedTask;
		}
		finally
		{
			UiStalls.End(start, what);
		}
	}

	private static async Task Awaited(string what, Task task)
	{
		try
		{
			await task;
		}
		catch (Exception e)
		{
			Failed(what, e);
		}
	}

	private static void Failed(string what, Exception e)
	{
		string key = $"{what}|{e.GetType().Name}|{e.StackTrace?.Split('\n').FirstOrDefault()}";
		int num;
		lock (failures)
		{
			num = (failures[key] = failures.GetValueOrDefault(key) + 1);
		}
		if (num > 3 && num % 100 != 0)
		{
			return;
		}
		Log.Error(what + " (carried on" + ((num > 3) ? $", {num} times now" : "") + ")", e);
		string stackTrace = e.StackTrace;
		if (stackTrace != null)
		{
			Log.Info(string.Join(" | ", from l in stackTrace.Split('\n').Take(4)
				select l.Trim()));
		}
	}
}
