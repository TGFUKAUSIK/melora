using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Melora.Diagnostics;

public static class UiStalls
{
	public const double LimitMs = 100.0;

	private const int SaidInFull = 5;

	private const int ThenEvery = 50;

	private static int watched;

	[ThreadStatic]
	private static int depth;

	[ThreadStatic]
	private static (string Name, double Ms)? slowest;

	[ThreadStatic]
	private static long waited;

	[ThreadStatic]
	private static long[]? waitedAt;

	private static readonly Dictionary<string, int> said = new Dictionary<string, int>(StringComparer.Ordinal);

	public static void WatchThisThread()
	{
		watched = Environment.CurrentManagedThreadId;
	}

	public static long Begin()
	{
		if (watched == 0 || Environment.CurrentManagedThreadId != watched)
		{
			return 0L;
		}
		if (waitedAt == null)
		{
			waitedAt = new long[16];
		}
		if (depth == waitedAt.Length)
		{
			Array.Resize(ref waitedAt, depth * 2);
		}
		waitedAt[depth++] = waited;
		return Stopwatch.GetTimestamp();
	}

	public static T Modal<T>(Func<T> loop)
	{
		long timestamp = Stopwatch.GetTimestamp();
		try
		{
			return loop();
		}
		finally
		{
			if (watched != 0 && Environment.CurrentManagedThreadId == watched)
			{
				waited += Stopwatch.GetTimestamp() - timestamp;
			}
		}
	}

	public static void End(long start, string what)
	{
		End(start, (string w) => w, what);
	}

	public static void End<T>(long start, Func<T, string> describe, T arg)
	{
		if (start == 0L)
		{
			return;
		}
		depth--;
		long num = waited - waitedAt[depth];
		double totalMilliseconds = Stopwatch.GetElapsedTime(start + num).TotalMilliseconds;
		if (totalMilliseconds < 100.0)
		{
			if (depth == 0)
			{
				slowest = null;
			}
			return;
		}
		string text;
		try
		{
			text = describe(arg);
		}
		catch (Exception)
		{
			text = "?";
		}
		if (depth > 0)
		{
			(string, double) valueOrDefault = slowest.GetValueOrDefault();
			if (!slowest.HasValue)
			{
				valueOrDefault = (text, totalMilliseconds);
				slowest = valueOrDefault;
			}
			return;
		}
		(string, double)? tuple = slowest;
		slowest = null;
		if (tuple.HasValue)
		{
			(string, double) valueOrDefault2 = tuple.GetValueOrDefault();
			if (valueOrDefault2.Item1 != text)
			{
				Say(valueOrDefault2.Item1, valueOrDefault2.Item2, (totalMilliseconds - valueOrDefault2.Item2 >= 20.0) ? $" ({totalMilliseconds:F0} ms in all, in {text})" : "");
				return;
			}
		}
		Say(text, totalMilliseconds, "");
	}

	private static void Say(string name, double ms, string extra)
	{
		int num = said.GetValueOrDefault(name) + 1;
		said[name] = num;
		if (num <= 5 || num % 50 == 0)
		{
			Log.Warn($"slow: {name} {ms:F0} ms{extra}{((num > 5) ? $" ({num} times now)" : "")}");
		}
	}

	public static string StepName(object? state)
	{
		if (!(state is Delegate obj))
		{
			return "an awaited step";
		}
		Type type = obj.Target?.GetType();
		Type obj2 = (((object)type != null && type.IsGenericType) ? type.GetGenericArguments()[^1] : type);
		string text = obj2?.Name ?? obj.Method.Name;
		int num = text.IndexOf('<');
		int num2 = text.IndexOf('>');
		if (num >= 0 && num2 > num + 1)
		{
			string text2 = text;
			int num3 = num + 1;
			text = text2.Substring(num3, num2 - num3);
		}
		string text3 = obj2?.DeclaringType?.Name;
		return "an awaited step in " + ((text3 != null) ? (text3 + ".") : "") + text;
	}
}
