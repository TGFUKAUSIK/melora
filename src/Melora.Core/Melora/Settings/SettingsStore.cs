using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using Melora.Diagnostics;

namespace Melora.Settings;

public sealed class SettingsStore
{
	private readonly string path;

	private readonly bool readOnly;

	public MeloraSettings Current { get; private set; } = new MeloraSettings();

	public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Melora", "settings.json");

	public SettingsStore(string path, bool readOnly = false)
	{
		this.path = path;
		this.readOnly = readOnly;
	}

	public MeloraSettings Load()
	{
		try
		{
			if (File.Exists(path))
			{
				Current = JsonSerializer.Deserialize(File.ReadAllText(path), SettingsJson.Default.MeloraSettings) ?? new MeloraSettings();
			}
		}
		catch (JsonException)
		{
			if (!readOnly)
			{
				File.Copy(path, path + ".bad", overwrite: true);
			}
			Current = new MeloraSettings();
		}
		Current.UpgradeOldKeys();
		Performance.Use(Current);
		return Current;
	}

	public void Replace(MeloraSettings s, bool save = true)
	{
		Current = s;
		Performance.Use(s);
		if (save)
		{
			Save();
		}
	}

	public bool Save()
	{
		if (readOnly)
		{
			return true;
		}
		string sourceFileName = path + ".tmp";
		int num = 1;
		while (true)
		{
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				File.WriteAllText(sourceFileName, JsonSerializer.Serialize(Current, SettingsJson.Default.MeloraSettings));
				File.Move(sourceFileName, path, overwrite: true);
				return true;
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				if (num >= 3)
				{
					Log.Warn("settings: not saved (" + ex.Message + ")");
					return false;
				}
				Thread.Sleep(40);
			}
			num++;
		}
	}
}
