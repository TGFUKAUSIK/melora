using System;
using System.Diagnostics;
using Melora.Diagnostics;

namespace Melora.Platform.Display;

public sealed class SystemVolumeHider : IDisposable
{
	private nint hidden;

	private bool enabled;

	public static bool Supported { get; } = OperatingSystem.IsWindows() && Environment.OSVersion.Version.Build < 22000;

	public bool Enabled
	{
		get
		{
			return enabled;
		}
		set
		{
			if (Supported && value != enabled)
			{
				enabled = value;
				if (value)
				{
					Hide();
				}
				else
				{
					Restore();
				}
			}
		}
	}

	public void VolumeChanged()
	{
		if (enabled)
		{
			Hide();
		}
	}

	private void Hide()
	{
		try
		{
			if (hidden != 0 && DisplayNative.IsWindow(hidden) && DisplayNative.IsIconic(hidden))
			{
				return;
			}
			nint num = Find();
			if (num != 0)
			{
				Native.ShowWindow(num, 6);
				if (hidden != num)
				{
					Log.Info("system volume indicator hidden");
				}
				hidden = num;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("volume indicator: " + ex.Message);
		}
	}

	private void Restore()
	{
		try
		{
			if (hidden != 0 && DisplayNative.IsWindow(hidden) && DisplayNative.IsIconic(hidden))
			{
				Native.ShowWindow(hidden, 9);
				Log.Info("system volume indicator restored");
			}
		}
		catch (Exception ex)
		{
			Log.Warn("volume indicator: " + ex.Message);
		}
		hidden = 0;
	}

	private static nint Find()
	{
		nint found = 0;
		int explorer = -1;
		DisplayNative.EnumWindows(delegate(nint h, nint _)
		{
			if (DisplayNative.ClassOf(h) != "NativeHWNDHost" || DisplayNative.FindWindowEx(h, 0, "DirectUIHWND", null) == 0)
			{
				return 1;
			}
			DisplayNative.GetWindowThreadProcessId(h, out var processId);
			if (explorer < 0 || processId != (uint)explorer)
			{
				try
				{
					using Process process = Process.GetProcessById((int)processId);
					if (!process.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase))
					{
						return 1;
					}
				}
				catch (ArgumentException)
				{
					return 1;
				}
				explorer = (int)processId;
			}
			found = h;
			return 0;
		}, 0);
		return found;
	}

	public void Dispose()
	{
		Enabled = false;
	}
}
