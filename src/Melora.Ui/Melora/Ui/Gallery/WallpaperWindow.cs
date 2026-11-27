using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Localization;
using Melora.Platform;
using Melora.Settings;
using Melora.Wallpapers;
using WinRT.Interop;
using Windows.Graphics;
using Windows.System;

namespace Melora.Ui.Gallery;

public sealed class WallpaperWindow : Window
{
	private static readonly HttpClient http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30L)
	};

	private readonly ContentControl keys = new ContentControl
	{
		IsTabStop = true,
		UseSystemFocusVisuals = false,
		HorizontalContentAlignment = HorizontalAlignment.Stretch,
		VerticalContentAlignment = VerticalAlignment.Stretch
	};

	private readonly IWallpaperFiles files;

	private readonly WallpaperGallery store;

	private WallpaperView? view;

	private double viewWidth;

	private double viewScale;

	private bool? drawnAllowed;

	private long? wallpaperSeen;

	public bool Shown { get; private set; }

	public event Action? Hidden;

	public WallpaperWindow()
	{
		if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
		{
			overlappedPresenter.IsResizable = false;
			overlappedPresenter.IsMaximizable = false;
			overlappedPresenter.IsMinimizable = true;
		}
		base.Title = Strings.Get("Wallpapers.Title");
		base.ExtendsContentIntoTitleBar = true;
		AppWindowTitleBar titleBar = base.AppWindow.TitleBar;
		titleBar.ButtonBackgroundColor = Colors.Transparent;
		titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
		titleBar.ButtonForegroundColor = Colors.White;
		titleBar.ButtonInactiveForegroundColor = ColorHelper.FromArgb(160, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		titleBar.ButtonHoverBackgroundColor = ColorHelper.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue);
		titleBar.BackgroundColor = Colors.Black;
		titleBar.InactiveBackgroundColor = Colors.Black;
		files = new BundledWallpapers(new WallpaperFiles(http, Server()));
		store = new WallpaperGallery(files, new DesktopWallpaper(), () => App.State.Licence?.Status, () => App.State.WallpaperSet, null, () => WallpaperTargets.LockPicture(App.State.Settings));
		store.SetDone += SetDone;
		keys.Background = new SolidColorBrush(Colors.Black);
		keys.KeyDown += KeyPressed;
		base.Content = keys;
		base.AppWindow.Closing += delegate(AppWindow _, AppWindowClosingEventArgs e)
		{
			e.Cancel = true;
			Hide();
		};
		App.StateChanged += delegate
		{
			if (Shown)
			{
				view?.SetArtwork((App.State.Track != null) ? App.State.Artwork : null);
				if (store.Allowed != drawnAllowed)
				{
					drawnAllowed = store.Allowed;
					view?.Redraw();
				}
				if (App.State.Wallpaper != wallpaperSeen)
				{
					wallpaperSeen = App.State.Wallpaper;
					store.DesktopChanged();
				}
				store.LockChanged();
			}
		};
	}

	private static void SetDone(WallpaperSetDone done)
	{
		App app = (App)Application.Current;
		if (done.Target.HasLock())
		{
			MeloraSettings settings = App.State.Settings;
			if (settings != null)
			{
				WallpaperTargets.PutOnLock(settings, done.Path);
				app.SendSettings(settings);
			}
		}
		app.Send(new UiMessage
		{
			Type = "command",
			Name = "wallpaper.set",
			WallpaperSet = done.Desktop,
			WallpaperTarget = WallpaperTargets.Key(done.Target)
		});
	}

	private static IReadOnlyList<string> Displays()
	{
		try
		{
			List<string> list = new List<string>();
			list.AddRange(from m in WallpaperMonitors.Ordered(new DesktopWallpaper().Placed())
				select m.Id);
			return new global::_003C_003Ez__ReadOnlyList<string>(list);
		}
		catch (Exception ex) when (((ex is COMException || ex is InvalidCastException) ? 1 : 0) != 0)
		{
			return Array.Empty<string>();
		}
	}

	private async Task SpanThePicked(bool on)
	{
		if (on)
		{
			Wallpaper selected = store.Selected;
			if ((object)selected != null && selected.Id != store.OnDesktop && store.Allowed)
			{
				await store.ApplyAsync();
			}
		}
		SetSpan(on);
	}

	private static void SetSpan(bool on)
	{
		MeloraSettings settings = App.State.Settings;
		if (settings != null)
		{
			settings.WallpaperSpan = on;
			((App)Application.Current).SendSettings(settings);
		}
	}

	private static Uri? Server()
	{
		Dictionary<string, JsonElement>? obj = App.State.Settings?.Other;
		if (obj == null || !obj.TryGetValue("wallpapersServer", out var value) || value.ValueKind != JsonValueKind.String || !Uri.TryCreate(value.GetString(), UriKind.Absolute, out Uri result))
		{
			return null;
		}
		return result;
	}

	public async Task Open()
	{
		if (Shown)
		{
			Activate();
			return;
		}
		MonitorInfo monitorInfo = Monitors.UnderCursor();
		double num = (double)(monitorInfo.Work.Right - monitorInfo.Work.Left) / monitorInfo.Scale;
		double num2 = (double)(monitorInfo.Work.Bottom - monitorInfo.Work.Top) / monitorInfo.Scale;
		double num3 = Math.Round(Math.Min(1200.0, Math.Min(num * 0.88, num2 * 0.92 * 1.5384615384615385)));
		if (view == null || viewWidth != num3 || viewScale != monitorInfo.Scale)
		{
			view?.Detach();
			view = new WallpaperView(store, files, num3, Buy, delegate(string? monitor, WallpaperTarget target)
			{
				store.ApplyAsync(monitor, target);
			}, monitorInfo.Scale, 33554432L)
			{
				Displays = Displays,
				SpanOn = () => App.State.Settings?.WallpaperSpan ?? false,
				SetSpan = delegate(bool on)
				{
					SpanThePicked(on);
				}
			};
			viewWidth = num3;
			viewScale = monitorInfo.Scale;
			keys.Content = view;
		}
		view.Opened();
		view.SetArtwork((App.State.Track != null) ? App.State.Artwork : null);
		drawnAllowed = store.Allowed;
		int num4 = (int)Math.Round(num3 * monitorInfo.Scale);
		int num5 = (int)Math.Round(Math.Round(num3 / 1.5384615384615385) * monitorInfo.Scale);
		base.AppWindow.ResizeClient(new SizeInt32(num4, num5));
		SizeInt32 size = base.AppWindow.Size;
		base.AppWindow.Move(new PointInt32(monitorInfo.Work.Left + (monitorInfo.Work.Right - monitorInfo.Work.Left - size.Width) / 2, monitorInfo.Work.Top + (monitorInfo.Work.Bottom - monitorInfo.Work.Top - size.Height) / 2));
		base.AppWindow.Show(activateWindow: true);
		Activate();
		Native.SetForegroundWindow(WindowNative.GetWindowHandle(this));
		Shown = true;
		keys.Focus(FocusState.Programmatic);
		FitToPainting(num4, num5);
		wallpaperSeen = App.State.Wallpaper;
		await store.OpenAsync();
		await view.LoadThumbnails(store.Shown);
	}

	private void FitToPainting(int w, int h)
	{
		base.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, delegate
		{
			if (Shown)
			{
				XamlRoot xamlRoot = keys.XamlRoot;
				if ((object)xamlRoot != null)
				{
					int num = (int)Math.Round(keys.ActualHeight * xamlRoot.RasterizationScale);
					if (num > 0 && Math.Abs(num - h) > 1)
					{
						Log.Info($"wallpapers: the window's content was {num} px tall for a {h} px painting; fitted");
						base.AppWindow.ResizeClient(new SizeInt32(w, h + (h - num)));
					}
				}
			}
		});
	}

	public void Hide()
	{
		base.AppWindow.Hide();
		Shown = false;
		view?.Forget();
		store.PanelHidden = false;
		this.Hidden?.Invoke();
		((App)Application.Current).WindowClosed();
	}

	private void Buy()
	{
		((App)Application.Current).Send(new UiMessage
		{
			Type = "command",
			Name = "open",
			Text = "code"
		});
	}

	private void KeyPressed(object sender, KeyRoutedEventArgs e)
	{
		WallpaperView? wallpaperView = view;
		if ((object)wallpaperView != null && wallpaperView.MenuOpen)
		{
			switch (e.Key)
			{
			case VirtualKey.Up:
				view.MoveMenu(-1);
				e.Handled = true;
				return;
			case VirtualKey.Down:
				view.MoveMenu(1);
				e.Handled = true;
				return;
			case VirtualKey.Enter:
				view.PickMenu();
				e.Handled = true;
				return;
			case VirtualKey.Escape:
				view.CloseMenu();
				e.Handled = true;
				return;
			}
			view.CloseMenu();
		}
		switch (e.Key)
		{
		default:
			return;
		case VirtualKey.Application:
			if (store.Allowed)
			{
				view?.OpenMenu();
			}
			break;
		case VirtualKey.Left:
			store.Move(-1);
			break;
		case VirtualKey.Right:
			store.Move(1);
			break;
		case VirtualKey.Enter:
			if (store.Allowed)
			{
				store.ApplyAsync();
			}
			else
			{
				Buy();
			}
			break;
		case VirtualKey.Space:
			view?.TogglePanel();
			break;
		case VirtualKey.Escape:
			Hide();
			break;
		}
		e.Handled = true;
	}
}
