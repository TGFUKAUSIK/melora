using System;
using System.Collections.Generic;

namespace Melora.Wallpapers;

public sealed class KeptPictures<T>(int most = 12, long budget = 33554432L, int least = 3) where T : class
{
	public const long DefaultBudget = 33554432L;

	private readonly Dictionary<string, (T Item, long Bytes)> items = new Dictionary<string, (T, long)>();

	private readonly List<string> order = new List<string>();

	public int Count => order.Count;

	public long Bytes { get; private set; }

	public IReadOnlyList<string> Order => order;

	public bool Contains(string id)
	{
		return items.ContainsKey(id);
	}

	public T? Get(string id)
	{
		if (!items.TryGetValue(id, out (T, long) value))
		{
			return null;
		}
		return value.Item1;
	}

	public bool Touch(string id)
	{
		if (!items.ContainsKey(id))
		{
			return false;
		}
		order.Remove(id);
		order.Add(id);
		return true;
	}

	public List<string> Add(string id, T item, long bytes)
	{
		if (items.Remove(id, out (T, long) value))
		{
			order.Remove(id);
			Bytes -= value.Item2;
		}
		items[id] = (item, Math.Max(0L, bytes));
		order.Add(id);
		Bytes += Math.Max(0L, bytes);
		List<string> list = new List<string>();
		while (order.Count > Math.Max(1, most) || (Bytes > budget && order.Count > Math.Max(1, least)))
		{
			string text = order[0];
			order.RemoveAt(0);
			if (items.Remove(text, out (T, long) value2))
			{
				Bytes -= value2.Item2;
			}
			list.Add(text);
		}
		return list;
	}

	public void Clear()
	{
		items.Clear();
		order.Clear();
		Bytes = 0L;
	}
}
