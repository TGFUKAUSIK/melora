using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Melora.Keys;

public sealed record KeySet(string Id, string Name, string Detail, string Symbol, KeyProfile? Made, string? Folder, string? Credit = null)
{
	public static readonly IReadOnlyList<KeySet> MadeSets = new global::_003C_003Ez__ReadOnlyArray<KeySet>(new KeySet[2]
	{
		new KeySet("thocky", "Thocky", "Deep, full", "circle.fill", KeyProfile.Thocky, null),
		new KeySet("clicky", "Clicky", "Crisp click", "sparkles", KeyProfile.Clicky, null)
	});

	public static IReadOnlyList<KeySet> Recorded(params string?[] roots)
	{
		List<KeySet> list = new List<KeySet>();
		foreach (string text in roots)
		{
			if (text == null || !Directory.Exists(text))
			{
				continue;
			}
			foreach (string item in Directory.GetDirectories(text).OrderBy<string, string>((string d) => Path.GetFileName(d), StringComparer.Ordinal))
			{
				try
				{
					using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(item, "set.json")));
					JsonElement rootElement = jsonDocument.RootElement;
					list.Add(new KeySet("recorded:" + Path.GetFileName(item), rootElement.GetProperty("name").GetString() ?? "", rootElement.GetProperty("detail").GetString() ?? "", "keyboard.fill", null, item, rootElement.TryGetProperty("credit", out var value) ? value.GetString() : null));
				}
				catch (Exception ex) when (((ex is IOException || ex is JsonException || ex is KeyNotFoundException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
		return list;
	}

	public static IReadOnlyList<KeySet> All(IReadOnlyList<KeySet> recorded)
	{
		IReadOnlyList<KeySet> madeSets = MadeSets;
		int num = 0;
		KeySet[] array = new KeySet[recorded.Count + madeSets.Count];
		foreach (KeySet item in recorded)
		{
			array[num] = item;
			num++;
		}
		foreach (KeySet item2 in madeSets)
		{
			array[num] = item2;
			num++;
		}
		return new global::_003C_003Ez__ReadOnlyArray<KeySet>(array);
	}

	public static KeySet Find(string? id, IReadOnlyList<KeySet> all)
	{
		return all.FirstOrDefault((KeySet s) => s.Id == id) ?? MadeSets[0];
	}

	[CompilerGenerated]
	private KeySet(KeySet original)
	{
		Id = original.Id;
		Name = original.Name;
		Detail = original.Detail;
		Symbol = original.Symbol;
		Made = original.Made;
		Folder = original.Folder;
		Credit = original.Credit;
	}
}
