using System;
using System.IO;
using System.Security;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Wallpapers;

namespace Melora.Ui.Mini;

internal static class DesktopPicture
{
	public static (string Path, string Key)? Now()
	{
		try
		{
			string text = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", null) as string;
			if (string.IsNullOrEmpty(text) || !File.Exists(text))
			{
				text = Environment.ExpandEnvironmentVariables("%APPDATA%\\Microsoft\\Windows\\Themes\\TranscodedWallpaper");
				if (!File.Exists(text))
				{
					return null;
				}
			}
			FileInfo fileInfo = new FileInfo(text);
			return (text, $"{text}|{fileInfo.Length}|{fileInfo.LastWriteTimeUtc.Ticks}");
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Log.Warn("mini: the wallpaper's file (" + ex.Message + ")");
			return null;
		}
	}
}
