using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Melora.Diagnostics;
using Melora.Storage;

namespace Melora.Media;

public sealed class CoverCache
{
	private readonly long _003Climit_003EP;

	public const long DefaultLimit = 134217728L;

	public const int MaxFiles = 3000;

	public static readonly TimeSpan MissingFor = TimeSpan.FromDays(1);

	public string Folder { get; }

	public static string DefaultFolder => MeloraData.CoversFolder;

	public CoverCache(string folder, long limit = 134217728L)
	{
		_003Climit_003EP = limit;
		Folder = folder;
	}

	public static string FileName(string key)
	{
		return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)).AsSpan(0, 16));
	}

	private string Cover(string key)
	{
		return Path.Combine(Folder, FileName(key) + ".jpg");
	}

	private string Enlarged(string key)
	{
		return Path.Combine(Folder, FileName(key) + ".up");
	}

	private string None(string key)
	{
		return Path.Combine(Folder, FileName(key) + ".none");
	}

	public byte[]? Load(string key, DateTimeOffset? at = null)
	{
		return Read(Cover(key), at);
	}

	public byte[]? LoadEnlarged(string key, DateTimeOffset? at = null)
	{
		return Read(Enlarged(key), at);
	}

	private static byte[]? Read(string path, DateTimeOffset? at)
	{
		try
		{
			byte[] array = File.ReadAllBytes(path);
			File.SetLastWriteTimeUtc(path, (at ?? DateTimeOffset.UtcNow).UtcDateTime);
			return (array.Length != 0) ? array : null;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	public bool Missing(string key, DateTimeOffset? at = null)
	{
		try
		{
			FileInfo fileInfo = new FileInfo(None(key));
			if (!fileInfo.Exists)
			{
				return false;
			}
			int result;
			TimeSpan timeSpan = ((fileInfo.Length > 0 && int.TryParse(File.ReadAllText(fileInfo.FullName), NumberStyles.None, CultureInfo.InvariantCulture, out result)) ? TimeSpan.FromMinutes(result) : MissingFor);
			return (at ?? DateTimeOffset.UtcNow).UtcDateTime - fileInfo.LastWriteTimeUtc < timeSpan;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	public void Save(string key, byte[] bytes, DateTimeOffset? at = null)
	{
		if (Write(Cover(key), bytes, at))
		{
			try
			{
				File.Delete(Enlarged(key));
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
			}
			Trim();
		}
	}

	public void SaveEnlarged(string key, byte[] bytes, DateTimeOffset? at = null)
	{
		if (Write(Enlarged(key), bytes, at))
		{
			Trim();
		}
	}

	public void SaveMissing(string key, DateTimeOffset? at = null, TimeSpan? lasting = null)
	{
		string path = None(key);
		byte[] bytes;
		if (lasting.HasValue)
		{
			TimeSpan valueOrDefault = lasting.GetValueOrDefault();
			bytes = Encoding.ASCII.GetBytes(((int)valueOrDefault.TotalMinutes).ToString(CultureInfo.InvariantCulture));
		}
		else
		{
			bytes = Array.Empty<byte>();
		}
		Write(path, bytes, at);
	}

	public IDisposable? WatchFor(string key, Action kept)
	{
		try
		{
			Directory.CreateDirectory(Folder);
			string name = FileName(key);
			FileSystemWatcher fileSystemWatcher = new FileSystemWatcher(Folder, name + ".*");
			fileSystemWatcher.NotifyFilter = NotifyFilters.FileName;
			fileSystemWatcher.Renamed += delegate(object _, RenamedEventArgs e)
			{
				if (string.Equals(e.Name, name + ".jpg", StringComparison.OrdinalIgnoreCase) || string.Equals(e.Name, name + ".up", StringComparison.OrdinalIgnoreCase))
				{
					kept();
				}
			};
			fileSystemWatcher.EnableRaisingEvents = true;
			return (IDisposable?)fileSystemWatcher;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is PlatformNotSupportedException) ? 1 : 0) != 0)
		{
			Log.Warn("cover cache: can't watch: " + ex.Message);
			return null;
		}
	}

	private bool Write(string path, byte[] bytes, DateTimeOffset? at)
	{
		try
		{
			Directory.CreateDirectory(Folder);
			string text = path + ".part";
			File.WriteAllBytes(text, bytes);
			File.SetLastWriteTimeUtc(text, (at ?? DateTimeOffset.UtcNow).UtcDateTime);
			File.Move(text, path, overwrite: true);
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Log.Warn("cover cache: " + ex.Message);
			return false;
		}
	}

	private void Trim()
	{
		try
		{
			foreach (string item in ToTrim((from f in new DirectoryInfo(Folder).EnumerateFiles()
				select (FullName: f.FullName, Length: f.Length, LastWriteTimeUtc: f.LastWriteTimeUtc)).ToList(), _003Climit_003EP))
			{
				try
				{
					File.Delete(item);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
		catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	public static List<string> ToTrim(IEnumerable<(string Path, long Size, DateTime Used)> files, long limit, int maxFiles = 3000)
	{
		List<(string, long, DateTime)> list = files.ToList();
		long num = list.Sum<(string, long, DateTime)>(((string Path, long Size, DateTime Used) f) => f.Size);
		int num2 = list.Count;
		if (num <= limit && num2 <= maxFiles)
		{
			return new List<string>();
		}
		List<string> list2 = new List<string>();
		foreach (var item in list.OrderBy<(string, long, DateTime), DateTime>(((string Path, long Size, DateTime Used) f) => f.Used))
		{
			if (num <= limit * 3 / 4 && num2 <= maxFiles * 3 / 4)
			{
				break;
			}
			list2.Add(item.Item1);
			num -= item.Item2;
			num2--;
		}
		return list2;
	}
}
