using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Melora.Displays;

public static class DisplayChoice
{
	public const string Main = "primary";

	public const string Mouse = "cursor";

	public const string All = "all";

	public const string WithIsland = "island";

	public static bool IsMonitor(string? choice)
	{
		bool flag = !string.IsNullOrEmpty(choice);
		if (flag)
		{
			bool flag2;
			switch (choice)
			{
			case "primary":
			case "cursor":
			case "all":
			case "island":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = !flag2;
		}
		return flag;
	}

	private static bool Same(string a, string b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	public static string ValueOf(DisplayInfo d)
	{
		if (d.Key.Length <= 0)
		{
			return d.Id;
		}
		return d.Key;
	}

	public static DisplayInfo? Find(string? value, IReadOnlyList<DisplayInfo> displays)
	{
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}
		DisplayInfo displayInfo = displays.FirstOrDefault((DisplayInfo x) => Same(x.Id, value)) ?? displays.FirstOrDefault((DisplayInfo x) => x.Key.Length > 0 && Same(x.Key, value));
		if (displayInfo != null)
		{
			return displayInfo;
		}
		string model = ModelOf(value);
		if (model.Length == 0)
		{
			return null;
		}
		List<DisplayInfo> list = displays.Where((DisplayInfo x) => Same(ModelOf(x.Key), model)).ToList();
		if (list.Count != 1)
		{
			return null;
		}
		return list[0];
	}

	public static string ModelOf(string key)
	{
		string[] array = key.Split('#');
		if (array.Length < 3 || !array[0].EndsWith("DISPLAY", StringComparison.OrdinalIgnoreCase) || array[1].Length <= 0)
		{
			return "";
		}
		return array[1];
	}

	public static IReadOnlyList<string> Resolve(string? choice, IReadOnlyList<DisplayInfo> displays, string? underPointer = null, IReadOnlyList<string>? island = null)
	{
		if (displays.Count == 0)
		{
			return Array.Empty<string>();
		}
		string main = (displays.FirstOrDefault((DisplayInfo d) => d.Main) ?? displays[0]).Id;
		switch (choice)
		{
		case "all":
		{
			List<string> list = new List<string>();
			list.Add(main);
			list.AddRange(from d in displays
				where !Same(d.Id, main)
				select d.Id);
			return new _003C_003Ez__ReadOnlyList<string>(list);
		}
		case "cursor":
			return new _003C_003Ez__ReadOnlySingleElementList<string>(Known(underPointer) ?? main);
		case "island":
		{
			List<string> list2 = (island ?? Array.Empty<string>()).Select(Known).OfType<string>().Distinct<string>(StringComparer.OrdinalIgnoreCase)
				.ToList();
			if (list2.Count <= 0)
			{
				int num = 1;
				List<string> list3 = new List<string>(num);
				CollectionsMarshal.SetCount(list3, num);
				CollectionsMarshal.AsSpan(list3)[0] = main;
				return list3;
			}
			return list2;
		}
		default:
			return new _003C_003Ez__ReadOnlySingleElementList<string>(Known(choice) ?? main);
		}
		string? Known(string? id)
		{
			return Find(id, displays)?.Id;
		}
	}

	public static IReadOnlyList<DisplayInfo> Ordered(IEnumerable<DisplayInfo> displays)
	{
		return (from d in displays
			orderby d.Left, d.Top
			select d).ThenBy<DisplayInfo, string>((DisplayInfo d) => d.Id, StringComparer.OrdinalIgnoreCase).ToList();
	}

	public static IReadOnlyList<string> Labels(IReadOnlyList<DisplayInfo> ordered, string builtIn, string numbered)
	{
		List<string> names = ordered.Select(delegate(DisplayInfo d, int i)
		{
			string text = d.Name.Trim();
			return (text == null || text.Length <= 0) ? ((!d.BuiltIn) ? string.Format(numbered, i + 1) : builtIn) : text;
		}).ToList();
		return names.Select((string n, int i) => (names.Count((string x) => x == n) > 1) ? $"{n} ({i + 1})" : n).ToList();
	}

	public static bool SameList(IReadOnlyList<DisplayInfo>? a, IReadOnlyList<DisplayInfo>? b)
	{
		if (a != null && b != null)
		{
			return a.SequenceEqual(b);
		}
		return false;
	}
}
