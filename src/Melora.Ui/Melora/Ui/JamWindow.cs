using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.Web.WebView2.Core;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Localization;
using Melora.Platform;
using Melora.Ui.Mini;
using Melora.Ui.Sheets;
using WinRT.Interop;
using Windows.Graphics;
using Windows.UI;

namespace Melora.Ui;

/// <summary>
/// The shared-YouTube Jam player: a WebView2 hosting the YouTube IFrame player
/// (Assets/Jam/player.html), which does drift correction locally (hard seek
/// past ~2.5 s, 0.95x/1.05x rate below) and reports every local interaction up.
/// Room state arrives through the host's published settings (Other["jamYt"]);
/// controls go back as "jam.yt" commands the leader applies and broadcasts,
/// so anyone in the room can play, pause, seek, skip, add and remove.
/// </summary>
public sealed class JamWindow : Window
{
	private readonly Look look;
	private readonly Grid root;
	private readonly WebView2 webView = new WebView2();
	private readonly TextBlock statusText;
	private readonly TextBlock nowText;
	private readonly TextBlock membersText;
	private readonly TextBlock timeText;
	private readonly TextBlock playLabel;
	private readonly TextBox addField;
	private readonly StackPanel queuePanel;
	private readonly StackPanel controlsPanel;
	private readonly MacSlider seekSlider;

	private bool webReady;
	private bool webInitStarted;
	private int appliedVersion = -1;
	private bool forceApply = true;
	private string queueSignature = "";
	private double lastDuration;
	private double lastPosition;
	private bool lastPlaying;
	private string? blockedId;

	public bool Shown { get; private set; }

	public event Action? Closed_;

	private static string L(string key)
	{
		return Strings.Get("Mini.JamYt." + key);
	}

	private static string OtherText(string key, string fallback)
	{
		Dictionary<string, JsonElement>? other = App.State.Settings?.Other;
		if (other != null && other.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String)
		{
			return value.GetString() ?? fallback;
		}
		return fallback;
	}

