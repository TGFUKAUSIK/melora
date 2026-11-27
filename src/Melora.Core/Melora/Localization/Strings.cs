using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;

namespace Melora.Localization;

public static class Strings
{
	private static readonly Dictionary<string, Dictionary<string, string>> tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

	private static string[]? keys;

	public static string Get(string key, CultureInfo? culture = null)
	{
		CultureInfo cultureInfo = culture ?? CultureInfo.CurrentUICulture;
		while (true)
		{
			Dictionary<string, string> dictionary = Table(cultureInfo.Name);
			if (dictionary != null && dictionary.TryGetValue(key, out var value))
			{
				return value;
			}
			if (cultureInfo.Equals(CultureInfo.InvariantCulture))
			{
				break;
			}
			cultureInfo = cultureInfo.Parent;
		}
		Dictionary<string, string> dictionary2 = Table("en-US");
		if (dictionary2 == null || !dictionary2.TryGetValue(key, out var value2))
		{
			return key;
		}
		return value2;
	}

	public static string Format(string key, params object[] args)
	{
		return string.Format(CultureInfo.CurrentCulture, Get(key), args);
	}

	public static IReadOnlyList<string> Keys()
	{
		lock (tables)
		{
			if (keys != null)
			{
				return keys;
			}
			Assembly assembly = typeof(Strings).Assembly;
			using Stream stream = assembly.GetManifestResourceStream("Melora.Strings.en-US\\Resources.resw") ?? assembly.GetManifestResourceStream("Melora.Strings.en-US/Resources.resw");
			keys = ((stream == null) ? Array.Empty<string>() : (from d in XDocument.Load(stream).Root.Elements("data")
				select (string?)d.Attribute("name")).ToArray());
			return keys;
		}
	}

	private static Dictionary<string, string>? Table(string culture)
	{
		if (culture.Length == 0)
		{
			return null;
		}
		lock (tables)
		{
			if (tables.TryGetValue(culture, out Dictionary<string, string> value))
			{
				return value;
			}
			Assembly assembly = typeof(Strings).Assembly;
			using Stream stream = assembly.GetManifestResourceStream("Melora.Strings." + culture + "\\Resources.resw") ?? assembly.GetManifestResourceStream("Melora.Strings." + culture + "/Resources.resw");
			Dictionary<string, string> dictionary = null;
			if (stream != null)
			{
				dictionary = XDocument.Load(stream).Root.Elements("data").ToDictionary((XElement d) => (string?)d.Attribute("name"), (XElement d) => ((string?)d.Element("value")) ?? "");
			}
			tables[culture] = dictionary;
			return dictionary;
		}
	}

	internal static IEnumerable<string> Cultures()
	{
		return from n in typeof(Strings).Assembly.GetManifestResourceNames()
			where n.StartsWith("Melora.Strings.", StringComparison.Ordinal)
			select n.Substring("Melora.Strings.".Length).Split((ReadOnlySpan<char>)new char[2] { '\\', '/' })[0];
	}
}
