using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Taskbar;

namespace Melora.Platform.Taskbar;

public sealed class AccentTaskbar : ITaskbarEngine, IDisposable
{
	private readonly HashSet<nint> touched = new HashSet<nint>();

	public bool Applied => touched.Count > 0;

	public void Apply(IReadOnlyList<(TaskbarBar Bar, TaskbarAppearance Look)> looks, bool hideLine, bool? dark)
	{
		HashSet<nint> live = new HashSet<nint>(looks.Select<(TaskbarBar, TaskbarAppearance), nint>(((TaskbarBar Bar, TaskbarAppearance Look) l) => l.Bar.Hwnd));
		touched.RemoveWhere(delegate(nint h)
		{
			if (live.Contains(h))
			{
				return false;
			}
			if (StillTaskbar(h))
			{
				PutBack(h);
			}
			return true;
		});
		foreach (var look in looks)
		{
			TaskbarBar item = look.Bar;
			AccentPolicy? accentPolicy = AccentPolicy.For(look.Look);
			if (accentPolicy.HasValue)
			{
				AccentPolicy valueOrDefault = accentPolicy.GetValueOrDefault();
				if (Set(item.Hwnd, valueOrDefault.State, valueOrDefault.Flags, valueOrDefault.GradientAbgr))
				{
					touched.Add(item.Hwnd);
				}
			}
			else if (touched.Remove(item.Hwnd))
			{
				PutBack(item.Hwnd);
			}
		}
	}

	public void Restore()
	{
		foreach (nint item in touched)
		{
			if (StillTaskbar(item))
			{
				PutBack(item);
			}
		}
		touched.Clear();
	}

	private static bool StillTaskbar(nint h)
	{
		bool flag = TaskbarNative.IsWindow(h);
		if (flag)
		{
			string text = TaskbarNative.ClassOf(h);
			bool flag2 = ((text == "Shell_TrayWnd" || text == "Shell_SecondaryTrayWnd") ? true : false);
			flag = flag2;
		}
		return flag;
	}

	private unsafe static bool Set(nint hwnd, int state, int flags, uint abgr)
	{
		TaskbarNative.ACCENT_POLICY aCCENT_POLICY = new TaskbarNative.ACCENT_POLICY
		{
			AccentState = state,
			AccentFlags = flags,
			GradientColor = abgr
		};
		TaskbarNative.WINDOWCOMPOSITIONATTRIBDATA data = new TaskbarNative.WINDOWCOMPOSITIONATTRIBDATA
		{
			Attrib = 19,
			pvData = &aCCENT_POLICY,
			cbData = (nuint)sizeof(TaskbarNative.ACCENT_POLICY)
		};
		try
		{
			return TaskbarNative.SetWindowCompositionAttribute(hwnd, ref data);
		}
		catch (EntryPointNotFoundException)
		{
			return false;
		}
	}

	private static void PutBack(nint hwnd)
	{
		Set(hwnd, 0, 0, 0u);
		TaskbarNative.SendMessageTimeout(hwnd, 26u, 0, "ImmersiveColorSet", 2u, 500u, out var _);
	}

	public void Dispose()
	{
		Restore();
	}
}
