using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Melora.Live;

public readonly record struct LiveSwitchTiming(string Scene, string? Stage, bool First, long Asked, long Began, long Made, long Shaders)
{
	private string Since
	{
		get
		{
			if (!First)
			{
				return "the switch";
			}
			return "the stage started";
		}
	}

	public string Line(long presented, long frequency, bool lost = false)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(42, 4, invariantCulture);
		handler.AppendFormatted(MadeIn(frequency));
		handler.AppendLiteral(", its first frame presented at +");
		handler.AppendFormatted(Ms(Asked, presented, frequency));
		handler.AppendLiteral(" ms after ");
		handler.AppendFormatted(Since);
		handler.AppendFormatted(lost ? " (the device was lost at it)" : "");
		return string.Create(invariantCulture, ref handler);
	}

	public string LostLine(long lost, long frequency)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(74, 3, invariantCulture);
		handler.AppendFormatted(MadeIn(frequency));
		handler.AppendLiteral(", the device was lost at +");
		handler.AppendFormatted(Ms(Asked, lost, frequency));
		handler.AppendLiteral(" ms after ");
		handler.AppendFormatted(Since);
		handler.AppendLiteral(", before its first frame was presented");
		return string.Create(invariantCulture, ref handler);
	}

	private string MadeIn(long frequency)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(59, 5, invariantCulture);
		handler.AppendLiteral("live wallpaper timing: ");
		handler.AppendFormatted(Scene);
		string stage = Stage;
		handler.AppendFormatted((stage != null && stage.Length > 0) ? (" on " + stage) : "");
		handler.AppendLiteral(" made in ");
		handler.AppendFormatted(Ms(Began, Made, frequency));
		handler.AppendLiteral(" ms ");
		handler.AppendLiteral("(shaders ");
		handler.AppendFormatted(Ms(0L, Shaders, frequency));
		handler.AppendLiteral(" ms) from +");
		handler.AppendFormatted(Ms(Asked, Began, frequency));
		handler.AppendLiteral(" ms");
		return string.Create(invariantCulture, ref handler);
	}

	public static string LostMaking(string scene, string? stage, bool first, long asked, long lost, long frequency)
	{
		IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
		DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(91, 4, invariantCulture);
		handler.AppendLiteral("live wallpaper timing: ");
		handler.AppendFormatted(scene);
		object value;
		if (stage != null && stage.Length > 0)
		{
			value = " on " + stage;
		}
		else
		{
			value = "";
		}
		handler.AppendFormatted((string?)value);
		handler.AppendLiteral(", the device was lost at +");
		handler.AppendFormatted(Ms(asked, lost, frequency));
		handler.AppendLiteral(" ms ");
		handler.AppendLiteral("after ");
		handler.AppendFormatted(first ? "the stage started" : "the switch");
		handler.AppendLiteral(", while the scene was being made");
		return string.Create(invariantCulture, ref handler);
	}

	public static long Ms(long from, long to, long frequency)
	{
		if (frequency > 0 && to > from)
		{
			return (long)Math.Round((double)(to - from) * 1000.0 / (double)frequency);
		}
		return 0L;
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Scene = ");
		builder.Append((object?)Scene);
		builder.Append(", Stage = ");
		builder.Append((object?)Stage);
		builder.Append(", First = ");
		builder.Append(First.ToString());
		builder.Append(", Asked = ");
		builder.Append(Asked.ToString());
		builder.Append(", Began = ");
		builder.Append(Began.ToString());
		builder.Append(", Made = ");
		builder.Append(Made.ToString());
		builder.Append(", Shaders = ");
		builder.Append(Shaders.ToString());
		return true;
	}
}
