using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Desktop;

namespace Melora.Lock;

public static class LockViews
{
	public static IReadOnlyList<DesktopStyle> SceneOrder(DesktopStyle picked)
	{
		if (!MemoryExtensions.Contains(DesktopStyles.All, picked, null))
		{
			picked = DesktopStyle.Turntable;
		}
		List<DesktopStyle> list = new List<DesktopStyle>();
		list.Add(picked);
		list.AddRange(DesktopStyles.All.Where((DesktopStyle s) => s != picked));
		return new _003C_003Ez__ReadOnlyList<DesktopStyle>(list);
	}

	public static LockView? Next(LockView now, DesktopStyle picked, bool hasCover, bool hasWords, bool wordStage)
	{
		List<LockView> list = new List<LockView>
		{
			new LockView(LockMode.Normal),
			new LockView(LockMode.Enlarged),
			new LockView(LockMode.Lyrics)
		};
		list.AddRange(from s in SceneOrder(picked)
			select new LockView(LockMode.Normal, s));
		DesktopStyle? scene = now.Scene;
		int num;
		if (scene.HasValue)
		{
			DesktopStyle scene2 = scene.GetValueOrDefault();
			num = list.FindIndex((LockView v) => v.Scene == scene2);
		}
		else
		{
			num = list.FindIndex((LockView v) => !v.Scene.HasValue && v.Mode == now.Mode);
		}
		int num2 = num;
		if (num2 < 0)
		{
			num2 = 0;
		}
		for (int num3 = 1; num3 < list.Count; num3++)
		{
			LockView lockView = list[(num2 + num3) % list.Count];
			if (Shows(lockView, hasCover, hasWords, wordStage))
			{
				return lockView;
			}
		}
		return null;
	}

	public static bool Shows(LockView view, bool hasCover, bool hasWords, bool wordStage)
	{
		DesktopStyle? scene = view.Scene;
		if (scene.HasValue)
		{
			if (scene == DesktopStyle.Words)
			{
				return hasWords && !wordStage;
			}
			return true;
		}
		return view.Mode switch
		{
			LockMode.Enlarged => hasCover, 
			LockMode.Lyrics => hasWords, 
			_ => true, 
		};
	}
}
