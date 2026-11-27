using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Melora.Audio;

namespace Melora.Platform.Audio;

public static class AudioProbe
{
	public static string Describe()
	{
		StringBuilder stringBuilder = new StringBuilder();
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		using (CoreAudioOutputs coreAudioOutputs = new CoreAudioOutputs())
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			IFormatProvider formatProvider = invariantCulture;
			IFormatProvider provider = formatProvider;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder2, formatProvider);
			handler.AppendLiteral("Outputs (");
			handler.AppendFormatted(coreAudioOutputs.Outputs.Count);
			handler.AppendLiteral("):");
			stringBuilder3.AppendLine(provider, ref handler);
			foreach (OutputDevice output in coreAudioOutputs.Outputs)
			{
				bool flag = output.Id == coreAudioOutputs.DefaultId;
				stringBuilder2 = stringBuilder.Append(flag ? "  * " : "    ");
				StringBuilder stringBuilder4 = stringBuilder2;
				formatProvider = invariantCulture;
				IFormatProvider provider2 = formatProvider;
				handler = new StringBuilder.AppendInterpolatedStringHandler(3, 2, stringBuilder2, formatProvider);
				handler.AppendFormatted(output.Name);
				handler.AppendLiteral(" [");
				handler.AppendFormatted(output.Kind);
				handler.AppendLiteral("]");
				stringBuilder4.Append(provider2, ref handler);
				if (flag)
				{
					stringBuilder2 = stringBuilder;
					StringBuilder stringBuilder5 = stringBuilder2;
					formatProvider = invariantCulture;
					IFormatProvider provider3 = formatProvider;
					handler = new StringBuilder.AppendInterpolatedStringHandler(9, 2, stringBuilder2, formatProvider);
					handler.AppendLiteral(" volume ");
					handler.AppendFormatted(coreAudioOutputs.Volume * 100.0, "0");
					handler.AppendLiteral("%");
					handler.AppendFormatted(coreAudioOutputs.Muted ? " muted" : "");
					stringBuilder5.Append(provider3, ref handler);
				}
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder6 = stringBuilder2;
				formatProvider = invariantCulture;
				IFormatProvider provider4 = formatProvider;
				handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder2, formatProvider);
				handler.AppendLiteral("  ");
				handler.AppendFormatted(output.Id);
				stringBuilder6.AppendLine(provider4, ref handler);
			}
			if (coreAudioOutputs.DefaultId == null)
			{
				stringBuilder.AppendLine("  (no default output)");
			}
		}
		using (CoreAudioMixer coreAudioMixer = new CoreAudioMixer())
		{
			coreAudioMixer.WaitReady(TimeSpan.FromSeconds(5L));
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder7 = stringBuilder2;
			IFormatProvider formatProvider = invariantCulture;
			IFormatProvider provider5 = formatProvider;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(25, 2, stringBuilder2, formatProvider);
			handler.AppendLiteral("Apps (");
			handler.AppendFormatted(coreAudioMixer.Apps.Count);
			handler.AppendLiteral("), per-app output ");
			handler.AppendFormatted(coreAudioMixer.PerAppOutputSupported ? "supported" : "not supported");
			handler.AppendLiteral(":");
			stringBuilder7.AppendLine(provider5, ref handler);
			IReadOnlyDictionary<string, double> dictionary = coreAudioMixer.ReadPeaks();
			foreach (AppAudio app in coreAudioMixer.Apps)
			{
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder8 = stringBuilder2;
				formatProvider = invariantCulture;
				IFormatProvider provider6 = formatProvider;
				handler = new StringBuilder.AppendInterpolatedStringHandler(16, 4, stringBuilder2, formatProvider);
				handler.AppendLiteral("    ");
				handler.AppendFormatted(app.Name);
				handler.AppendLiteral(": volume ");
				handler.AppendFormatted(app.Volume * 100.0, "0");
				handler.AppendLiteral("%");
				handler.AppendFormatted(app.Muted ? " muted" : "");
				handler.AppendLiteral(", ");
				handler.AppendFormatted(app.Active ? "active" : "inactive");
				stringBuilder8.Append(provider6, ref handler);
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder9 = stringBuilder2;
				formatProvider = invariantCulture;
				IFormatProvider provider7 = formatProvider;
				handler = new StringBuilder.AppendInterpolatedStringHandler(16, 2, stringBuilder2, formatProvider);
				handler.AppendLiteral(", output ");
				handler.AppendFormatted(app.OutputId ?? "default");
				handler.AppendLiteral(", peak ");
				handler.AppendFormatted(dictionary.GetValueOrDefault(app.Key), "0.00");
				stringBuilder9.Append(provider7, ref handler);
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder10 = stringBuilder2;
				formatProvider = invariantCulture;
				IFormatProvider provider8 = formatProvider;
				handler = new StringBuilder.AppendInterpolatedStringHandler(4, 2, stringBuilder2, formatProvider);
				handler.AppendLiteral("  [");
				handler.AppendFormatted(app.Key);
				handler.AppendLiteral("]");
				handler.AppendFormatted((app.IconPath != null) ? "" : " (no icon)");
				stringBuilder10.AppendLine(provider8, ref handler);
			}
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder11 = stringBuilder2;
			formatProvider = invariantCulture;
			IFormatProvider provider9 = formatProvider;
			handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder2, formatProvider);
			handler.AppendLiteral("Master peak ");
			handler.AppendFormatted(coreAudioMixer.ReadMasterPeak(), "0.00");
			stringBuilder11.AppendLine(provider9, ref handler);
		}
		return stringBuilder.ToString();
	}
}
