using System;
using System.IO;
using Microsoft.Win32;
using Melora.Diagnostics;

namespace Melora.Platform.Lock;

public static class DesktopWallpaper
{
	public static string? Path()
	{
		try
		{
			string text = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", null) as string;
			if (!string.IsNullOrEmpty(text) && File.Exists(text))
			{
				return text;
			}
			text = Environment.ExpandEnvironmentVariables("%APPDATA%\\Microsoft\\Windows\\Themes\\TranscodedWallpaper");
			return File.Exists(text) ? text : null;
		}
		catch (Exception ex)
		{
			Log.Warn("wallpaper: " + ex.Message);
			return null;
		}
	}

	public static string? Path(Native.RECT bounds)
	{
		return Melora.Platform.DesktopWallpaper.PictureAt(bounds) ?? Path();
	}
}
