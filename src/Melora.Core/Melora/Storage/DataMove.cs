using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Melora.Storage;

public static class DataMove
{
	public enum Entry
	{
		None,
		File,
		Folder
	}

	public interface IDisk
	{
		Entry Kind(string path);

		IEnumerable<string> Children(string folder);

		DateTime WrittenUtc(string path);
	}

	public enum Op
	{
		MoveFolder,
		MoveFile,
		ReplaceFile,
		DeleteFile,
		RemoveEmptyFolder
	}

	public sealed record Step(Op Op, string From, string To = "");

	public sealed record Result(IReadOnlyList<Step> Done, IReadOnlyList<(Step Step, string Why)> Failed)
	{
		public bool Moved => Done.Any(delegate(Step s)
		{
			Op op = s.Op;
			return (uint)op <= 3u;
		});

		public override string ToString()
		{
			if (Done.Count != 0 || Failed.Count != 0)
			{
				return $"{Done.Count((Step s) => s.Op != Op.RemoveEmptyFolder)} step(s) done" + ((Failed.Count == 0) ? "" : $", {Failed.Count} left for the next start ({string.Join("; ", from f in Failed.Take(3)
					select Path.GetFileName(f.Step.From) + ": " + f.Why)})");
			}
			return "nothing to bring over";
		}
	}

	public sealed class RealDisk : IDisk
	{
		public static readonly RealDisk Instance = new RealDisk();

		public Entry Kind(string path)
		{
			if (!Directory.Exists(path))
			{
				if (!File.Exists(path))
				{
					return Entry.None;
				}
				return Entry.File;
			}
			return Entry.Folder;
		}

		public IEnumerable<string> Children(string folder)
		{
			return Directory.EnumerateFileSystemEntries(folder);
		}

		public DateTime WrittenUtc(string path)
		{
			return File.GetLastWriteTimeUtc(path);
		}
	}

	public static bool KeepsBoth(string item)
	{
		switch (item)
		{
		case "KeySounds":
		case "LockScreen":
		case "logs":
			return true;
		default:
			return false;
		}
	}

	public static IReadOnlyList<Step> Plan(string oldRoot, string root, IEnumerable<string> items, IDisk disk)
	{
		List<Step> list = new List<Step>();
		HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in items)
		{
			Bring(Path.Combine(oldRoot, item), Path.Combine(root, item), KeepsBoth(item), disk, list, taken);
		}
		return list;
	}

	private static void Bring(string from, string to, bool keepBoth, IDisk disk, List<Step> steps, HashSet<string> taken)
	{
		Entry entry = disk.Kind(from);
		if (entry == Entry.None)
		{
			return;
		}
		Entry entry2 = (taken.Contains(to) ? Entry.File : disk.Kind(to));
		if (entry2 == Entry.None)
		{
			steps.Add(new Step((entry != Entry.Folder) ? Op.MoveFile : Op.MoveFolder, from, to));
			taken.Add(to);
		}
		else if (entry == Entry.Folder && entry2 == Entry.Folder && !taken.Contains(to))
		{
			foreach (string item in disk.Children(from).OrderBy<string, string>((string c) => c, StringComparer.OrdinalIgnoreCase))
			{
				Bring(item, Path.Combine(to, Path.GetFileName(item)), keepBoth, disk, steps, taken);
			}
			steps.Add(new Step(Op.RemoveEmptyFolder, from));
		}
		else if (entry == Entry.File && entry2 == Entry.File && !keepBoth && !taken.Contains(to))
		{
			steps.Add((disk.WrittenUtc(from) > disk.WrittenUtc(to)) ? new Step(Op.ReplaceFile, from, to) : new Step(Op.DeleteFile, from, to));
		}
		else
		{
			string text = FreeName(to, disk, taken);
			steps.Add(new Step((entry != Entry.Folder) ? Op.MoveFile : Op.MoveFolder, from, text));
			taken.Add(text);
		}
	}

	private static string FreeName(string to, IDisk disk, HashSet<string> taken)
	{
		string path = Path.GetDirectoryName(to) ?? "";
		string text = Path.GetFileNameWithoutExtension(to);
		string text2 = Path.GetExtension(to);
		if (text.Length == 0)
		{
			string text3 = text2;
			text2 = "";
			text = text3;
		}
		int num = 2;
		string text4;
		while (true)
		{
			text4 = Path.Combine(path, $"{text} ({num}){text2}");
			if (!taken.Contains(text4) && disk.Kind(text4) == Entry.None)
			{
				break;
			}
			num++;
		}
		return text4;
	}

	public static string Follow(IReadOnlyList<Step> steps, string path, string? oldRoot = null, string? root = null)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return path;
		}
		foreach (Step step in steps)
		{
			if (step.Op != Op.RemoveEmptyFolder)
			{
				if (MeloraData.Same(path, step.From))
				{
					return step.To;
				}
				if (step.Op == Op.MoveFolder && MeloraData.Below(path, step.From, out string rest))
				{
					return Path.Combine(step.To, rest);
				}
			}
		}
		return MeloraData.Follow(path, oldRoot, root);
	}

	public static IReadOnlyList<(string Monitor, string To)> PicturesToFollow(IReadOnlyDictionary<string, string> pictures, Func<string, string> follow, Func<string, bool> exists)
	{
		List<(string, string)> list = new List<(string, string)>();
		foreach (var (item, text3) in pictures.OrderBy<KeyValuePair<string, string>, string>((KeyValuePair<string, string> p) => p.Key, StringComparer.Ordinal))
		{
			if (!string.IsNullOrWhiteSpace(text3))
			{
				string text4 = follow(text3);
				if (!string.IsNullOrEmpty(text4) && !MeloraData.Same(text4, text3) && exists(text4))
				{
					list.Add((item, text4));
				}
			}
		}
		return list;
	}

	public static IReadOnlyList<string>? SlideshowToFollow(IReadOnlyList<string> items, Func<string, string> follow, Func<string, bool> exists)
	{
		bool flag = false;
		List<string> list = new List<string>(items.Count);
		foreach (string item in items)
		{
			string text = (string.IsNullOrWhiteSpace(item) ? item : follow(item));
			if (!string.IsNullOrEmpty(text) && !MeloraData.Same(text, item) && exists(text))
			{
				list.Add(text);
				flag = true;
			}
			else
			{
				list.Add(item);
			}
		}
		if (!flag)
		{
			return null;
		}
		return list;
	}

	public static bool SolidColour(int? kind, string? recorded)
	{
		if (kind == 1)
		{
			return string.IsNullOrEmpty(recorded);
		}
		return false;
	}

	public static Result Run(string oldRoot, string root, IEnumerable<string> items)
	{
		List<Step> done = new List<Step>();
		List<(Step, string)> list = new List<(Step, string)>();
		IReadOnlyList<Step> steps;
		try
		{
			steps = Plan(oldRoot, root, items, RealDisk.Instance);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			list.Add((new Step(Op.MoveFolder, oldRoot, root), ex.Message));
			return new Result(done, list);
		}
		Apply(steps, done, list);
		return new Result(done, list);
	}

	private static void Apply(IReadOnlyList<Step> steps, List<Step> done, List<(Step, string)> failed)
	{
		foreach (Step step in steps)
		{
			try
			{
				switch (step.Op)
				{
				case Op.MoveFolder:
					Directory.CreateDirectory(Path.GetDirectoryName(step.To));
					try
					{
						Directory.Move(step.From, step.To);
					}
					catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? true : false) && Directory.Exists(step.From) && !Directory.Exists(step.To))
					{
						Directory.CreateDirectory(step.To);
						List<Step> list = new List<Step>();
						foreach (string item in Directory.EnumerateFileSystemEntries(step.From))
						{
							Bring(item, Path.Combine(step.To, Path.GetFileName(item)), keepBoth: true, RealDisk.Instance, list, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
						}
						list.Add(new Step(Op.RemoveEmptyFolder, step.From));
						Apply(list, done, failed);
						goto end_IL_0013;
					}
					break;
				case Op.MoveFile:
					Directory.CreateDirectory(Path.GetDirectoryName(step.To));
					File.Move(step.From, step.To, overwrite: false);
					break;
				case Op.ReplaceFile:
					File.Move(step.From, step.To, overwrite: true);
					break;
				case Op.DeleteFile:
					File.Delete(step.From);
					break;
				case Op.RemoveEmptyFolder:
					if (Directory.EnumerateFileSystemEntries(step.From).Any())
					{
						continue;
					}
					Directory.Delete(step.From, recursive: false);
					break;
				}
				done.Add(step);
				end_IL_0013:;
			}
			catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				failed.Add((step, ex2.Message));
			}
		}
	}
}
