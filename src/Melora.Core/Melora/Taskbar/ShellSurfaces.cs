using System;
using System.Collections.Generic;

namespace Melora.Taskbar;

public static class ShellSurfaces
{
	private const string CoreWindow = "Windows.UI.Core.CoreWindow";

	private static readonly HashSet<string> NotWindows = new HashSet<string>(StringComparer.Ordinal)
	{
		"Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "MultitaskingViewFrame", "XamlExplorerHostIslandWindow", "Windows.UI.Composition.DesktopWindowContentBridge", "TopLevelWindowForOverflowXamlIsland", "NotifyIconOverflowWindow",
		"ApplicationManager_ImmersiveShellWindow", "EdgeUiInputTopWndClass", "Shell_InputSwitchTopLevelWindow"
	};

	public static ShellSurface Classify(in WindowFacts w)
	{
		if (!w.Visible || w.Cloaked)
		{
			return ShellSurface.None;
		}
		string text = w.Exe.ToLowerInvariant();
		if (w.ClassName == "Windows.UI.Core.CoreWindow")
		{
			switch (text)
			{
			case "startmenuexperiencehost.exe":
				return ShellSurface.Start;
			case "searchhost.exe":
			case "searchapp.exe":
			case "searchui.exe":
				return ShellSurface.Search;
			default:
				return ShellSurface.None;
			}
		}
		bool flag = text == "explorer.exe";
		if (flag)
		{
			string className = w.ClassName;
			bool flag2 = ((className == "MultitaskingViewFrame" || className == "XamlExplorerHostIslandWindow") ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return ShellSurface.TaskView;
		}
		return ShellSurface.None;
	}

	public static bool CountsAsWindow(in WindowFacts w)
	{
		if (w.Visible && !w.Cloaked && !w.Minimized && !w.ToolWindow && !w.NoActivate && !w.OwnProcess && w.Width > 1 && w.Height > 1)
		{
			return !NotWindows.Contains(w.ClassName);
		}
		return false;
	}

	public static bool CountsAsMaximised(in WindowFacts w)
	{
		if (CountsAsWindow(in w))
		{
			if (!w.Maximized)
			{
				return w.CoversMonitor;
			}
			return true;
		}
		return false;
	}
}
