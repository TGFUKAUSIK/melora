using System;
using System.Collections.Generic;
using System.Linq;
using Melora.Lock;
using Melora.Lyrics;
using Melora.Rendering;
using Melora.Rendering.Lyrics;
using Melora.Settings;
using Windows.System;

namespace Melora.App;

internal sealed class LockLyricsFeed : ILockLyrics
{
	private readonly Func<MeloraSettings> settings;

	private LyricsHost.Snapshot? seen;

	private IReadOnlyList<LockLyricLine> lines = Array.Empty<LockLyricLine>();

	private LyricsHost Host { get; }

	public string Song { get; set; } = "";

	public LockLyricsStatus Status => Enum.Parse<LockLyricsStatus>(Host.Current.Status.ToString());

	public IReadOnlyList<LockLyricLine> Lines
	{
		get
		{
			LyricsHost.Snapshot current = Host.Current;
			if ((object)current != seen)
			{
				seen = current;
				lines = current.Lines.Select((LyricLine l) => new LockLyricLine(l.Id, l.Time, l.Text)).ToList();
			}
			return lines;
		}
	}

	private LyricsStyle Style => LyricsLook.Style(settings().LyricsStyle);

	public bool WordStyle => Style != LyricsStyle.Lines;

	public bool WhiteBackdrop => LyricsLook.Effective(Style, LyricsLook.Backdrop(settings().LyricsBackdrop)) == LyricsBackdrop.White;

	public bool OpenOnLock => settings().LyricsOpenOnLock;

	public bool KeepScreenOn => settings().LyricsKeepScreenOn;

	public event Action? Changed;

	public LockLyricsFeed(LyricsHost lyrics, DispatcherQueue queue, Func<MeloraSettings> settings)
	{
		LockLyricsFeed lockLyricsFeed = this;
		this.settings = settings;
		Host = lyrics;
		lyrics.Changed += delegate
		{
			LyricsSeams.OnUi(queue, "Melora lock: lyrics", delegate
			{
				lockLyricsFeed.Changed?.Invoke();
			});
		};
	}

	public LyricsFrame? Frame(double position, bool playing, Artwork? art)
	{
		LyricsHost.Snapshot current = Host.Current;
		if (current.Key != Song)
		{
			return null;
		}
		MeloraSettings s = settings();
		IReadOnlyList<LyricWord> words = current.Words;
		double position2 = position + LyricsOffset.ForKey(s, Song);
		LyricsStatus status = current.Status;
		return new LyricsFrame(LyricsScene.From(s, words, position2, art, 0.0, 0.5, null, status) with
		{
			Translations = current.Translations
		}, playing);
	}
}
