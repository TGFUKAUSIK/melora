using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Melora.Diagnostics;
using Melora.Storage;

namespace Melora.Wallpapers;

public sealed class WallpaperSpanKeeper(IDesktop desktop, IWallpaperPosition windows, ISpanMemory memory)
{
	public const int FuseAfter = 2;

	public const string FuseKey = "wallpaperSpanFuse";

	public const string PicturesKey = "wallpaperSpanPictures";

	private int failures;

	public Action? Changing { get; set; }

	public string? Problem { get; private set; }

	public SpanOutcome Apply(bool on, bool byHand)
	{
		if (!on)
		{
			return PutBack() switch
			{
				SpanRestore.Restored => SpanOutcome.Restored, 
				SpanRestore.LeftAsIs => Changed(), 
				SpanRestore.Failed => SpanOutcome.NotYet, 
				_ => SpanOutcome.Nothing, 
			};
		}
		if (memory.Before.HasValue && !byHand)
		{
			WallpaperPosition position;
			try
			{
				position = windows.Position;
			}
			catch (Exception ex)
			{
				Log.Warn("wallpaper span: the position not read (" + ex.Message + ") — looked at again later");
				return SpanOutcome.NotYet;
			}
			if (position == WallpaperPosition.Span)
			{
				return SpanOutcome.Nothing;
			}
			if (PutBack() != SpanRestore.Failed)
			{
				return Changed();
			}
			return SpanOutcome.NotYet;
		}
		while (true)
		{
			try
			{
				Spread();
				return SpanOutcome.Spanned;
			}
			catch (Exception ex2)
			{
				Log.Warn("wallpaper span: not set (" + ex2.Message + ")");
				PutBack();
				if (!byHand)
				{
					return SpanOutcome.NotYet;
				}
				if (++failures >= 2)
				{
					Problem = "set";
					return SpanOutcome.Tripped;
				}
			}
		}
	}

	private SpanOutcome Changed()
	{
		Problem = "changed";
		Log.Info("wallpaper span: another position was picked in Windows — Melora's switch is off");
		return SpanOutcome.ChangedOutside;
	}

	private void Spread()
	{
		WallpaperPosition position = windows.Position;
		bool flag = !memory.Before.HasValue || position != WallpaperPosition.Span;
		if (flag)
		{
			memory.Before = position;
		}
		if (position != WallpaperPosition.Span)
		{
			Aside();
			windows.Position = WallpaperPosition.Span;
			if (windows.Position != WallpaperPosition.Span)
			{
				throw new InvalidOperationException("Windows kept its own position");
			}
		}
		Log.Info($"wallpaper span: on (Windows had {memory.Before})");
		SpreadPicture(flag);
	}

	private void SpreadPicture(bool fresh)
	{
		try
		{
			if (windows.PlainPicture)
			{
				SpanPictures spanPictures = OneForAll();
				if (fresh || memory.Pictures == null)
				{
					memory.Pictures = spanPictures;
				}
				if (spanPictures != null)
				{
					Aside();
					desktop.Set(spanPictures.Spread);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn("wallpaper span: the one picture not set (" + ex.Message + ") — the displays keep their own");
		}
	}

	private SpanPictures? OneForAll()
	{
		IReadOnlyList<string> monitors = desktop.Monitors;
		if (monitors.Count < 2)
		{
			return null;
		}
		string text = desktop.Wallpaper(monitors[0]);
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (string item in monitors.Skip(1))
		{
			string text2 = desktop.Wallpaper(item);
			if (!MeloraData.Same(text2, text))
			{
				dictionary[item] = text2;
			}
		}
		if (dictionary.Count <= 0)
		{
			return null;
		}
		return new SpanPictures(text, dictionary);
	}

	public SpanRestore PutBack()
	{
		WallpaperPosition? before = memory.Before;
		if (before.HasValue)
		{
			WallpaperPosition valueOrDefault = before.GetValueOrDefault();
			try
			{
				WallpaperPosition position = windows.Position;
				bool num = position == WallpaperPosition.Span;
				if (num && valueOrDefault != WallpaperPosition.Span)
				{
					Aside();
					windows.Position = valueOrDefault;
				}
				PicturesBack();
				memory.Before = null;
				if (memory.Pictures != null)
				{
					memory.Pictures = null;
				}
				Log.Info(num ? $"wallpaper span: off, Windows' {valueOrDefault} back" : $"wallpaper span: Windows is at {position}, picked there since — left as it is");
				return num ? SpanRestore.Restored : SpanRestore.LeftAsIs;
			}
			catch (Exception ex)
			{
				Log.Warn($"wallpaper span: Windows' {valueOrDefault} not put back ({ex.Message}) — tried again later");
				return SpanRestore.Failed;
			}
		}
		if (memory.Pictures != null)
		{
			memory.Pictures = null;
		}
		return SpanRestore.NothingKept;
	}

	private void PicturesBack()
	{
		SpanPictures pictures = memory.Pictures;
		if ((object)pictures == null || !windows.PlainPicture)
		{
			return;
		}
		foreach (var (monitor, text3) in pictures.Monitors)
		{
			try
			{
				if (!string.IsNullOrWhiteSpace(text3) && MeloraData.Same(desktop.Wallpaper(monitor), pictures.Spread))
				{
					Aside();
					desktop.Set(text3, monitor);
				}
			}
			catch (Exception ex)
			{
				Log.Warn("wallpaper span: a display's own picture not put back (" + ex.Message + ")");
			}
		}
	}

	private void Aside()
	{
		try
		{
			Changing?.Invoke();
		}
		catch (Exception ex)
		{
			Log.Warn("wallpaper span: Melora's windows not out of explorer's way (" + ex.Message + ")");
		}
	}

	public void Reset()
	{
		failures = 0;
		Problem = null;
	}

	public static WallpaperPosition? Kept(IReadOnlyDictionary<string, JsonElement>? other)
	{
		if (other == null || !other.TryGetValue("wallpaperSpanBefore", out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var value2) || !Enum.IsDefined((WallpaperPosition)value2))
		{
			return null;
		}
		return (WallpaperPosition)value2;
	}

	public static JsonElement ToJson(WallpaperPosition position)
	{
		return JsonSerializer.SerializeToElement((int)position, SpanJson.Default.Int32);
	}

	public static SpanPictures? KeptPictures(IReadOnlyDictionary<string, JsonElement>? other)
	{
		if (other == null || !other.TryGetValue("wallpaperSpanPictures", out var value) || value.ValueKind != JsonValueKind.Object)
		{
			return null;
		}
		try
		{
			SpanPictures spanPictures = value.Deserialize(SpanJson.Default.SpanPictures);
			object result;
			if ((object)spanPictures != null)
			{
				string spread = spanPictures.Spread;
				if (spread != null && spread.Length > 0)
				{
					Dictionary<string, string> monitors = spanPictures.Monitors;
					if (monitors != null && monitors.Values.All((string x) => x != null))
					{
						result = spanPictures;
						goto IL_0086;
					}
				}
			}
			result = null;
			goto IL_0086;
			IL_0086:
			return (SpanPictures?)result;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	public static JsonElement ToJson(SpanPictures pictures)
	{
		return JsonSerializer.SerializeToElement(pictures, SpanJson.Default.SpanPictures);
	}
}
