using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Melora.Diagnostics;

namespace Melora.Island;

public sealed class LeyShelf
{
	private static readonly StringComparer Same = StringComparer.OrdinalIgnoreCase;

	private readonly string? file;

	private readonly Func<string, bool> exists;

	private readonly List<string> files;

	public static string DefaultFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Melora", "ley.txt");

	public IReadOnlyList<string> Files => files;

	public event Action? Changed;

	public LeyShelf(string? file, Func<string, bool>? exists = null)
	{
		this.file = file;
		this.exists = exists ?? ((Func<string, bool>)((string p) => File.Exists(p) || Directory.Exists(p)));
		files = Load().Where(this.exists).Distinct<string>(Same).ToList();
	}

	public bool Add(IEnumerable<string> paths)
	{
		List<string> list = new List<string>();
		foreach (string path in paths)
		{
			string text = Normal(path);
			if (text.Length != 0 && !files.Contains<string>(text, Same) && !list.Contains<string>(text, Same))
			{
				list.Add(text);
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		files.InsertRange(0, list);
		Save();
		this.Changed?.Invoke();
		return true;
	}

	public void Remove(string path)
	{
		if (files.RemoveAll((string f) => Same.Equals(f, path)) != 0)
		{
			Save();
			this.Changed?.Invoke();
		}
	}

	public void Clear()
	{
		if (files.Count != 0)
		{
			files.Clear();
			Save();
			this.Changed?.Invoke();
		}
	}

	public void Refresh()
	{
		if (files.RemoveAll((string f) => !exists(f)) != 0)
		{
			Save();
			this.Changed?.Invoke();
		}
	}

	public static string NameOf(string path)
	{
		string text = path.TrimEnd('\\', '/');
		string fileName = Path.GetFileName(text);
		if (fileName.Length <= 0)
		{
			return text;
		}
		return fileName;
	}

	private static string Normal(string path)
	{
		string text = path.Trim();
		if (text.Length == 0)
		{
			return "";
		}
		try
		{
			return Path.GetFullPath(text);
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) ? 1 : 0) != 0)
		{
			return "";
		}
	}

	private IEnumerable<string> Load()
	{
		if (file == null)
		{
			return Array.Empty<string>();
		}
		try
		{
			return File.Exists(file) ? (from l in File.ReadAllLines(file)
				where l.Trim().Length > 0
				select l.Trim()).ToList() : new List<string>();
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Warn("ley: the list wasn't read (" + ex.Message + ")");
			return Array.Empty<string>();
		}
	}

	private void Save()
	{
		if (file == null)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(file));
			string text = file + ".new";
			File.WriteAllLines(text, files);
			File.Move(text, file, overwrite: true);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Warn("ley: the list wasn't kept (" + ex.Message + ")");
		}
	}
}
