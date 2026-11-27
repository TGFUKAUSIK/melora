using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Melora.Audio;

public sealed class DuckFile(string path)
{
	public static string DefaultFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Melora", "timer-duck.json");

	public string Path => path;

	public (IReadOnlyList<DuckedApp> Apps, DateTimeOffset At) Read()
	{
		try
		{
			if (!File.Exists(path))
			{
				return (Apps: Array.Empty<DuckedApp>(), At: DateTimeOffset.MinValue);
			}
			SavedDuck savedDuck = JsonSerializer.Deserialize(File.ReadAllText(path), DuckJson.Default.SavedDuck);
			(List<DuckedApp>, DateTimeOffset) tuple = ((savedDuck == null) ? (new List<DuckedApp>(), DateTimeOffset.MinValue) : (savedDuck.Apps.Where((DuckedApp a) => !string.IsNullOrEmpty(a.Key)).ToList(), savedDuck.At));
			return (Apps: tuple.Item1, At: tuple.Item2);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			return (Apps: Array.Empty<DuckedApp>(), At: DateTimeOffset.MinValue);
		}
	}

	public void Write(IReadOnlyList<DuckedApp> apps, DateTimeOffset at)
	{
		try
		{
			if (apps.Count == 0)
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			else
			{
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
				string text = path + ".tmp";
				File.WriteAllText(text, JsonSerializer.Serialize(new SavedDuck(at, apps.ToList()), DuckJson.Default.SavedDuck));
				File.Move(text, path, overwrite: true);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}
}
