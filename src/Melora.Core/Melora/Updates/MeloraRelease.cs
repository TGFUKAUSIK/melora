using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Melora.Updates;

public sealed record MeloraRelease
{
	public sealed record Highlight([property: JsonPropertyName("symbol")] string Symbol, [property: JsonPropertyName("title")] string Title, [property: JsonPropertyName("text")] string Text);

	[JsonPropertyName("version")]
	public string Version { get; init; } = "0";

	[JsonPropertyName("build")]
	public int Build { get; init; }

	[JsonPropertyName("date")]
	public string? Date { get; init; }

	[JsonPropertyName("url")]
	public string? Url { get; init; }

	[JsonPropertyName("size")]
	public long? Size { get; init; }

	[JsonPropertyName("sha256")]
	public string? Sha256 { get; init; }

	[JsonPropertyName("minimumSystem")]
	public string? MinimumSystem { get; init; }

	[JsonPropertyName("highlights")]
	public List<Highlight> Highlights { get; init; } = new List<Highlight>();

	[JsonPropertyName("added")]
	public List<string> Added { get; init; } = new List<string>();

	[JsonPropertyName("fixed")]
	public List<string>? Fixed { get; init; }

	[JsonIgnore]
	public IEnumerable<string> Changes => Added.Concat((Fixed ?? new List<string>()).Select((string f) => "Fixed: " + f));

	public const string Changelog = "https://github.com/TGFUKAUSIK/melora/releases";

	public static MeloraRelease? Parse(string json)
	{
		try
		{
			return JsonSerializer.Deserialize(json, ReleaseJson.Default.MeloraRelease);
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static MeloraRelease? Bundled()
	{
		string path = Path.Combine(AppContext.BaseDirectory, "Assets", "WhatsNew.json");
		if (!File.Exists(path))
		{
			return null;
		}
		return Parse(File.ReadAllText(path));
	}

	public static bool JustUpdated(string? lastRun, string current, bool welcomed)
	{
		if (lastRun == null)
		{
			return welcomed;
		}
		return Compare(lastRun, current) < 0;
	}

	public static bool ShowsWhatsNew(string? lastRun, string current, bool welcomed, MeloraRelease? release)
	{
		if (release == null || release.Version != current)
		{
			return false;
		}
		if (lastRun != null && Minor(lastRun) == Minor(current) && lastRun != current)
		{
			List<string> added = release.Added;
			if (added == null || added.Count <= 0)
			{
				return false;
			}
		}
		return JustUpdated(lastRun, current, welcomed);
		static string Minor(string v)
		{
			return string.Join('.', v.Split('.', StringSplitOptions.RemoveEmptyEntries).Take(2));
		}
	}

	public bool RunsOn(Version system)
	{
		if (!string.IsNullOrWhiteSpace(MinimumSystem))
		{
			return Compare(MinimumSystem, $"{system.Major}.{system.Minor}.{Math.Max(system.Build, 0)}") <= 0;
		}
		return true;
	}

	public static int Compare(string a, string b)
	{
		int[] array = Parts(a);
		int[] array2 = Parts(b);
		for (int i = 0; i < Math.Max(array.Length, array2.Length); i++)
		{
			int num = ((i < array.Length) ? array[i] : 0).CompareTo((i < array2.Length) ? array2[i] : 0);
			if (num != 0)
			{
				return num;
			}
		}
		return 0;
		static int[] Parts(string v)
		{
			int result;
			return (from p in v.Split((ReadOnlySpan<char>)new char[2] { '.', '-' })
				select int.TryParse(p, out result) ? result : 0).ToArray();
		}
	}

	[CompilerGenerated]
	private MeloraRelease(MeloraRelease original)
	{
		Version = original.Version;
		Build = original.Build;
		Date = original.Date;
		Url = original.Url;
		Size = original.Size;
		Sha256 = original.Sha256;
		MinimumSystem = original.MinimumSystem;
		Highlights = original.Highlights;
		Added = original.Added;
		Fixed = original.Fixed;
	}

	public MeloraRelease()
	{
	}
}
