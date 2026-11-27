using System;
using System.Collections.Generic;
using System.Linq;

namespace Melora.Settings;

public sealed class SettingsIndex
{
	private sealed record Item(string Text, string Compact, string[] Words, string? Row, bool Title);

	private readonly (SettingsSearch.Place Place, Item[] Items)[] places;

	public SettingsIndex(Func<string, string> text, IEnumerable<string> keys)
	{
		string[] all = keys.ToArray();
		places = SettingsSearch.Places.Select(delegate(SettingsSearch.Place p)
		{
			List<Item> list = new List<Item> { Make(text(p.TitleKey), null, title: true) };
			string[] array = all;
			foreach (string key in array)
			{
				if (!(key == p.TitleKey) && p.Prefixes.Any((string x) => key.StartsWith(x, StringComparison.Ordinal)))
				{
					string text2 = text(key);
					if (SettingsSearch.IsLabel(key, text2))
					{
						list.Add(Make(text2, key, title: false));
					}
				}
			}
			SettingsSearch.Term[] terms = p.Terms;
			foreach (SettingsSearch.Term term in terms)
			{
				list.Add(Make(term.Words, term.Row, title: false));
			}
			return (p: p, list.ToArray());
		}).ToArray();
	}

	private static Item Make(string text, string? row, bool title)
	{
		string text2 = SettingsSearch.Normalize(text);
		return new Item(text2, text2.Replace(" ", "", StringComparison.Ordinal), text2.Split(' ', StringSplitOptions.RemoveEmptyEntries), row, title);
	}

	private static int Score(Item item, string word)
	{
		int num = 0;
		string[] words = item.Words;
		foreach (string text in words)
		{
			if (text == word)
			{
				return 3;
			}
			if (text.StartsWith(word, StringComparison.Ordinal))
			{
				num = 2;
			}
		}
		if (num <= 0)
		{
			return item.Compact.Contains(word, StringComparison.Ordinal) ? 1 : 0;
		}
		return num;
	}

	public IReadOnlyList<SettingsSearch.Hit> Find(string query)
	{
		string[] array = SettingsSearch.Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct()
			.ToArray();
		if (array.Length == 0)
		{
			return Array.Empty<SettingsSearch.Hit>();
		}
		string phrase = string.Join(' ', array);
		List<(SettingsSearch.Hit Hit, int Tier, int Total, int Order)> list = new List<(SettingsSearch.Hit Hit, int Tier, int Total, int Order)>();
		for (int i = 0; i < places.Length; i++)
		{
			(SettingsSearch.Place, Item[]) tuple = places[i];
			SettingsSearch.Place item = tuple.Item1;
			Item[] items = tuple.Item2;
			int[] source = array.Select((string w) => items.Max((Item item3) => Score(item3, w))).ToArray();
			if (source.Any((int b) => b == 0))
			{
				continue;
			}
			Item title = items[0];
			bool[] inTitle = array.Select((string w) => Score(title, w) > 0).ToArray();
			bool flag = inTitle.All((bool x) => x);
			string row = null;
			if (!flag)
			{
				string[] source2 = array.Where((string _, int k) => !inTitle[k]).ToArray();
				(int, int, int, int) other = (0, 0, 0, int.MinValue);
				Item[] array2 = items;
				foreach (Item it in array2)
				{
					if (it.Row != null && !it.Title)
					{
						int[] source3 = source2.Select((string w) => Score(it, w)).ToArray();
						(int, int, int, int) tuple2 = (source3.Count((int x) => x > 0), source3.Sum(), array.Sum((string w) => Score(it, w)), -it.Words.Length);
						if (tuple2.Item1 > 0 && tuple2.CompareTo(other) > 0)
						{
							(int, int, int, int) tuple3 = tuple2;
							row = it.Row;
							other = tuple3;
						}
					}
				}
			}
			int item2 = ((!flag) ? (items.Any((Item item3) => !item3.Title && item3.Text == phrase) ? 1 : (items.Any((Item item3) => !item3.Title && item3.Text.StartsWith(phrase, StringComparison.Ordinal)) ? 2 : 3)) : 0);
			list.Add((Hit: new SettingsSearch.Hit(item.Id, row), Tier: item2, Total: source.Sum(), Order: i));
		}
		List<SettingsSearch.Hit> list2 = new List<SettingsSearch.Hit>();
		list2.AddRange(from f in list
			orderby f.Tier, f.Total descending, f.Order
			select f.Hit);
		return new _003C_003Ez__ReadOnlyList<SettingsSearch.Hit>(list2);
	}
}
