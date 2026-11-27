using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Melora.Storage;

namespace Melora.Diagnostics;

public static class Log
{
	private static readonly object gate = new object();

	private static string? folder;

	private const long MaxBytes = 1048576L;

	private static readonly string[] helpers = new string[6] { "WinRT.ExceptionHelpers.", "ABI.", "System.ThrowHelper.", "System.Runtime.ExceptionServices.", "System.Runtime.CompilerServices.", "System.Threading.Tasks." };

	public static string Folder => folder ?? (folder = MeloraData.LogsFolder);

	public static bool ConsoleOnly { get; set; }

	public static string FileName { get; set; } = "Melora";

	public static void Info(string text)
	{
		Write("info", text);
	}

	public static void Warn(string text)
	{
		Write("warn", text);
	}

	public static void Warn(string text, Exception e)
	{
		Write("warn", $"{text}: {e.Message.ReplaceLineEndings(" ")} ({Where(e)})");
	}

	public static void Error(string text, Exception? e = null)
	{
		Write("error", (e == null) ? text : $"{text}: {e.GetType().Name}: {e.Message}");
	}

	public static string Where(Exception e)
	{
		return Where((e is COMException) ? $"{e.GetType().Name} 0x{e.HResult:X8}" : e.GetType().Name, e.StackTrace);
	}

	internal static string Where(string type, string? stack)
	{
		List<(string, string)> list = (stack ?? "").Split('\n').Select(Frame).OfType<(string, string)>()
			.ToList();
		if (list.Count == 0)
		{
			return type;
		}
		(string, string) tuple = list.FirstOrDefault<(string, string)>(((string Method, string Short) f) => !helpers.Any((string h) => f.Method.StartsWith(h, StringComparison.Ordinal)));
		(string, string) tuple2 = tuple;
		if (tuple2.Item1 == null && tuple2.Item2 == null)
		{
			tuple = list[0];
		}
		string text = type + " at " + tuple.Item2;
		if (!Own(tuple.Item1))
		{
			(string, string) tuple3 = list.FirstOrDefault<(string, string)>(((string Method, string Short) f) => Own(f.Method));
			if (tuple3.Item1 != null)
			{
				text = text + " from " + tuple3.Item2;
			}
		}
		return text;
	}

	private static bool Own(string method)
	{
		return method.StartsWith("Melora.", StringComparison.Ordinal);
	}

	private static (string Method, string Short)? Frame(string line)
	{
		line = line.Trim();
		int num = line.IndexOf(' ');
		int num2 = line.IndexOf('(');
		if (num < 0 || num2 < num)
		{
			return null;
		}
		string text = line;
		int num3 = num + 1;
		string text2 = text.Substring(num3, num2 - num3);
		int num4 = text2.IndexOf('[');
		if (num4 >= 0)
		{
			text2 = text2.Substring(0, num4);
		}
		if (text2.Length == 0)
		{
			return null;
		}
		List<string> list = new List<string>();
		bool flag = false;
		string[] array = text2.Split('.', StringSplitOptions.RemoveEmptyEntries);
		foreach (string text3 in array)
		{
			if (text3.StartsWith('<'))
			{
				string text4 = text3.TrimStart('<');
				int num5 = text4.IndexOf('>');
				if (num5 >= 0)
				{
					text4 = text4.Substring(0, num5);
				}
				if (text4.Length > 0)
				{
					if (list.Count != 0)
					{
						if (!(list[list.Count - 1] != text4))
						{
							goto IL_00f2;
						}
					}
					list.Add(text4);
				}
				goto IL_00f2;
			}
			if (!flag || !(text3 == "MoveNext"))
			{
				list.Add(text3);
			}
			continue;
			IL_00f2:
			flag = true;
		}
		string text5 = string.Join('.', list.TakeLast(2));
		int num6 = line.LastIndexOf(':');
		if (num6 > line.LastIndexOf(')'))
		{
			array = line.Substring(num6 + 1).Split(' ', StringSplitOptions.RemoveEmptyEntries);
			if (array != null && array.Length == 2)
			{
				string text6 = array[1];
				if (text6.All(char.IsAsciiDigit))
				{
					text5 = text5 + ":" + text6;
				}
			}
		}
		return (text2, text5);
	}

	private static void Write(string level, string text)
	{
		string text2 = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level,-5} {text}";
		if (ConsoleOnly)
		{
			Console.WriteLine(text2);
			return;
		}
		lock (gate)
		{
			try
			{
				Directory.CreateDirectory(Folder);
				string text3 = Path.Combine(Folder, FileName + ".log");
				if (File.Exists(text3) && new FileInfo(text3).Length > 1048576)
				{
					Roll(text3);
				}
				File.AppendAllText(text3, text2 + Environment.NewLine);
			}
			catch (IOException)
			{
			}
		}
	}

	private static void Roll(string file)
	{
		File.Delete(Older(2));
		if (File.Exists(Older(1)))
		{
			File.Move(Older(1), Older(2));
		}
		File.Move(file, Older(1));
		static string Older(int n)
		{
			return Path.Combine(Folder, $"{FileName}.{n}.log");
		}
	}
}
