using System;
using System.Linq;
using Melora.Desktop;
using Melora.Lyrics;
using Windows.System;

namespace Melora.App;

internal static class LyricsSeams
{
	public static SceneLyrics Scene(LyricsHost.Snapshot s)
	{
		return new SceneLyrics(Enum.Parse<SceneLyricsStatus>(s.Status.ToString()), s.Lines.Select((LyricLine l) => new SceneLyricLine(l.Id, l.Time, l.Text)).ToList());
	}

	public static void OnUi(DispatcherQueue queue, string what, Action run)
	{
		if (queue.HasThreadAccess)
		{
			Guard.Run(what, run);
			return;
		}
		queue.TryEnqueue(delegate
		{
			Guard.Run(what, run);
		});
	}
}
