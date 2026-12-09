using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Taskbar;

namespace Melora.Platform.Taskbar;

public sealed class XamlTaskbar : ITaskbarEngine, IDisposable
{
	public const string MapName = "Local\\Melora.TaskbarXaml.State";

	public const string EventName = "Local\\Melora.TaskbarXaml.Changed";

	public static readonly Guid Clsid = new Guid("BBB46668-FDF7-4924-8B95-8D4584062BEC");

	private const int Magic = 0;

	private const int Version = 4;

	private const int Seq = 8;

	private const int OwnerPid = 12;

	private const int Mode = 16;

	private const int Argb = 20;

	private const int HideLine = 24;

	private const int DllPid = 28;

	private const int DllStatus = 32;

	private const int Found = 36;

	private const int Theme = 40;

	private const int ThemeSeq = 44;

	private const int Size = 64;

	private const uint MagicValue = 1112818766u;

	private readonly MemoryMappedFile map;

	private readonly MemoryMappedViewAccessor view;

	private readonly EventWaitHandle changed;

	private uint seq;

	private TaskbarAppearance last = TaskbarAppearance.Normal;

	private bool lastLine;

	private bool? lastDark;

	private static readonly Lazy<string?> dllHash = new Lazy<string>(delegate
	{
		try
		{
			using FileStream source = File.OpenRead(DllPath);
			return Convert.ToHexString(SHA256.HashData(source)).Substring(0, 16);
		}
		catch (Exception ex)
		{
			Log.Warn("taskbar: reading the XAML part: " + ex.Message);
			return (string?)null;
		}
	});

	private const int Endpoints = 16;

	private readonly HashSet<int> joined = new HashSet<int>();

	private int joinedPid;

	public static string DllPath => Path.Combine(AppContext.BaseDirectory, "Melora.TaskbarXaml.dll");

	public static bool DllPresent => File.Exists(DllPath);

	public static string CopiesRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Melora.TaskbarXaml");

	public bool Applied
	{
		get
		{
			if (last.IsNormal)
			{
				return lastLine;
			}
			return true;
		}
	}

	public uint Status => view.ReadUInt32(32L);

	public uint FoundCount => view.ReadUInt32(36L);

	public static uint ThemeCode(bool? dark)
	{
		if (dark.HasValue)
		{
			if (dark == true)
			{
				return 1u;
			}
			return 2u;
		}
		return 0u;
	}

	private static string CopyForExplorer()
	{
		string text = Path.Combine(CopiesRoot, dllHash.Value ?? throw new FileNotFoundException("Melora.TaskbarXaml.dll", DllPath));
		string text2 = Path.Combine(text, "Melora.TaskbarXaml.dll");
		if (File.Exists(text2))
		{
			return text2;
		}
		Directory.CreateDirectory(text);
		string text3 = Path.Combine(text, $"Melora.TaskbarXaml.{Guid.NewGuid():N}.tmp");
		File.Copy(DllPath, text3);
		try
		{
			File.Move(text3, text2);
		}
		catch (IOException) when (File.Exists(text2))
		{
			File.Delete(text3);
		}
		return text2;
	}