	public JamWindow()
	{
		look = new Look(App.State.Settings?.MiniTheme != "white");
		base.Title = L("WindowTitle");
		root = new Grid
		{
			Background = Look.Brush(look.Dark ? Look.Black(0.94) : Look.White(0.97)),
			Padding = new Thickness(14.0),
			RowSpacing = 10.0
		};
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
		root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

		Grid header = new Grid { ColumnSpacing = 12.0 };
		header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		header.ColumnDefinitions.Add(new ColumnDefinition());
		header.Children.Add(Kit.Text(L("Title"), 16.0, Kit.Bold, look.Label));
		statusText = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		statusText.HorizontalAlignment = HorizontalAlignment.Right;
		statusText.VerticalAlignment = VerticalAlignment.Center;
		statusText.TextWrapping = TextWrapping.Wrap;
		Grid.SetColumn(statusText, 1);
		header.Children.Add(statusText);
		root.Children.Add(header);

		Grid main = new Grid { ColumnSpacing = 14.0 };
		main.ColumnDefinitions.Add(new ColumnDefinition());
		main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300.0) });

		Border playerFrame = new Border
		{
			Background = Look.Brush(Colors.Black),
			CornerRadius = new CornerRadius(12.0),
			Child = webView
		};
		webView.DefaultBackgroundColor = Colors.Black;
		main.Children.Add(playerFrame);

		StackPanel side = new StackPanel { Spacing = 8.0 };
		Grid.SetColumn(side, 1);
		addField = new TextBox
		{
			PlaceholderText = L("AddPlaceholder"),
			FontSize = 12.0,
			FontFamily = Kit.Inter,
			BorderThickness = new Thickness(0.5),
			BorderBrush = look.PrimaryBrush(0.08),
			Background = look.PrimaryBrush(0.07),
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(10.0, 7.0, 10.0, 5.0),
			MinHeight = 32.0
		};
		addField.KeyDown += delegate(object _, KeyRoutedEventArgs e)
		{
			if (e.Key == Windows.System.VirtualKey.Enter)
			{
				AddFromField();
			}
		};
		side.Children.Add(addField);
		StackPanel addRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8.0 };
		addRow.Children.Add(Kit.Button(look, L("AddBtn"), delegate { AddFromField(); }));
		addRow.Children.Add(Kit.Text(L("AddHint"), 10.5, Kit.Regular, look.Secondary, wrap: true));
		side.Children.Add(addRow);
		side.Children.Add(Kit.Text(L("QueueTitle"), 12.0, Kit.Semibold, look.Label));
		queuePanel = new StackPanel { Spacing = 4.0 };
		ScrollViewer scroller = new ScrollViewer
		{
			Content = queuePanel,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
		};
		scroller.MaxHeight = 330.0;
		side.Children.Add(scroller);
		membersText = Kit.Text("", 11.0, Kit.Regular, look.Secondary, wrap: true);
		side.Children.Add(membersText);
		main.Children.Add(side);
		Grid.SetRow(main, 1);
		root.Children.Add(main);

		controlsPanel = new StackPanel { Spacing = 6.0 };
		Grid.SetRow(controlsPanel, 2);
		root.Children.Add(controlsPanel);

		nowText = Kit.Text("", 12.5, Kit.Semibold, look.Label, wrap: true);
		controlsPanel.Children.Add(nowText);

		Grid transport = new Grid { ColumnSpacing = 8.0 };
		transport.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		transport.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		transport.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		transport.ColumnDefinitions.Add(new ColumnDefinition());
		transport.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		transport.Children.Add(Kit.Button(look, L("PrevBtn"), delegate { SendControl("prev", null, null, 0.0, -1, 0.0); }));
		Border playButton = Kit.Button(look, L("PlayBtn"), delegate
		{
			if (lastPlaying)
			{
				SendControl("pause", null, null, 0.0, -1, lastPosition);
			}
			else
			{
				SendControl("play", null, null, 0.0, -1, lastPosition);
			}
		});
		playLabel = (TextBlock)playButton.Child;
		Grid.SetColumn(playButton, 1);
		transport.Children.Add(playButton);
		Border nextButton = Kit.Button(look, L("NextBtn"), delegate { SendControl("next", null, null, 0.0, -1, 0.0); });
		Grid.SetColumn(nextButton, 2);
		transport.Children.Add(nextButton);
		seekSlider = new MacSlider(look, double.NaN, 0.0);
		seekSlider.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(seekSlider, 3);
		transport.Children.Add(seekSlider);
		timeText = Kit.Text("0:00 / 0:00", 11.0, Kit.Regular, look.Secondary);
		timeText.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(timeText, 4);
		transport.Children.Add(timeText);
		seekSlider.AddHandler(UIElement.PointerReleasedEvent, (PointerEventHandler)delegate
		{
			if (lastDuration > 0)
			{
				SendControl("seek", null, null, 0.0, -1, seekSlider.Value * lastDuration);
			}
		}, handledEventsToo: true);
		controlsPanel.Children.Add(transport);

		base.Content = root;
		base.AppWindow.Closing += delegate(AppWindow _, AppWindowClosingEventArgs e)
		{
			e.Cancel = true;
			Close_();
		};
		App.StateChanged += ShapedWindow.Guarded("jam: state", delegate
		{
			if (Shown)
			{
				RefreshFromSettings();
			}
		});
	}

	public void Open()
	{
		try
		{
			if (!Shown)
			{
				Place();
				base.AppWindow.Show(activateWindow: true);
				Activate();
				Shown = true;
				_ = InitWebAsync();
			}
			else
			{
				Activate();
			}
			forceApply = true;
			RefreshFromSettings();
		}
		catch (Exception e)
		{
			Log.Error("jam: window open", e);
		}
	}

	public void Close_()
	{
		if (Shown)
		{
			Shown = false;
			SendMode(false);
			base.AppWindow.Hide();
			this.Closed_?.Invoke();
		}
	}

	private void Place()
	{
		MonitorInfo monitor = Monitors.Primary();
		double scale = monitor.Scale > 0 ? monitor.Scale : 1.0;
		int w = (int)Math.Round(1064.0 * scale);
		int h = (int)Math.Round(700.0 * scale);
		Native.RECT work = monitor.Work;
		int x = work.Left + Math.Max(0, (work.Right - work.Left - w) / 2);
		int y = work.Top + Math.Max(0, (work.Bottom - work.Top - h) / 3);
		base.AppWindow.MoveAndResize(new RectInt32(x, y, w, h));
	}

	private async Task InitWebAsync()
	{
		if (webInitStarted)
		{
			return;
		}
		webInitStarted = true;
		try
		{
			await webView.EnsureCoreWebView2Async();
			CoreWebView2 core = webView.CoreWebView2;
			string folder = Path.Combine(AppContext.BaseDirectory, "Assets", "Jam");
			if (Directory.Exists(folder))
			{
				core.SetVirtualHostNameToFolderMapping("melora.local", folder, CoreWebView2HostResourceAccessKind.Allow);
				core.Navigate("https://melora.local/player.html");
			}
			else
			{
				Log.Warn("jam: player page folder missing (" + folder + ")");
				statusText.Text = L("PlayerMissing");
			}
			core.WebMessageReceived += delegate(CoreWebView2 _, CoreWebView2WebMessageReceivedEventArgs e)
			{
				ShapedWindow.Guarded("jam: player message", delegate { OnPlayerMessage(e.TryGetWebMessageAsString()); })();
			};
		}
		catch (Exception e)
		{
			Log.Error("jam: player init", e);
			statusText.Text = L("PlayerMissing");
		}
	}

	private void OnPlayerMessage(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		try
		{
			using JsonDocument doc = JsonDocument.Parse(text);
			JsonElement root = doc.RootElement;
			string type = root.TryGetProperty("type", out var typeElement) && typeElement.ValueKind == JsonValueKind.String ? typeElement.GetString() ?? "" : "";
			string? videoId = root.TryGetProperty("videoId", out var idElement) && idElement.ValueKind == JsonValueKind.String ? idElement.GetString() : null;
			double position = root.TryGetProperty("position", out var posElement) && posElement.ValueKind == JsonValueKind.Number ? posElement.GetDouble() : 0.0;
			bool playing = root.TryGetProperty("playing", out var playElement) && playElement.ValueKind == JsonValueKind.True;
			double duration = root.TryGetProperty("duration", out var durElement) && durElement.ValueKind == JsonValueKind.Number ? durElement.GetDouble() : 0.0;
			string? title = root.TryGetProperty("title", out var titleElement) && titleElement.ValueKind == JsonValueKind.String ? titleElement.GetString() : null;
			switch (type)
			{
			case "ready":
				webReady = true;
				SendMode(true);
				forceApply = true;
				RefreshFromSettings();
				break;
			case "state":
				if (root.TryGetProperty("seek", out var seekElement) && seekElement.ValueKind == JsonValueKind.True)
				{
					SendControl("seek", videoId, title, duration, -1, position);
				}
				else
				{
					SendControl(playing ? "play" : "pause", videoId, title, duration, -1, position);
				}
				break;
			case "meta":
				SendControl("meta", videoId, title, duration, -1, position);
				break;
			case "report":
				lastPosition = position;
				if (duration > 0)
				{
					lastDuration = duration;
				}
				if (!seekSlider.Dragging && lastDuration > 0)
				{
					seekSlider.Set(Math.Clamp(position / lastDuration, 0.0, 1.0));
				}
				timeText.Text = FormatTime(position) + " / " + FormatTime(lastDuration);
				SendJson(new { action = "report", videoId, position, playing, duration, title });
				break;
			case "ended":
				SendControl("ended", videoId, title, duration, -1, position);
				break;
			case "error":
				blockedId = videoId;
				statusText.Text = L("EmbedBlocked");
				break;
			}
		}
		catch (Exception e)
		{
			Log.Warn("jam: player message (" + e.Message + ")");
		}
	}

	private static string FormatTime(double seconds)
	{
		if (seconds < 0 || double.IsNaN(seconds))
		{
			seconds = 0;
		}
		TimeSpan span = TimeSpan.FromSeconds(seconds);
		return span.Hours > 0 ? span.ToString(@"h\:mm\:ss") : span.ToString(@"m\:ss");
	}

	private void AddFromField()
	{
		string? id = VideoIdFrom(addField.Text ?? "");
		if (id == null)
		{
			statusText.Text = L("BadLink");
			return;
		}
		addField.Text = "";
		SendControl("add", id, null, 0.0, -1, 0.0);
	}

	private static string? VideoIdFrom(string text)
	{
		text = (text ?? "").Trim();
		if (text.Length == 11 && text.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'))
		{
			return text;
		}
		Match match = Regex.Match(text, @"(?:v=|youtu\.be/|/shorts/|/embed/|/live/)([A-Za-z0-9_-]{11})");
		return match.Success ? match.Groups[1].Value : null;
	}

	private void SendMode(bool on)
	{
		try
		{
			((App)Application.Current).Send(new UiMessage
			{
				Type = "command",
				Name = "jam.yt",
				Arg = on ? 1 : 0,
				Text = "{\"action\":\"mode\"}"
			});
		}
		catch (Exception e)
		{
			Log.Warn("jam: mode (" + e.Message + ")");
		}
	}

	private void SendJson(object payload)
	{
		try
		{
			((App)Application.Current).Send(new UiMessage
			{
				Type = "command",
				Name = "jam.yt",
				Text = JsonSerializer.Serialize(payload)
			});
		}
		catch (Exception e)
		{
			Log.Warn("jam: send (" + e.Message + ")");
		}
	}

	private void SendControl(string action, string? videoId, string? title, double duration, int index, double position)
	{
		SendJson(new { action, videoId, title, duration, index, position });
	}

	private void RefreshFromSettings()
	{
		string role = OtherText("jamRole", "");
		bool inRoom = role.Length > 0;
		controlsPanel.Opacity = inRoom ? 1.0 : 0.45;
		controlsPanel.IsHitTestVisible = inRoom;
		string members = OtherText("jamMembers", "");
		membersText.Text = members;
		membersText.Visibility = members.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		if (blockedId == null)
		{
			statusText.Text = OtherText("jamStatus", "");
		}

		string ytJson = OtherText("jamYt", "");
		if (ytJson.Length == 0)
		{
			nowText.Text = inRoom ? L("Empty") : L("JoinFirst");
			queuePanel.Children.Clear();
			queueSignature = "";
			return;
		}
		try
		{
			using JsonDocument doc = JsonDocument.Parse(ytJson);
			JsonElement state = doc.RootElement;
			int version = state.TryGetProperty("version", out var versionElement) && versionElement.ValueKind == JsonValueKind.Number ? versionElement.GetInt32() : 0;
			bool playing = state.TryGetProperty("playing", out var playElement) && playElement.ValueKind == JsonValueKind.True;
			lastPlaying = playing;
			playLabel.Text = playing ? L("PauseBtn") : L("PlayBtn");
			int index = state.TryGetProperty("index", out var indexElement) && indexElement.ValueKind == JsonValueKind.Number ? indexElement.GetInt32() : -1;
			string? videoId = state.TryGetProperty("videoId", out var idElement) && idElement.ValueKind == JsonValueKind.String ? idElement.GetString() : null;
			if (blockedId != null && blockedId != videoId)
			{
				blockedId = null;
				statusText.Text = OtherText("jamStatus", "");
			}

			List<(string Id, string Title, double Duration, string AddedBy)> items = new List<(string, string, double, string)>();
			if (state.TryGetProperty("items", out var itemsElement) && itemsElement.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item in itemsElement.EnumerateArray())
				{
					string id = item.TryGetProperty("videoId", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString() ?? "" : "";
					string itemTitle = item.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() ?? "" : id;
					double itemDuration = item.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetDouble() : 0.0;
					string by = item.TryGetProperty("addedBy", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() ?? "" : "";
					items.Add((id, itemTitle, itemDuration, by));
				}
			}

			string currentTitle = (index >= 0 && index < items.Count) ? items[index].Title : "";
			nowText.Text = videoId == null ? (inRoom ? L("Empty") : L("JoinFirst")) : ("♪ " + (currentTitle.Length > 0 ? currentTitle : videoId));
			if (index >= 0 && index < items.Count && items[index].Duration > 0)
			{
				lastDuration = items[index].Duration;
			}

			string signature = version + "|" + string.Join(";", items.ConvertAll(item => item.Id + ":" + item.Title));
			if (signature != queueSignature)
			{
				queueSignature = signature;
				RebuildQueue(items, index);
			}

			if (webReady && (forceApply || version != appliedVersion))
			{
				appliedVersion = version;
				forceApply = false;
				_ = webView.ExecuteScriptAsync("window.meloraApply(" + ytJson + ")");
			}
		}
		catch (Exception e)
		{
			Log.Warn("jam: apply state (" + e.Message + ")");
		}
	}

	private void RebuildQueue(List<(string Id, string Title, double Duration, string AddedBy)> items, int currentIndex)
	{
		queuePanel.Children.Clear();
		if (items.Count == 0)
		{
			queuePanel.Children.Add(Kit.Text(L("Empty"), 11.0, Kit.Regular, look.Secondary, wrap: true));
			return;
		}
		for (int i = 0; i < items.Count; i++)
		{
			int captured = i;
			(string id, string title, double duration, string addedBy) = items[i];
			bool current = i == currentIndex;
			Grid row = new Grid { ColumnSpacing = 8.0, Padding = new Thickness(8.0, 6.0, 8.0, 6.0) };
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			row.ColumnDefinitions.Add(new ColumnDefinition());
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			row.Background = Look.Brush(current ? look.Primary(0.14) : Colors.Transparent);
			row.CornerRadius = new CornerRadius(8.0);
			row.Children.Add(Kit.Text(current ? "›" : " ", 12.0, Kit.Bold, Look.Brush(look.Accent)));
			StackPanel texts = new StackPanel { Spacing = 1.0 };
			texts.Children.Add(Kit.Text(title.Length > 0 ? title : id, 11.5, current ? Kit.Semibold : Kit.Regular, look.Label, wrap: true));
			string meta = (addedBy.Length > 0 ? addedBy : "") + (duration > 0 ? ((addedBy.Length > 0) ? " · " : "") + FormatTime(duration) : "");
			if (meta.Length > 0)
			{
				texts.Children.Add(Kit.Text(meta, 10.0, Kit.Regular, look.Secondary));
			}
			Grid.SetColumn(texts, 1);
			row.Children.Add(texts);
			Border remove = Kit.Button(look, L("RemoveBtn"), delegate { SendControl("remove", null, null, 0.0, captured, 0.0); });
			Grid.SetColumn(remove, 3);
			row.Children.Add(remove);
			Kit.Tap(row, delegate
			{
				if (!current)
				{
					SendControl("jump", null, null, 0.0, captured, 0.0);
				}
			});
			queuePanel.Children.Add(row);
		}
	}
}
