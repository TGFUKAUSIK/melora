using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Melora.Diagnostics;
using Melora.Settings;

namespace Melora.Ui;

internal static class PerformanceBackdrop
{
	public static void Follow(Window window, Func<string?> theme)
	{
		bool? acrylic = null;
		Apply();
		App.StateChanged += Apply;
		void Apply()
		{
			bool flag = Performance.For(App.State.Settings).Acrylic(theme());
			if (flag == acrylic)
			{
				return;
			}
			acrylic = flag;
			try
			{
				window.SystemBackdrop = (flag ? ((SystemBackdrop)new DesktopAcrylicBackdrop()) : ((SystemBackdrop)new MicaBackdrop()));
			}
			catch (Exception ex)
			{
				Log.Warn("ui: backdrop not changed (" + ex.Message + ")");
			}
		}
	}
}