	public static IReadOnlyList<string> CleanCopies(bool all = false)
	{
		List<string> list = new List<string>();
		try
		{
			if (!Directory.Exists(CopiesRoot))
			{
				return list;
			}
			string text = (all ? null : dllHash.Value);
			foreach (string item in Directory.EnumerateDirectories(CopiesRoot))
			{
				if (text != null && string.Equals(Path.GetFileName(item), text, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				try
				{
					Directory.Delete(item, recursive: true);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					list.Add(item);
					if (all)
					{
						Log.Warn($"uninstall: {item} stays — explorer still has the taskbar's XAML part loaded and lets go of it when it restarts (sign out, or restart Windows); deleting it at the next restart needs an administrator ({ex.Message})");
					}
				}
			}
			if (all && list.Count == 0)
			{
				try
				{
					Directory.Delete(CopiesRoot, recursive: true);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					list.Add(CopiesRoot);
					Log.Warn($"uninstall: {CopiesRoot} stays ({ex2.Message})");
				}
			}
		}
		catch (Exception ex3)
		{
			Log.Warn("taskbar: cleaning the XAML part's copies: " + ex3.Message);
		}
		return list;
	}

	public XamlTaskbar()
	{
		map = MemoryMappedFile.CreateOrOpen("Local\\Melora.TaskbarXaml.State", 64L);
		view = map.CreateViewAccessor(0L, 64L);
		changed = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "Local\\Melora.TaskbarXaml.Changed");
		seq = view.ReadUInt32(8L) & 0xFFFFFFFEu;
		view.Write(0L, 1112818766u);
		view.Write(4L, 1u);
	}

	public bool LoadedIn(int explorerPid)
	{
		if (explorerPid != 0)
		{
			return view.ReadUInt32(28L) == (uint)explorerPid;
		}
		return false;
	}

	public void Apply(IReadOnlyList<(TaskbarBar Bar, TaskbarAppearance Look)> looks, bool hideLine, bool? dark)
	{
		TaskbarAppearance taskbarAppearance = looks.FirstOrDefault<(TaskbarBar, TaskbarAppearance)>(((TaskbarBar Bar, TaskbarAppearance Look) l) => l.Bar.Primary).Item2;
		if (looks.Count == 0)
		{
			TaskbarAppearance normal = TaskbarAppearance.Normal;
			dark = null;
			taskbarAppearance = normal;
		}
		if (!(taskbarAppearance == last) || hideLine != lastLine || dark != lastDark)
		{
			Write(taskbarAppearance, hideLine, dark);
		}
	}

	public void Restore()
	{
		Write(TaskbarAppearance.Normal, hideLine: false, null);
	}

	private void Write(TaskbarAppearance look, bool hideLine, bool? dark)
	{
		last = look;
		lastLine = hideLine;
		lastDark = dark;
		view.Write(8L, ++seq);
		Interlocked.MemoryBarrier();
		view.Write(12L, (uint)Environment.ProcessId);
		view.Write(16L, (uint)look.Mode);
		view.Write(20L, look.Argb);
		view.Write(24L, hideLine ? 1u : 0u);
		view.Write(40L, ThemeCode(dark));
		view.Write(44L, seq + 1);
		Interlocked.MemoryBarrier();
		view.Write(8L, ++seq);
		changed.Set();
	}

	public Task<int> LoadInto(int explorerPid)
	{
		return Task.Run(delegate
		{
			if (LoadedIn(explorerPid) && FoundCount != 0)
			{
				return 0;
			}
			if (!DllPresent)
			{
				return -2147024770;
			}
			lock (joined)
			{
				if (joinedPid != explorerPid)
				{
					joined.Clear();
					joinedPid = explorerPid;
				}
			}
			try
			{
				nint export = NativeLibrary.GetExport(NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, "Windows.UI.Xaml.dll")), "InitializeXamlDiagnosticsEx");
				string dll = CopyForExplorer();
				int num = -2147023728;
				int num2 = 0;
				List<string> list = new List<string>();
				for (int i = 1; i <= 16; i++)
				{
					lock (joined)
					{
						if (joined.Contains(i))
						{
							num2++;
							continue;
						}
					}
					// XAML diagnostics initializes once per thread; later calls on
					// the same thread return S_OK without doing anything. Give each
					// endpoint its own thread, or only the first attempt is real.
					int num3 = -2147023728;
					Thread initThread = new Thread(new ThreadStart(delegate
					{
						num3 = Initialize(export, $"VisualDiagConnection{i}", explorerPid, dll);
					}));
					initThread.Start();
					initThread.Join();
					if (num3 != -2147023728)
					{
						list.Add($"{i}: 0x{num3:X8}");
						if (num3 >= 0)
						{
							num2++;
							lock (joined)
							{
								joined.Add(i);
							}
							// One consumer at a time: the first endpoint that
							// connects is the taskbar's; connecting to more
							// endpoints only creates duplicate parts in Explorer.
							break;
						}
						else
						{
							num = num3;
						}
					}
				}
				Log.Info($"taskbar: XAML diagnostics into explorer {explorerPid}: {((list.Count == 0) ? "nothing new (0x80070490)" : string.Join(", ", list))}");
				return (num2 <= 0) ? num : 0;
			}
			catch (Exception ex)
			{
				Log.Error("taskbar: XAML diagnostics", ex);
				return ex.HResult;
			}
		});
	}

	private unsafe static int Initialize(nint fn, string endpoint, int pid, string dll)
	{
		//The blocks IL_0025 are reachable both inside and outside the pinned region starting at IL_0020. ILSpy has duplicated these blocks in order to place them both within and outside the `fixed` statement.
		fixed (char* ptr = endpoint)
		{
			char* intPtr;
			char* ptr3;
			if (dll != null)
			{
				fixed (char* ptr2 = &dll.GetPinnableReference())
				{
					intPtr = (ptr3 = ptr2);
					return ((delegate* unmanaged[Stdcall]<char*, uint, char*, char*, Guid, char*, int>)fn)(ptr, (uint)pid, null, ptr3, Clsid, null);
				}
			}
			intPtr = (ptr3 = null);
			return ((delegate* unmanaged[Stdcall]<char*, uint, char*, char*, Guid, char*, int>)fn)(ptr, (uint)pid, null, ptr3, Clsid, null);
		}
	}

	public void Dispose()
	{
		Restore();
		view.Dispose();
		map.Dispose();
		changed.Dispose();
	}
}
