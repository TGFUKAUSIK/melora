using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Ipc;

public sealed class Coalescer<T>
{
	public const int IntervalMs = 33;

	private readonly Dictionary<string, long> sentAt = new Dictionary<string, long>();

	private readonly List<(string Key, T Item)> held = new List<(string, T)>();

	public bool Holding => held.Count > 0;

	public IReadOnlyList<T> Offer(string key, T item, long nowMs)
	{
		int num = held.FindIndex(((string Key, T Item) h) => h.Key == key);
		if (num >= 0)
		{
			held[num] = (key, item);
			return Array.Empty<T>();
		}
		if (sentAt.TryGetValue(key, out var value) && nowMs - value < 33)
		{
			held.Add((key, item));
			return Array.Empty<T>();
		}
		IReadOnlyList<T> readOnlyList = Flush(nowMs);
		sentAt[key] = nowMs;
		IReadOnlyList<T> readOnlyList2 = readOnlyList;
		int num2 = 0;
		T[] array = new T[1 + readOnlyList2.Count];
		foreach (T item2 in readOnlyList2)
		{
			array[num2] = item2;
			num2++;
		}
		array[num2] = item;
		return new global::_003C_003Ez__ReadOnlyArray<T>(array);
	}

	public IReadOnlyList<T> Flush(long nowMs)
	{
		if (held.Count == 0)
		{
			return Array.Empty<T>();
		}
		List<T> result = held.Select<(string, T), T>(((string Key, T Item) h) => h.Item).ToList();
		foreach (var item in held)
		{
			sentAt[item.Key] = nowMs;
		}
		held.Clear();
		return result;
	}

	public IReadOnlyList<T> Due(long nowMs)
	{
		if (held.Count == 0)
		{
			return Array.Empty<T>();
		}
		List<T> list = new List<T>();
		int num = 0;
		while (num < held.Count)
		{
			var (key, item) = held[num];
			if (!sentAt.TryGetValue(key, out var value) || nowMs - value >= 33)
			{
				list.Add(item);
				sentAt[key] = nowMs;
				held.RemoveAt(num);
			}
			else
			{
				num++;
			}
		}
		return list;
	}
}
