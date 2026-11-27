using System;

namespace Melora.Ipc;

public static class Previews
{
	public const string Name = "preview";

	public const string Lock = "lock";

	public const string Desktop = "desktop";

	public const string WallpaperFx = "wallpaperFx";

	public const string Background = "background";

	public const string Clock = "clock";

	public const string Player = "player";

	public const int MostPixels = 960;

	public const int LeastPixels = 48;

	public const int QuietMs = 150;

	public static bool Known(string? kind, string? part)
	{
		switch (kind)
		{
		case "lock":
		{
			bool result;
			switch (part)
			{
			case null:
			case "background":
			case "clock":
			case "player":
				result = true;
				break;
			default:
				result = false;
				break;
			}
			return result;
		}
		case "desktop":
		{
			bool result;
			switch (part)
			{
			case null:
			case "clock":
			case "player":
				result = true;
				break;
			default:
				result = false;
				break;
			}
			return result;
		}
		case "wallpaperFx":
			return part == null;
		default:
			return false;
		}
	}

	public static bool ShowsClock(string kind, string? part)
	{
		if (!(kind == "lock"))
		{
			if (kind == "desktop")
			{
				return (part == null || part == "clock") ? true : false;
			}
			return false;
		}
		bool result;
		switch (part)
		{
		case null:
		case "background":
		case "clock":
			result = true;
			break;
		default:
			result = false;
			break;
		}
		return result;
	}

	public static UiMessage Ask(long number, string kind, string? part, int width, int height)
	{
		var (width2, height2) = Size(width, height);
		return new UiMessage
		{
			Type = "command",
			Name = "preview",
			Preview = new PreviewMessage
			{
				Number = number,
				Kind = kind,
				Part = part,
				Width = width2,
				Height = height2
			}
		};
	}

	public static PreviewMessage? Asked(UiMessage m)
	{
		if (!(m.Type != "command") && !(m.Name != "preview"))
		{
			PreviewMessage preview = m.Preview;
			if (preview != null)
			{
				if (preview.Number <= 0 || !Known(preview.Kind, preview.Part))
				{
					return null;
				}
				var (width, height) = Size(preview.Width, preview.Height);
				return new PreviewMessage
				{
					Number = preview.Number,
					Kind = preview.Kind,
					Part = preview.Part,
					Width = width,
					Height = height
				};
			}
		}
		return null;
	}

	public static UiMessage Answer(PreviewMessage asked, string path, int width, int height)
	{
		return new UiMessage
		{
			Type = "preview",
			Preview = new PreviewMessage
			{
				Number = asked.Number,
				Kind = asked.Kind,
				Part = asked.Part,
				Width = width,
				Height = height,
				Path = path
			}
		};
	}

	public static UiMessage Failed(PreviewMessage asked, string problem)
	{
		return new UiMessage
		{
			Type = "preview",
			Preview = new PreviewMessage
			{
				Number = asked.Number,
				Kind = asked.Kind,
				Part = asked.Part,
				Width = asked.Width,
				Height = asked.Height,
				Problem = problem
			}
		};
	}

	public static PreviewMessage? Answered(UiMessage m)
	{
		if (m.Type == "preview")
		{
			PreviewMessage preview = m.Preview;
			if (preview != null && preview.Number > 0 && Known(preview.Kind, preview.Part))
			{
				return preview;
			}
		}
		return null;
	}

	public static (int Width, int Height) Size(int width, int height)
	{
		double num = Math.Max(48, width);
		double num2 = Math.Max(48, height);
		double num3 = Math.Min(1.0, Math.Min(960.0 / num, 960.0 / num2));
		return (Width: Math.Clamp((int)Math.Round(num * num3), 48, 960), Height: Math.Clamp((int)Math.Round(num2 * num3), 48, 960));
	}

	public static string Slot(string kind, string? part)
	{
		if (part != null)
		{
			return kind + "-" + part;
		}
		return kind;
	}

	public static string FileName(PreviewMessage asked)
	{
		return $"{Slot(asked.Kind, asked.Part)}-{asked.Number}.png";
	}
}
