using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32.SafeHandles;

namespace Melora.Platform.Audio;

internal sealed record AppIdentity(string Key, string Name, string? IconPath, bool Own)
{
	public const string SystemKey = "system";

	public static AppIdentity? Of(uint processId, string? sessionName)
	{
		string text = ImagePath(processId);
		string text2 = AppUserModelId(processId);
		if (text == null && text2 == null)
		{
			return null;
		}
		return new AppIdentity(text2 ?? text.ToLowerInvariant(), NameOf(text, sessionName), text, IsOwn(processId, text));
	}

	public static string? KeyOf(uint processId)
	{
		string text = AppUserModelId(processId);
		if (text == null)
		{
			string? text2 = ImagePath(processId);
			if (text2 == null)
			{
				return null;
			}
			text = text2.ToLowerInvariant();
		}
		return text;
	}

	private static bool IsOwn(uint processId, string? path)
	{
		if (processId == (uint)Environment.ProcessId)
		{
			return true;
		}
		string fileName = Path.GetFileName(path);
		if (fileName != null)
		{
			if (!fileName.Equals("Melora.exe", StringComparison.OrdinalIgnoreCase))
			{
				return fileName.Equals("MeloraUi.exe", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	private static string NameOf(string? path, string? sessionName)
	{
		if (path != null)
		{
			try
			{
				string text = FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim();
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) ? 1 : 0) != 0)
			{
			}
		}
		if (!string.IsNullOrWhiteSpace(sessionName) && !sessionName.StartsWith('@'))
		{
			return sessionName.Trim();
		}
		if (path == null)
		{
			return "?";
		}
		return Path.GetFileNameWithoutExtension(path);
	}

	public unsafe static string? ImagePath(uint processId)
	{
		nint num = AudioNative.OpenProcess(4096u, inherit: false, processId);
		if (num == 0)
		{
			return null;
		}
		try
		{
			char* ptr = stackalloc char[1024];
			uint size = 1024u;
			return AudioNative.QueryFullProcessImageName(num, 0u, ptr, ref size) ? new string(ptr, 0, (int)size) : null;
		}
		finally
		{
			AudioNative.CloseHandle(num);
		}
	}

	private unsafe static string? AppUserModelId(uint processId)
	{
		nint num = AudioNative.OpenProcess(4096u, inherit: false, processId);
		if (num == 0)
		{
			return null;
		}
		try
		{
			char* ptr = stackalloc char[256];
			uint length = 256u;
			return (AudioNative.GetApplicationUserModelId(num, ref length, ptr) == 0 && length > 1) ? new string(ptr, 0, (int)(length - 1)) : null;
		}
		finally
		{
			AudioNative.CloseHandle(num);
		}
	}

	public static SafeWaitHandle? ExitHandle(uint processId)
	{
		nint num = AudioNative.OpenProcess(1048576u, inherit: false, processId);
		if (num == 0)
		{
			return null;
		}
		SafeWaitHandle safeWaitHandle = new SafeWaitHandle(num, ownsHandle: true);
		if (AudioNative.WaitForSingleObject(num, 0u) == 0)
		{
			safeWaitHandle.Dispose();
			return null;
		}
		return safeWaitHandle;
	}

	[CompilerGenerated]
	private AppIdentity(AppIdentity original)
	{
		Key = original.Key;
		Name = original.Name;
		IconPath = original.IconPath;
		Own = original.Own;
	}
}
