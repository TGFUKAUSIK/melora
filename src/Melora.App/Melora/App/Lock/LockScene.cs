using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using Melora.Animation;
using Melora.App.Desktop;
using Melora.Audio;
using Melora.Desktop;
using Melora.Diagnostics;
using Melora.Localization;
using Melora.Lock;
using Melora.Lyrics;
using Melora.Media;
using Melora.Rendering;
using Melora.Rendering.Lyrics;
using Melora.Settings;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.System;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App.Lock;

internal sealed class LockScene : IDisposable
{
	private sealed record WordAnchor(double Position, DateTimeOffset At, bool Playing, Artwork? Art);

	private readonly LockPainter p;

	private readonly CardPainter cardPaint;

	private readonly Painter vinylPaint;

	private readonly Compositor c;

	private readonly float w;

	private readonly float h;

	private readonly float scale;

	private readonly double u;

	private readonly double top;

	private readonly CompositionEasingFunction ease;

	private readonly CompositionEasingFunction linear;

	private readonly CompositionEasingFunction easeInOut;

	private readonly CompositionEasingFunction easeOut;

	private readonly ContainerVisual wallpaper;

	private readonly ContainerVisual player;

	private readonly ContainerVisual card;

	private readonly ContainerVisual normalCard;

	private readonly ContainerVisual bareCard;

	private readonly ContainerVisual vinyl;

	private readonly ContainerVisual lyricsBox;

	private readonly ContainerVisual corner;

	private readonly ContainerVisual cover;

	private readonly ContainerVisual disc;

	private readonly SpriteVisual coverShadow;

	private readonly SpriteVisual hint;

	private readonly SpriteVisual sheen;

	private readonly SpriteVisual vinylShadow;

	private readonly SpriteVisual lyricsList;

	private readonly SpriteVisual fontButton;

	private readonly SpriteVisual fontCard;

	private SpriteVisual? wallpaperSprite;

	private SpriteVisual? normalScrub;

	private SpriteVisual? bareScrub;

	private SpriteVisual? normalBody;

	private SpriteVisual? bareBody;

	private readonly CompositionRoundedRectangleGeometry coverClip;

	private readonly CompositionSurfaceBrush lyricsBrush;

	private readonly List<SpriteVisual> bars = new List<SpriteVisual>();

	private Track? track;

	private Artwork? art;

	private Artwork? quietPicture;

	private bool quiet;

	private ID2D1Bitmap1? backdrop;

	private (Artwork? Source, double Radius, double Saturation, bool Frosted) backdropMade;

	private LockBackdropKind backKind;

	private Artwork? backPicture;

	private double blur = 1.0;

	private readonly ContainerVisual liveLayer;

	private SpriteVisual? under;

	private SpriteVisual? frost;

	private SpriteVisual? film;

	private double frostRadius;

	private LockClockFont clockFont;

	private bool clockGlass;

	private bool record = true;

	private string glass = "liquid";

	private bool coverHintSeen;

	private bool lyricsHintSeen;

	private IReadOnlyList<OutputDevice> outputs = Array.Empty<OutputDevice>();

	private string? currentOutput;

	private double volume;

	private bool portable;

	private ILockLyrics? lyrics;

	private int currentLine = -1;

	private double lyricsRow;

	private string? hintShown;

	private bool fontHovered;

	private double? scrubDrag;

	private bool volumeDrag;

	private int deviceTop;

	private ContainerVisual? dots;

	private readonly SpriteVisual press;

	private volatile WordAnchor wordAnchor = new WordAnchor(0.0, DateTimeOffset.Now, Playing: false, null);

	private LyricsStage? wordStage;

	private SpriteVisual? wordSprite;

	private bool wordStageFailed;

	private bool wordStageMaking;

	private bool lastStage;

	private int wordStageRebuilds;

	private readonly DispatcherQueue? queue = DispatcherQueue.GetForCurrentThread();

	private readonly ContainerVisual sceneLayer;

	private readonly SpriteVisual face;

	private string faceDrawn = "";

	private readonly HashSet<Visual> leaving = new HashSet<Visual>();

	private static readonly double[] speeds = new double[4] { 7.1, 9.3, 6.2, 8.4 };

	private static readonly double[] phases = new double[4] { 0.0, 1.7, 3.1, 4.6 };

	private bool disposed;

	private readonly IDisposable? weather;

	public ContainerVisual Root { get; }

	public LockMode Mode { get; private set; }

	public bool ShowDevices { get; private set; }

	public bool FontsOpen { get; private set; }

	public Func<double> Position { get; set; } = () => 0.0;

	public double LyricLead { get; set; } = LyricsLook.Lead;

	public Action<bool, bool>? HintsSeen { get; set; }

	public bool Still { get; init; }

	public Func<DateTime> Clock { get; init; } = () => DateTime.Now;

	public double U => u;

	public double CardOpacity { get; private set; } = 1.0;

	private double CoverShadowMargin => (CardLook.Clamp(CardOpacity) >= 1.0) ? 6 : 12;

	public Func<double, bool, Artwork?, LyricsFrame?>? WordFrame { get; init; }

	public DesktopStyle? SceneView { get; private set; }

	public ContainerVisual SceneLayer => sceneLayer;

	public float Zoom { get; }

	public float RootScale => scale;

	public double PlayerSize { get; }

	public double ClockSize { get; }

	public bool Quiet => quiet;

	public ContainerVisual LiveLayer => liveLayer;

	public LockBackdropKind BackdropKind => backKind;

	private bool PlayerHidden
	{
		get
		{
			if (!quiet)
			{
				return SceneView.HasValue;
			}
			return true;
		}
	}

	private bool FaceOn
	{
		get
		{
			if (!SceneView.HasValue || quiet)
			{
				return Stage;
			}
			return true;
		}
	}

	internal Visual PlayerVisual => player;

	private bool WantStage
	{
		get
		{
			if (!Still && !quiet && !SceneView.HasValue && Mode == LockMode.Lyrics && WordFrame != null)
			{
				ILockLyrics lockLyrics = lyrics;
				if (lockLyrics != null && lockLyrics.WordStyle)
				{
					return lockLyrics.Status == LockLyricsStatus.Synced;
				}
				return false;
			}
			return false;
		}
	}

	private bool Stage
	{
		get
		{
			if (WantStage)
			{
				if (wordStage == null)
				{
					return wordStageMaking;
				}
				return true;
			}
			return false;
		}
	}

	public bool BackgroundCovered { get; private set; }

	public Action? BackgroundCoveredChanged { get; set; }

	public bool LyricsShowing
	{
		get
		{
			if (Mode == LockMode.Lyrics && !quiet)
			{
				return !SceneView.HasValue;
			}
			return false;
		}
	}

	public bool ScrubHeld => scrubDrag.HasValue;

	public bool VolumeHeld => volumeDrag;

	public static Func<ContainerVisual, Vector2, IDisposable?>? WeatherHook { get; set; }

	public LockScene(LockPainter painter, float width, float height, float monitorScale, bool still = false, double playerSize = 1.0, double cardOpacity = 1.0, double clockSize = 1.0)
	{
		LockScene lockScene = this;
		p = painter;
		c = painter.Compositor;
		cardPaint = new CardPainter(painter);
		CardOpacity = CardLook.Clamp(cardOpacity);
		Zoom = (float)LockLayout.Zoom(width, height);
		w = width / Zoom;
		h = height / Zoom;
		scale = monitorScale * Zoom;
		Still = still;
		vinylPaint = new Painter(painter.G, painter.Fonts)
		{
			Scale = scale
		};
		PlayerSize = Looks.Size(playerSize);
		ClockSize = LockClockLook.Size(clockSize);
		(double, double) tuple = LockPlayerFit.Sized(w, h, PlayerSize, ClockSize);
		u = tuple.Item1;
		top = tuple.Item2;
		ease = c.CreateCubicBezierEasingFunction(new Vector2((float)LockLayout.Ease.X1, (float)LockLayout.Ease.Y1), new Vector2((float)LockLayout.Ease.X2, (float)LockLayout.Ease.Y2));
		linear = c.CreateLinearEasingFunction();
		easeInOut = c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f));
		easeOut = c.CreateCubicBezierEasingFunction(new Vector2(0f, 0f), new Vector2(0.58f, 1f));
		Root = c.CreateContainerVisual();
		Root.Size = new Vector2(w, h);
		wallpaper = Container(Root, w, h);
		liveLayer = Container(wallpaper, width, height);
		liveLayer.Scale = new Vector3(1f / Zoom, 1f / Zoom, 1f);
		if (!still)
		{
			weather = WeatherHook?.Invoke(Container(Root, w, h), new Vector2(w, h));
		}
		sceneLayer = Container(Root, width, height);
		sceneLayer.Scale = new Vector3(1f / Zoom, 1f / Zoom, 1f);
		face = c.CreateSpriteVisual();
		face.Size = new Vector2(w, h);
		face.Opacity = 0f;
		Root.Children.InsertAtTop(face);
		player = Container(Root, (float)(LockLayout.Window.Width * u), (float)(LockLayout.Window.Height * u));
		player.Offset = new Vector3((float)(((double)w - LockLayout.Window.Width * u) / 2.0), (float)top, 0f);
		lyricsBox = Container(player, (float)(LockLayout.LyricsSize.Width * u), (float)(LockLayout.LyricsSize.Height * u));
		lyricsBox.Offset = new Vector3((float)((LockLayout.LyricsCenter.X - LockLayout.LyricsSize.Width / 2.0) * u), (float)((LockLayout.LyricsCenter.Y - LockLayout.LyricsSize.Height / 2.0) * u), 0f);
		lyricsList = c.CreateSpriteVisual();
		lyricsList.Size = lyricsBox.Size;
		lyricsBrush = c.CreateSurfaceBrush();
		lyricsBrush.Stretch = CompositionStretch.None;
		lyricsBrush.HorizontalAlignmentRatio = 0f;
		lyricsBrush.VerticalAlignmentRatio = 0f;
		lyricsBrush.Scale = new Vector2(1f / scale, 1f / scale);
		CompositionLinearGradientBrush compositionLinearGradientBrush = c.CreateLinearGradientBrush();
		compositionLinearGradientBrush.StartPoint = new Vector2(0f, 0f);
		compositionLinearGradientBrush.EndPoint = new Vector2(0f, 1f);
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0f, Windows.UI.Color.FromArgb(0, 0, 0, 0)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0.18f, Windows.UI.Color.FromArgb(byte.MaxValue, 0, 0, 0)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(0.82f, Windows.UI.Color.FromArgb(byte.MaxValue, 0, 0, 0)));
		compositionLinearGradientBrush.ColorStops.Add(c.CreateColorGradientStop(1f, Windows.UI.Color.FromArgb(0, 0, 0, 0)));
		CompositionMaskBrush compositionMaskBrush = c.CreateMaskBrush();
		compositionMaskBrush.Source = lyricsBrush;
		compositionMaskBrush.Mask = compositionLinearGradientBrush;
		lyricsList.Brush = compositionMaskBrush;
		lyricsBox.Children.InsertAtTop(lyricsList);
		card = Container(player, 0f, 0f);
		normalCard = Container(card, 0f, 0f);
		bareCard = Container(card, 0f, 0f);
		float vd = (float)(120.0 * u);
		vinyl = Container(player, 0f, 0f);
		vinylShadow = c.CreateSpriteVisual();
		disc = c.CreateContainerVisual();
		sheen = c.CreateSpriteVisual();
		Visual[] array = new Visual[3] { vinylShadow, disc, sheen };
		foreach (Visual visual in array)
		{
			visual.Size = new Vector2(vd, vd);
			visual.AnchorPoint = new Vector2(0.5f, 0.5f);
			vinyl.Children.InsertAtTop(visual);
		}
		disc.CenterPoint = Vector3.Zero;
		vinylShadow.Offset = new Vector3(0f, vd * 0.065f, 0f);
		vinylShadow.Brush = p.Brush(new Vector2(vd, vd), scale, delegate(ID2D1DeviceContext ctx)
		{
			lockScene.p.Blurred(ctx, (double)vd * 0.08, delegate(ID2D1DeviceContext x)
			{
				using ID2D1SolidColorBrush brush = x.CreateSolidColorBrush(LockPainter.Black(0.45));
				x.FillEllipse(new Ellipse(new Vector2(vd / 2f, vd / 2f), vd / 2f * 0.98f, vd / 2f * 0.98f), brush);
			});
		});
		sheen.Brush = vinylPaint.VinylSheen(vd);
		coverShadow = c.CreateSpriteVisual();
		coverShadow.AnchorPoint = new Vector2(0.5f, 0.5f);
		player.Children.InsertAtTop(coverShadow);
		cover = c.CreateContainerVisual();
		cover.AnchorPoint = new Vector2(0.5f, 0.5f);
		coverClip = c.CreateRoundedRectangleGeometry();
		cover.Clip = c.CreateGeometricClip(coverClip);
		player.Children.InsertAtTop(cover);
		DrawCoverShadow();
		hint = c.CreateSpriteVisual();
		hint.AnchorPoint = new Vector2(0.5f, 0.5f);
		hint.Opacity = 0f;
		player.Children.InsertAtTop(hint);
		press = c.CreateSpriteVisual();
		press.AnchorPoint = new Vector2(0.5f, 0.5f);
		press.Opacity = 0f;
		player.Children.InsertAtTop(press);
		corner = Container(Root, (float)ClockFontCorner.Expanded.Width, (float)ClockFontCorner.Expanded.Height);
		corner.Offset = new Vector3(w - corner.Size.X, h - corner.Size.Y, 0f);
		fontCard = c.CreateSpriteVisual();
		fontCard.Size = new Vector2((float)ClockFontCorner.Card.Width, (float)ClockFontCorner.Card.Height);
		fontCard.Offset = new Vector3(22f, 22f, 0f);
		fontCard.CenterPoint = new Vector3(fontCard.Size.X, fontCard.Size.Y, 0f);
		fontCard.Opacity = 0f;
		fontCard.Scale = new Vector3(0.5f, 0.5f, 1f);
		corner.Children.InsertAtTop(fontCard);
		fontButton = c.CreateSpriteVisual();
		float num2 = 34f;
		fontButton.Size = new Vector2(num2, num2);
		fontButton.CenterPoint = new Vector3(num2 / 2f, num2 / 2f, 0f);
		fontButton.Offset = new Vector3(corner.Size.X - 22f - num2, corner.Size.Y - 22f - num2, 0f);
		corner.Children.InsertAtTop(fontButton);
	}

	private ContainerVisual Container(ContainerVisual parent, float width, float height)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(width, height);
		parent.Children.InsertAtTop(containerVisual);
		return containerVisual;
	}

	public void Set(Track? song, Artwork? picture, LockClockFont font, bool glassClock, bool withRecord, string cardGlass, bool coverSeen, bool lyricsSeen, ILockLyrics? words, Artwork? wallpaperPicture = null)
	{
		track = song;
		art = picture;
		quiet = song == null;
		quietPicture = wallpaperPicture;
		clockFont = font;
		clockGlass = glassClock;
		record = withRecord;
		glass = cardGlass;
		coverHintSeen = coverSeen;
		lyricsHintSeen = lyricsSeen;
		lyrics = words;
		player.Opacity = ((!PlayerHidden) ? 1 : 0);
		DrawWallpaper();
		DrawCover();
		DrawCards();
		DrawLyrics();
		DrawCorner();
		Place(animated: false);
	}

	public void SetOutputs(IReadOnlyList<OutputDevice> list, string? current, double level, bool laptop)
	{
		bool flag = outputs.SequenceEqual(list) && currentOutput == current && portable == laptop;
		bool flag2 = volume == level;
		outputs = list;
		currentOutput = current;
		volume = level;
		portable = laptop;
		deviceTop = Math.Clamp(deviceTop, 0, Math.Max(0, list.Count - 3));
		if (track == null)
		{
			return;
		}
		if (flag)
		{
			if (ShowDevices && !flag2)
			{
				DrawCards(fade: false, visibleOnly: true);
			}
		}
		else
		{
			DrawCards();
		}
	}

	public void SetTrack(Track? song)
	{
		Track track = this.track;
		this.track = song;
		if (!(song == null))
		{
			if (track?.Title != song.Title || track?.Artist != song.Artist || track?.Playing != song.Playing || track?.Shuffle != song.Shuffle || track?.Video != song.Video)
			{
				DrawCards(track?.Title != song.Title || track?.Artist != song.Artist);
			}
			Spin(song.Playing);
			UpdateScrub();
		}
	}

	public void SetQuiet(bool nowQuiet, Track? song, Artwork? wallpaperPicture)
	{
		if (nowQuiet != quiet)
		{
			quiet = nowQuiet;
			if (nowQuiet)
			{
				quietPicture = wallpaperPicture;
			}
			else if (song != null)
			{
				track = song;
			}
			if (nowQuiet && ShowDevices)
			{
				ShowDevices = false;
			}
			DrawWallpaper(fade: true, 0.5);
			DrawCards();
			DrawLyrics();
			Float(player, "Opacity", (!PlayerHidden) ? 1 : 0, delegate(float v)
			{
				player.Opacity = v;
			}, !Still, 0.5, easeInOut);
			Place(animated: false);
			Spin(track?.Playing ?? false);
			UpdateScrub();
		}
	}

	public void SetArtwork(Artwork? picture)
	{
		if (!(picture?.Key == art?.Key))
		{
			art = picture;
			if (wordStage != null)
			{
				Anchor();
				wordStage.Poke();
			}
			if (!quiet && backKind == LockBackdropKind.Cover)
			{
				DrawWallpaper(fade: true);
			}
			DrawCover(!quiet);
		}
	}

	public void SetClock(LockClockFont font, bool glassClock)
	{
		clockFont = font;
		clockGlass = glassClock;
		DrawWallpaper(fade: true, 0.35);
		DrawCorner();
		DrawFace();
	}

	public void Minute()
	{
		DrawWallpaper();
		DrawCorner();
		DrawFace();
	}

	public void LyricsChanged()
	{
		currentLine = -1;
		DrawLyrics();
		if (WantStage != lastStage)
		{
			Place(!Still);
		}
		wordStage?.Poke();
	}

	public void Go(LockMode next, bool animated = true)
	{
		Mode = next;
		if (next != LockMode.Normal)
		{
			coverHintSeen = true;
		}
		if (next == LockMode.Lyrics)
		{
			lyricsHintSeen = true;
		}
		HintsSeen?.Invoke(coverHintSeen, lyricsHintSeen);
		if (!record || next == LockMode.Normal)
		{
			DrawCards();
		}
		Place(animated && !Still);
		if (next == LockMode.Lyrics)
		{
			UpdateLyrics(animated);
		}
	}

	public void ShowScene(DesktopStyle? style, bool animated = true)
	{
		if (style != SceneView)
		{
			SceneView = style;
			if (style.HasValue && ShowDevices)
			{
				ShowDevices = false;
				DrawCards();
			}
			Float(player, "Opacity", (!PlayerHidden) ? 1 : 0, delegate(float v)
			{
				player.Opacity = v;
			}, animated && !Still, 0.5, easeInOut);
			Spin(track?.Playing ?? false);
			Place(animated && !Still);
			if (!style.HasValue)
			{
				UpdateScrub();
			}
		}
	}

	public void SetBackdrop(LockBackdropKind kind, Artwork? picture, double blurAmount, bool fade = true, bool draw = true)
	{
		blurAmount = (double.IsFinite(blurAmount) ? Math.Clamp(blurAmount, 0.0, 1.0) : 1.0);
		if (kind != backKind || picture != backPicture || !(Math.Abs(blurAmount - blur) < 1E-06))
		{
			backKind = kind;
			backPicture = picture;
			blur = blurAmount;
			if (draw && wallpaperSprite != null)
			{
				DrawWallpaper(fade, 0.5);
			}
		}
	}

	private void Face(bool animated)
	{
		bool faceOn = FaceOn;
		if (faceOn)
		{
			DrawFace();
		}
		Float(face, "Opacity", faceOn ? 1 : 0, delegate(float v)
		{
			face.Opacity = v;
		}, animated, 0.35, easeInOut);
	}

	private void DrawFace()
	{
		ILockLyrics? lockLyrics = lyrics;
		bool dark = lockLyrics != null && lockLyrics.WhiteBackdrop && (Stage || SceneView == DesktopStyle.Words);
		DateTime now = Clock();
		string text = $"{LockText.Date(now)}|{LockText.Time(now)}|{clockFont}|{clockGlass}|{dark}|{ClockSize}";
		if (!(text == faceDrawn) && FaceOn)
		{
			faceDrawn = text;
			CompositionBrush brush = face.Brush;
			face.Brush = p.Brush(new Vector2(w, h), scale, delegate(ID2D1DeviceContext ctx)
			{
				p.LockFace(ctx, w, now, clockFont, clockGlass && !dark, dark, 0f, ClockSize);
			});
			if (brush is CompositionSurfaceBrush compositionSurfaceBrush)
			{
				(compositionSurfaceBrush.Surface as IDisposable)?.Dispose();
				compositionSurfaceBrush.Dispose();
			}
		}
	}

	public void ToggleDevices(bool? on = null)
	{
		ShowDevices = on ?? (!ShowDevices);
		if (ShowDevices)
		{
			deviceTop = 0;
		}
		volumeDrag = false;
		DrawCards(fade: true);
		Place(!Still);
	}

	public void ToggleFonts(bool? on = null)
	{
		FontsOpen = on ?? (!FontsOpen);
		DrawCorner();
		Spring spring = new Spring(0.36, 0.82);
		if (Still)
		{
			fontCard.Opacity = (FontsOpen ? 1 : 0);
			fontCard.Scale = (FontsOpen ? Vector3.One : new Vector3(0.5f, 0.5f, 1f));
			return;
		}
		Float(fontCard, "Opacity", FontsOpen ? 1 : 0, delegate(float v)
		{
			fontCard.Opacity = v;
		}, animated: true, 0.3);
		SpringScale(fontCard, FontsOpen ? 1f : 0.5f, spring);
	}

	private void SpringScale(Visual v, float to, Spring spring)
	{
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		float x = v.Scale.X;
		double num = Math.Max(0.05, spring.SettleTime(x - to, 0.0));
		int num2 = 40;
		for (int i = 1; i <= num2; i++)
		{
			double t = num * (double)i / (double)num2;
			float num3 = to + (float)spring.At(t, x - to, 0.0).Offset;
			vector3KeyFrameAnimation.InsertKeyFrame((float)i / (float)num2, new Vector3(num3, num3, 1f), linear);
		}
		vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num);
		v.StopAnimation("Scale");
		v.StartAnimation("Scale", vector3KeyFrameAnimation);
	}

	private void UpdateWordStage()
	{
		ShowWordStage();
		if (Stage != BackgroundCovered)
		{
			BackgroundCovered = Stage;
			BackgroundCoveredChanged?.Invoke();
		}
	}

	private void ShowWordStage()
	{
		bool flag = (lastStage = WantStage);
		if (flag && wordStage == null && !wordStageMaking && !wordStageFailed)
		{
			Func<double, bool, Artwork?, LyricsFrame?> frame = WordFrame;
			if (frame != null && queue != null)
			{
				Anchor();
				wordStageMaking = true;
				LyricsStage.CreateOn(queue, delegate
				{
					WordAnchor wordAnchor = this.wordAnchor;
					double arg = wordAnchor.Position + (wordAnchor.Playing ? (DateTimeOffset.Now - wordAnchor.At).TotalSeconds : 0.0);
					return frame(arg, wordAnchor.Playing, wordAnchor.Art);
				}, (int)Math.Round(w * scale), (int)Math.Round(h * scale), p.Fonts, visible: true, delegate(LyricsStage? made)
				{
					Guard.Run("Melora lock: the words' stage", delegate
					{
						WordStageMade(made);
					});
				});
			}
		}
		if (wordStage != null && !(wordSprite == null))
		{
			wordStage.Visible = flag;
			Float(wordSprite, "Opacity", flag ? 1 : 0, delegate(float v)
			{
				wordSprite.Opacity = v;
			}, animated: true);
		}
	}

	private void WordStageMade(LyricsStage? made)
	{
		wordStageMaking = false;
		if (disposed)
		{
			if (made != null)
			{
				LyricsStage.Release(made);
			}
			return;
		}
		if (made == null)
		{
			wordStageFailed = true;
			Place(animated: true);
			return;
		}
		wordStage = made;
		made.DeviceLost += delegate
		{
			queue?.TryEnqueue(delegate
			{
				Guard.Run("Melora lock: words' device lost", delegate
				{
					WordStageLost(made);
				});
			});
		};
		wordSprite = c.CreateSpriteVisual();
		wordSprite.Size = new Vector2(w, h);
		wordSprite.Opacity = 0f;
		wordSprite.Brush = made.Brush(c);
		Root.Children.InsertAbove(wordSprite, wallpaper);
		Anchor();
		made.Poke();
		UpdateWordStage();
	}

	private void WordStageLost(LyricsStage lostOne)
	{
		if (wordStage == lostOne)
		{
			LyricsStage.Release(lostOne);
			wordStage = null;
			if (wordSprite != null)
			{
				Root.Children.Remove(wordSprite);
				wordSprite = null;
			}
			if (++wordStageRebuilds > 3)
			{
				wordStageFailed = true;
			}
			Place(animated: false);
		}
	}

	private void Anchor()
	{
		wordAnchor = new WordAnchor(Position(), DateTimeOffset.Now, track?.Playing ?? false, art);
	}

	private void Place(bool animated)
	{
		UpdateWordStage();
		LockPlacement lockPlacement = LockLayout.Place(Mode, record, Stage, ShowDevices);
		_ = Mode;
		float num = (float)u;
		Vec3(card, "Offset", new Vector3((float)lockPlacement.CardCenterX * num, (float)lockPlacement.CardTop * num, 0f), delegate(Vector3 v)
		{
			card.Offset = v;
		}, animated);
		Vec3(card, "Scale", new Vector3((float)lockPlacement.CardScale, (float)lockPlacement.CardScale, 1f), delegate(Vector3 v)
		{
			card.Scale = v;
		}, animated);
		Float(card, "Opacity", (float)lockPlacement.CardOpacity, delegate(float v)
		{
			card.Opacity = v;
		}, animated);
		Float(normalCard, "Opacity", (!lockPlacement.Bare) ? 1 : 0, delegate(float v)
		{
			normalCard.Opacity = v;
		}, animated);
		Float(bareCard, "Opacity", lockPlacement.Bare ? 1 : 0, delegate(float v)
		{
			bareCard.Opacity = v;
		}, animated);
		Vec3(vinyl, "Offset", new Vector3((float)lockPlacement.VinylCenter.X * num, (float)lockPlacement.VinylCenter.Y * num, 0f), delegate(Vector3 v)
		{
			vinyl.Offset = v;
		}, animated);
		float num2 = (float)(lockPlacement.VinylSize / 120.0);
		Vec3(vinyl, "Scale", new Vector3(num2, num2, 1f), delegate(Vector3 v)
		{
			vinyl.Scale = v;
		}, animated);
		Float(vinyl, "Opacity", (float)lockPlacement.VinylOpacity, delegate(float v)
		{
			vinyl.Opacity = v;
		}, animated);
		float num3 = (float)lockPlacement.CoverSize * num;
		Vector3 vector = new Vector3((float)lockPlacement.CoverCenter.X * num, (float)lockPlacement.CoverCenter.Y * num, 0f);
		Vec3(cover, "Offset", vector, delegate(Vector3 v)
		{
			cover.Offset = v;
		}, animated);
		Vec2(cover, "Size", new Vector2(num3, num3), delegate(Vector2 v)
		{
			cover.Size = v;
		}, animated);
		Vec2(coverClip, "Size", new Vector2(num3, num3), delegate(Vector2 v)
		{
			coverClip.Size = v;
		}, animated);
		Vec2(coverClip, "CornerRadius", new Vector2((float)lockPlacement.CoverRadius * num, (float)lockPlacement.CoverRadius * num), delegate(Vector2 v)
		{
			coverClip.CornerRadius = v;
		}, animated);
		Float(cover, "Opacity", (float)lockPlacement.CoverOpacity, delegate(float v)
		{
			cover.Opacity = v;
		}, animated);
		float num4 = num3 * (float)((LockLayout.CoverSize + 2.0 * CoverShadowMargin) / LockLayout.CoverSize);
		Vec3(coverShadow, "Offset", vector + new Vector3(0f, 2f * num, 0f), delegate(Vector3 v)
		{
			coverShadow.Offset = v;
		}, animated);
		Vec2(coverShadow, "Size", new Vector2(num4, num4), delegate(Vector2 v)
		{
			coverShadow.Size = v;
		}, animated);
		Float(coverShadow, "Opacity", (lockPlacement.CoverShadow && lockPlacement.CoverOpacity > 0.0) ? 1 : 0, delegate(float v)
		{
			coverShadow.Opacity = v;
		}, animated);
		Vector3 vector2 = new Vector3((float)((LockLayout.LyricsCenter.X - LockLayout.LyricsSize.Width / 2.0) * u), (float)((LockLayout.LyricsCenter.Y - LockLayout.LyricsSize.Height / 2.0) * u), 0f);
		Vec3(lyricsBox, "Offset", vector2 + new Vector3((Mode == LockMode.Lyrics) ? 0f : (-40f * num), 0f, 0f), delegate(Vector3 v)
		{
			lyricsBox.Offset = v;
		}, animated);
		Float(lyricsBox, "Opacity", (float)lockPlacement.LyricsOpacity, delegate(float v)
		{
			lyricsBox.Opacity = v;
		}, animated);
		DrawHint(lockPlacement, animated);
		Face(animated);
	}

	private void Float(CompositionObject o, string property, float to, Action<float> set, bool animated, double seconds = 0.65, CompositionEasingFunction? curve = null)
	{
		o.StopAnimation(property);
		if (!animated)
		{
			set(to);
			return;
		}
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, curve ?? ease);
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(seconds);
		o.StartAnimation(property, scalarKeyFrameAnimation);
	}

	private void Vec2(CompositionObject o, string property, Vector2 to, Action<Vector2> set, bool animated)
	{
		o.StopAnimation(property);
		if (!animated)
		{
			set(to);
			return;
		}
		Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
		vector2KeyFrameAnimation.InsertKeyFrame(1f, to, ease);
		vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.65);
		o.StartAnimation(property, vector2KeyFrameAnimation);
	}

	private void Vec3(CompositionObject o, string property, Vector3 to, Action<Vector3> set, bool animated)
	{
		o.StopAnimation(property);
		if (!animated)
		{
			set(to);
			return;
		}
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		vector3KeyFrameAnimation.InsertKeyFrame(1f, to, ease);
		vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.65);
		o.StartAnimation(property, vector3KeyFrameAnimation);
	}

	private void Spin(bool on)
	{
		if (!Still)
		{
			if (!on || PlayerHidden)
			{
				disc.StopAnimation("RotationAngleInDegrees");
				Bars(playing: false);
				return;
			}
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			float num = disc.RotationAngleInDegrees % 360f;
			scalarKeyFrameAnimation.InsertKeyFrame(0f, num, linear);
			scalarKeyFrameAnimation.InsertKeyFrame(1f, num + 360f, linear);
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(1.8);
			scalarKeyFrameAnimation.IterationBehavior = AnimationIterationBehavior.Forever;
			disc.StartAnimation("RotationAngleInDegrees", scalarKeyFrameAnimation);
			Bars(playing: true);
		}
	}

	private void DrawWallpaper(bool fade = false, double seconds = 0.45)
	{
		bool live = backKind == LockBackdropKind.Live;
		Artwork artwork = ((backKind != LockBackdropKind.Cover) ? backPicture : (quiet ? quietPicture : art));
		double num = LockBackdrops.BlurRadius(blur);
		double num2 = LockBackdrops.Saturation(backKind, quiet);
		bool flag = live && p.Frosts(num);
		bool flag2 = backdrop == null || backdropMade.Source != artwork || backdropMade.Radius != num || backdropMade.Saturation != num2 || backdropMade.Frosted != flag;
		if (flag2)
		{
			backdrop?.Dispose();
			backdrop = p.Backdrop(artwork, w, h, scale, num, num2, 0.16, flag);
			backdropMade = (Source: artwork, Radius: num, Saturation: num2, Frosted: flag);
		}
		double darken = LockBackdrops.Darken(quiet);
		DateTime now = Clock();
		if (live)
		{
			LiveUnder(flag2 || under == null, darken);
		}
		ID2D1Bitmap1 still = backdrop;
		CompositionSurfaceBrush brush = p.Brush(new Vector2(w, h), scale, delegate(ID2D1DeviceContext ctx)
		{
			if (!live)
			{
				LockPainter.DrawBackdrop(ctx, still, w, h, darken);
			}
			p.LockFace(ctx, w, now, clockFont, clockGlass, dark: false, 0f, ClockSize);
		});
		SpriteVisual sprite = c.CreateSpriteVisual();
		sprite.Size = new Vector2(w, h);
		sprite.Brush = brush;
		SpriteVisual old = wallpaperSprite;
		wallpaperSprite = sprite;
		wallpaper.Children.InsertAtTop(sprite);
		if (!live)
		{
			StillOver(fade && old != null);
		}
		if (old == null)
		{
			return;
		}
		if (!fade || Still)
		{
			Drop(wallpaper, old);
			return;
		}
		sprite.Opacity = 0f;
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Float(sprite, "Opacity", 1f, delegate(float v)
		{
			sprite.Opacity = v;
		}, animated: true, seconds, easeInOut);
		if (live)
		{
			Float(old, "Opacity", 0f, delegate(float v)
			{
				old.Opacity = v;
			}, animated: true, seconds, easeInOut);
		}
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("Melora Lock: the wallpaper's fade", delegate
			{
				Drop(wallpaper, old);
			});
		};
	}

	private void LiveUnder(bool newPicture, double darken)
	{
		if (newPicture)
		{
			SpriteVisual spriteVisual = c.CreateSpriteVisual();
			spriteVisual.Size = new Vector2(w, h);
			ID2D1Bitmap1 still = backdrop;
			spriteVisual.Brush = p.Brush(new Vector2(w, h), scale, delegate(ID2D1DeviceContext ctx)
			{
				LockPainter.DrawBackdrop(ctx, still, w, h, 0.0);
			});
			wallpaper.Children.InsertBelow(spriteVisual, liveLayer);
			SpriteVisual spriteVisual2 = under;
			under = spriteVisual;
			if (spriteVisual2 != null)
			{
				Drop(wallpaper, spriteVisual2);
			}
		}
		if (film == null)
		{
			film = c.CreateSpriteVisual();
			film.Size = new Vector2(w, h);
			wallpaper.Children.InsertAbove(film, liveLayer);
		}
		CompositionBrush brush = film.Brush;
		film.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(darken * 255.0), 0, 0, 0));
		brush?.Dispose();
		double num = LockBackdrops.BlurRadius(blur);
		if (!(frost != null) || !(Math.Abs(frostRadius - num) < 1E-06))
		{
			if (frost != null)
			{
				Drop(wallpaper, frost);
			}
			frost = p.Frost(new Vector2(w, h), num);
			frostRadius = num;
			if (frost != null)
			{
				wallpaper.Children.InsertAbove(frost, liveLayer);
			}
		}
	}

	private void StillOver(bool fade)
	{
		if (under == null && frost == null && film == null)
		{
			return;
		}
		SpriteVisual spriteVisual = under;
		SpriteVisual spriteVisual2 = frost;
		SpriteVisual spriteVisual3 = film;
		SpriteVisual oldFilm = spriteVisual3;
		SpriteVisual oldFrost = spriteVisual2;
		SpriteVisual oldUnder = spriteVisual;
		under = null;
		frost = null;
		film = null;
		frostRadius = 0.0;
		if (!fade || Still || oldUnder == null)
		{
			Go();
			return;
		}
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Float(oldUnder, "Opacity", 1f, delegate(float v)
		{
			oldUnder.Opacity = v;
		}, animated: true, 0.55);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("Melora Lock: the live background's still", Go);
		};
		void Go()
		{
			if (oldUnder != null)
			{
				Drop(wallpaper, oldUnder);
			}
			if (oldFrost != null)
			{
				Drop(wallpaper, oldFrost);
			}
			if (oldFilm != null)
			{
				Drop(wallpaper, oldFilm);
			}
		}
	}

	private void DrawCover(bool fade = false)
	{
		float big = (float)(305.0 * u);
		Artwork picture = art;
		Swap(cover, p.Brush(new Vector2(big, big), scale, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF value = new RectangleF(0f, 0f, big, big);
			if (picture == null)
			{
				using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.Gray(0.3)))
				{
					ctx.FillRectangle(value, brush);
					return;
				}
			}
			ID2D1Bitmap1 bitmap = LockPainter.ArtBitmap(ctx, picture);
			LockPainter.DrawFill(ctx, bitmap, picture.Width, picture.Height, value);
		}), fade);
		Swap(disc, vinylPaint.VinylDisc(art, (float)(120.0 * u)), fade);
	}

	private void DrawCoverShadow()
	{
		float s = (float)(LockLayout.CoverSize * u);
		float m = (float)(CoverShadowMargin * u);
		CompositionBrush brush = coverShadow.Brush;
		coverShadow.Brush = p.Brush(new Vector2(s + 2f * m, s + 2f * m), scale, delegate(ID2D1DeviceContext ctx)
		{
			cardPaint.CoverShadow(ctx, s, m, (float)u, (float)(6.0 * u), CardOpacity);
		});
		Release(brush);
	}

	public void SetCardOpacity(double opacity)
	{
		opacity = CardLook.Clamp(opacity);
		if (opacity != CardOpacity)
		{
			CardOpacity = opacity;
			DrawCoverShadow();
			DrawCards();
			Place(animated: false);
		}
	}

	private void Swap(ContainerVisual holder, CompositionBrush brush, bool fade)
	{
		SpriteVisual sprite = c.CreateSpriteVisual();
		sprite.RelativeSizeAdjustment = Vector2.One;
		sprite.Brush = brush;
		List<Visual> list = holder.Children.ToList();
		holder.Children.InsertAtTop(sprite);
		if (!fade || Still || list.Count == 0)
		{
			foreach (Visual item in list)
			{
				Drop(holder, item);
			}
			return;
		}
		List<Visual> old = list.Where((Visual v) => !leaving.Contains(v)).ToList();
		foreach (Visual item2 in old)
		{
			leaving.Add(item2);
		}
		sprite.Opacity = 0f;
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		Float(sprite, "Opacity", 1f, delegate(float v)
		{
			sprite.Opacity = v;
		}, animated: true, 0.45, easeInOut);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("Melora Lock: a cover's fade", delegate
			{
				foreach (Visual item3 in old)
				{
					leaving.Remove(item3);
					Drop(holder, item3);
				}
			});
		};
	}

	private void DrawCards(bool fade = false, bool visibleOnly = false)
	{
		bool flag = !record && Mode == LockMode.Normal;
		if (!visibleOnly || !flag)
		{
			normalBody = DrawCard(normalCard, normalBody, roomy: false, fade);
			normalScrub = DrawScrub(normalCard, normalScrub, roomy: false);
		}
		if (!visibleOnly || flag)
		{
			bareBody = DrawCard(bareCard, bareBody, roomy: true, fade);
			bareScrub = DrawScrub(bareCard, bareScrub, roomy: true);
			LayBars();
		}
	}

	private float CardUnit(bool roomy)
	{
		return (float)(u * Shape(roomy).Zoom);
	}

	private static CardShape Shape(bool roomy)
	{
		if (!roomy)
		{
			return CardShape.Normal;
		}
		return CardShape.Bare;
	}

	private static LockSize Base(bool roomy)
	{
		return Shape(roomy).Base;
	}

	private CardContent Content()
	{
		return new CardContent
		{
			Track = track,
			Outputs = outputs,
			CurrentOutput = currentOutput,
			Volume = volume,
			Portable = portable,
			DeviceTop = deviceTop,
			ShowDevices = ShowDevices,
			VolumeHeld = volumeDrag,
			Glass = glass,
			Opacity = CardOpacity
		};
	}

	private SpriteVisual DrawCard(ContainerVisual holder, SpriteVisual? old, bool roomy, bool fade)
	{
		float cu = CardUnit(roomy);
		LockSize lockSize = Base(roomy);
		float num = (float)lockSize.Width * cu;
		float num2 = (float)lockSize.Height * cu;
		float m = 24f * cu;
		SpriteVisual sprite = c.CreateSpriteVisual();
		sprite.Size = new Vector2(num + 2f * m, num2 + 2f * m);
		sprite.Offset = new Vector3((0f - num) / 2f - m, 0f - m, 0f);
		CardContent content = Content();
		sprite.Brush = p.Brush(sprite.Size, scale, delegate(ID2D1DeviceContext ctx)
		{
			cardPaint.Body(ctx, m, cu, Shape(roomy), content);
		});
		holder.Children.InsertAtTop(sprite);
		if (old != null)
		{
			if (!fade || Still)
			{
				Drop(holder, old);
			}
			else
			{
				sprite.Opacity = 0f;
				Float(sprite, "Opacity", 1f, delegate(float v)
				{
					sprite.Opacity = v;
				}, animated: true, 0.4);
				CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
				Float(old, "Opacity", 0f, delegate(float v)
				{
					old.Opacity = v;
				}, animated: true, 0.4);
				compositionScopedBatch.End();
				compositionScopedBatch.Completed += delegate
				{
					Guard.Run("Melora Lock: the card's fade", delegate
					{
						Drop(holder, old);
					});
				};
			}
		}
		return sprite;
	}

	private SpriteVisual DrawScrub(ContainerVisual holder, SpriteVisual? old, bool roomy)
	{
		float num = CardUnit(roomy);
		(float Left, float Top, float Width, float Height) tuple = CardPainter.ScrubBox(Shape(roomy), num);
		float item = tuple.Left;
		float item2 = tuple.Top;
		float item3 = tuple.Width;
		float item4 = tuple.Height;
		float num2 = CardPainter.ScrubRoom(num, CardOpacity);
		SpriteVisual spriteVisual = old ?? c.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(item3 + 2f * num2, item4 + 2f * num2);
		float num3 = (float)Base(roomy).Width * num;
		spriteVisual.Offset = new Vector3((0f - num3) / 2f + item - num2, item2 - num2, 0f);
		spriteVisual.Opacity = ((!ShowDevices) ? 1 : 0);
		PaintScrub(spriteVisual, roomy);
		if (old == null)
		{
			holder.Children.InsertAtTop(spriteVisual);
		}
		return spriteVisual;
	}

	private void PaintScrub(SpriteVisual sprite, bool roomy)
	{
		float cu = CardUnit(roomy);
		(float, float, float, float) tuple = CardPainter.ScrubBox(Shape(roomy), cu);
		float inner = tuple.Item3;
		float height = tuple.Item4;
		double duration = Math.Max(track?.Duration ?? 0.0, 1.0);
		double? num = scrubDrag;
		double num2;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			num2 = valueOrDefault * duration;
		}
		else
		{
			num2 = Math.Min(Position(), duration);
		}
		double shown = num2;
		CompositionBrush brush = sprite.Brush;
		bool holding = scrubDrag.HasValue;
		double opacity = CardOpacity;
		float room = CardPainter.ScrubRoom(cu, opacity);
		sprite.Brush = p.Brush(sprite.Size, scale, delegate(ID2D1DeviceContext x)
		{
			cardPaint.Scrub(x, inner, height, room, cu, Shape(roomy), shown, duration, holding, opacity);
		});
		Release(brush);
	}

	private static void Drop(ContainerVisual holder, Visual visual)
	{
		try
		{
			if (holder.Children.Contains(visual))
			{
				holder.Children.Remove(visual);
				if (visual is SpriteVisual { Brush: var brush } spriteVisual)
				{
					spriteVisual.Brush = null;
					Release(brush);
				}
				visual.Dispose();
			}
		}
		catch (Exception ex)
		{
			Log.Warn("Melora lock: dropping a picture (" + ex.Message + ")");
		}
	}

	private static void Release(CompositionBrush? brush)
	{
		if (brush is CompositionSurfaceBrush { Surface: var surface } compositionSurfaceBrush)
		{
			compositionSurfaceBrush.Dispose();
			(surface as IDisposable)?.Dispose();
		}
	}

	public void UpdateScrub()
	{
		if (wordStage != null)
		{
			Anchor();
			wordStage.Poke();
		}
		if (!quiet && !Stage && !SceneView.HasValue)
		{
			bool flag = !record && Mode == LockMode.Normal;
			if (normalScrub != null && !flag)
			{
				normalScrub.Opacity = ((!ShowDevices) ? 1 : 0);
				PaintScrub(normalScrub, roomy: false);
			}
			if (bareScrub != null && flag)
			{
				bareScrub.Opacity = ((!ShowDevices) ? 1 : 0);
				PaintScrub(bareScrub, roomy: true);
			}
		}
	}

	private void LayBars()
	{
		foreach (SpriteVisual bar in bars)
		{
			bareCard.Children.Remove(bar);
		}
		bars.Clear();
		float num = CardUnit(roomy: true);
		LockInsets barePadding = LockLayout.BarePadding;
		float num2 = (float)LockLayout.BareCardBase.Width * num / 2f - (float)barePadding.Trailing * num - 4f * num;
		float num3 = 1.5f * num;
		float num4 = 1.3f * num;
		float num5 = 9f * num;
		float num6 = (float)(barePadding.Top + 5.0) * num + num5 / 2f;
		for (int i = 0; i < 4; i++)
		{
			SpriteVisual spriteVisual = p.G.Compositor.CreateSpriteVisual();
			spriteVisual.Size = new Vector2(num3, num5);
			spriteVisual.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(216.75), byte.MaxValue, byte.MaxValue, byte.MaxValue));
			CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
			compositionRoundedRectangleGeometry.Size = spriteVisual.Size;
			compositionRoundedRectangleGeometry.CornerRadius = new Vector2(num3 / 2f, num3 / 2f);
			spriteVisual.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
			spriteVisual.CenterPoint = new Vector3(num3 / 2f, num5 / 2f, 0f);
			spriteVisual.Offset = new Vector3(num2 - (float)(4 - i) * num3 - (float)(3 - i) * num4, num6 - num5 / 2f, 0f);
			spriteVisual.Opacity = ((!ShowDevices) ? 1 : 0);
			bareCard.Children.InsertAtTop(spriteVisual);
			bars.Add(spriteVisual);
		}
		Bars(track?.Playing ?? false);
	}

	public static double Wave(int i, double t, bool playing)
	{
		if (!playing)
		{
			return 0.0;
		}
		return 0.5 + 0.32 * Math.Sin(t * speeds[i] + phases[i]) + 0.18 * Math.Sin(t * speeds[3 - i] * 0.6 + phases[i] * 2.0);
	}

	private void Bars(bool playing)
	{
		for (int i = 0; i < bars.Count; i++)
		{
			SpriteVisual spriteVisual = bars[i];
			spriteVisual.StopAnimation("Scale");
			if (!playing || Still || quiet)
			{
				double num = (2.0 + 7.0 * Wave(i, 3.0, playing)) / 9.0;
				spriteVisual.Scale = new Vector3(1f, (float)num, 1f);
				continue;
			}
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			for (int j = 0; j <= 120; j++)
			{
				double t = 6.0 * (double)j / 120.0;
				float y = (float)((2.0 + 7.0 * Wave(i, t, playing: true)) / 9.0);
				vector3KeyFrameAnimation.InsertKeyFrame((float)j / 120f, new Vector3(1f, y, 1f), linear);
			}
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(6L);
			vector3KeyFrameAnimation.IterationBehavior = AnimationIterationBehavior.Forever;
			spriteVisual.StartAnimation("Scale", vector3KeyFrameAnimation);
		}
	}

	private void DrawHint(LockPlacement pl, bool animated)
	{
		string text = LockModes.Hint(Mode, coverHintSeen, lyricsHintSeen);
		if (text == null || ShowDevices || quiet || SceneView.HasValue)
		{
			if (hintShown != null)
			{
				Float(hint, "Opacity", 0f, delegate(float v)
				{
					hint.Opacity = v;
				}, animated);
			}
			hintShown = null;
			return;
		}
		float U = (float)u;
		if (text == hintShown)
		{
			return;
		}
		hintShown = text;
		IDWriteTextLayout layout = p.Layout(Strings.Get(text), 10f * U, Weight.Medium);
		try
		{
			float icon = 12f * U;
			float gap = 4f * U;
			float num = LockPainter.Width(layout);
			float th = LockPainter.Height(layout);
			Vector2 size = new Vector2(MathF.Ceiling(icon + gap + num + 2f), MathF.Ceiling(MathF.Max(th, icon) + 2f));
			hint.Size = size;
			hint.Brush = p.Brush(size, scale, delegate(ID2D1DeviceContext ctx)
			{
				p.Glyph(ctx, "cursorarrow.click", 10f * U, new Vector2(icon / 2f, size.Y / 2f), LockPainter.White(0.6));
				p.Text(ctx, layout, new Vector2(icon + gap, size.Y / 2f - th / 2f), LockPainter.White(0.6));
			});
			hint.Offset = new Vector3(500f * U, (float)LockLayout.HintY(Mode, pl) * U, 0f);
			hint.Opacity = 0f;
			Float(hint, "Opacity", 1f, delegate(float v)
			{
				hint.Opacity = v;
			}, animated);
		}
		finally
		{
			if ((object)layout != null)
			{
				((IDisposable)layout).Dispose();
			}
		}
	}

	private void DrawLyrics()
	{
		LockLyricsStatus lockLyricsStatus = lyrics?.Status ?? LockLyricsStatus.None;
		IReadOnlyList<LockLyricLine> readOnlyList = lyrics?.Lines ?? Array.Empty<LockLyricLine>();
		float U = (float)u;
		float width = lyricsBox.Size.X;
		float height = lyricsBox.Size.Y;
		lyricsRow = 66.0 * u;
		UpdateDots(lockLyricsStatus == LockLyricsStatus.Loading);
		string text;
		switch (lockLyricsStatus)
		{
		case LockLyricsStatus.Loading:
			lyricsBrush.Surface = p.Brush(Vector2.One, scale, delegate
			{
			}).Surface;
			return;
		case LockLyricsStatus.Synced:
		case LockLyricsStatus.Plain:
			if (readOnlyList.Count > 0)
			{
				text = null;
				break;
			}
			goto default;
		case LockLyricsStatus.Instrumental:
			text = Strings.Get("Lock.Instrumental");
			break;
		case LockLyricsStatus.Unavailable:
			text = Strings.Get("Lock.LyricsUnavailable");
			break;
		default:
			text = Strings.Get("Lock.NoLyrics");
			break;
		}
		string message = text;
		if (message != null)
		{
			lyricsBrush.Surface = p.Brush(new Vector2(width, height), scale, delegate(ID2D1DeviceContext ctx)
			{
				using IDWriteTextLayout layout = p.Layout(message, 15f * U, Weight.Semibold, FontDesign.Default, width, tabular: false, trim: true);
				p.Text(ctx, layout, new Vector2(0f, height / 2f - LockPainter.Height(layout) / 2f), LockPainter.White(0.7));
			}).Surface;
			lyricsBrush.Offset = Vector2.Zero;
		}
		else if (lockLyricsStatus == LockLyricsStatus.Plain)
		{
			List<IDWriteTextLayout> lay = (from line in readOnlyList.Take(40)
				select p.Layout(line.Text, 16f * U, Weight.Semibold, FontDesign.Default, width)).ToList();
			float y = MathF.Min(30f * U + lay.Sum((IDWriteTextLayout l) => LockPainter.Height(l) + 6f * U) + 30f * U, 16000f / scale);
			lyricsBrush.Surface = p.Brush(new Vector2(width, y), scale, delegate(ID2D1DeviceContext ctx)
			{
				float num = 30f * U;
				foreach (IDWriteTextLayout item in lay)
				{
					p.Text(ctx, item, new Vector2(0f, num), LockPainter.White(0.8));
					num += LockPainter.Height(item) + 6f * U;
				}
			}).Surface;
			lay.ForEach(delegate(IDWriteTextLayout l)
			{
				l.Dispose();
			});
			lyricsBrush.Offset = Vector2.Zero;
		}
		else
		{
			UpdateLyrics(animated: false, force: true);
		}
	}

	private void UpdateDots(bool loading)
	{
		if (!loading || quiet)
		{
			if (dots != null)
			{
				lyricsBox.Children.Remove(dots);
				dots = null;
			}
		}
		else
		{
			if (dots != null)
			{
				return;
			}
			float num = (float)u;
			float num2 = 6f * num;
			float num3 = 5f * num;
			float num4 = 5f * num;
			dots = c.CreateContainerVisual();
			dots.Size = new Vector2(3f * num2 + 2f * num3, num2 + num4);
			dots.Offset = new Vector3(0f, lyricsBox.Size.Y / 2f - num2 / 2f - num4, 0f);
			lyricsBox.Children.InsertAtTop(dots);
			for (int i = 0; i < 3; i++)
			{
				SpriteVisual spriteVisual = c.CreateSpriteVisual();
				spriteVisual.Size = new Vector2(num2, num2);
				spriteVisual.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
				compositionRoundedRectangleGeometry.Size = spriteVisual.Size;
				compositionRoundedRectangleGeometry.CornerRadius = new Vector2(num2 / 2f, num2 / 2f);
				spriteVisual.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
				float x = (float)i * (num2 + num3);
				spriteVisual.Offset = new Vector3(x, num4 - (float)Up(i, 0.0) * num4, 0f);
				spriteVisual.Opacity = (float)(0.45 + 0.55 * Up(i, 0.0));
				dots.Children.InsertAtTop(spriteVisual);
				if (!Still)
				{
					Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
					ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
					for (int j = 0; j <= 40; j++)
					{
						double cycle = (double)j / 40.0;
						double num5 = Up(i, cycle);
						vector3KeyFrameAnimation.InsertKeyFrame((float)j / 40f, new Vector3(x, num4 - (float)num5 * num4, 0f), linear);
						scalarKeyFrameAnimation.InsertKeyFrame((float)j / 40f, (float)(0.45 + 0.55 * num5), linear);
					}
					KeyFrameAnimation[] array = new KeyFrameAnimation[2] { vector3KeyFrameAnimation, scalarKeyFrameAnimation };
					foreach (KeyFrameAnimation obj in array)
					{
						obj.Duration = TimeSpan.FromSeconds(0.7142857142857143);
						obj.IterationBehavior = AnimationIterationBehavior.Forever;
					}
					spriteVisual.StartAnimation("Offset", vector3KeyFrameAnimation);
					spriteVisual.StartAnimation("Opacity", scalarKeyFrameAnimation);
				}
			}
		}
		static double Up(int num7, double num6)
		{
			return Math.Max(0.0, Math.Sin((num6 - (double)num7 * 0.18) * 2.0 * Math.PI));
		}
	}

	public void UpdateLyrics(bool animated, bool force = false)
	{
		ILockLyrics lockLyrics = lyrics;
		if (lockLyrics == null || lockLyrics.Status != LockLyricsStatus.Synced || lockLyrics.Lines.Count == 0)
		{
			return;
		}
		double num = Position();
		int current = -1;
		for (int i = 0; i < lockLyrics.Lines.Count; i++)
		{
			if (lockLyrics.Lines[i].Time <= num + LyricLead)
			{
				current = i;
			}
		}
		if (current == currentLine && !force)
		{
			return;
		}
		currentLine = current;
		float U = (float)u;
		float width = lyricsBox.Size.X;
		float row = (float)lyricsRow;
		int count = Math.Min(lockLyrics.Lines.Count, (int)(16000f / scale / row));
		IReadOnlyList<LockLyricLine> lines = lockLyrics.Lines;
		lyricsBrush.Surface = p.Brush(new Vector2(width, (float)count * row), scale, delegate(ID2D1DeviceContext ctx)
		{
			for (int j = 0; j < count; j++)
			{
				using IDWriteTextFormat iDWriteTextFormat = p.Fonts.Format(21.5f * U, Weight.Bold);
				iDWriteTextFormat.WordWrapping = WordWrapping.Wrap;
				using IDWriteTextLayout iDWriteTextLayout = p.Fonts.Layout(lines[j].Text, iDWriteTextFormat, width, row);
				if (iDWriteTextLayout.Metrics.LineCount > 2)
				{
					iDWriteTextLayout.SetFontSize(21.5f * U * 0.8f, new TextRange(0u, (uint)lines[j].Text.Length));
				}
				float num2 = MathF.Min(iDWriteTextLayout.Metrics.Height, row);
				double a = ((j == current) ? 1.0 : ((j < current) ? 0.3 : 0.5));
				ctx.PushAxisAlignedClip(new RectangleF(0f, (float)j * row, width, row), AntialiasMode.Aliased);
				p.Text(ctx, iDWriteTextLayout, new Vector2(0f, (float)j * row + row / 2f - num2 / 2f), LockPainter.White(a));
				ctx.PopAxisAlignedClip();
			}
		}).Surface;
		Vector2 vector = new Vector2(0f, lyricsBox.Size.Y / 2f - ((float)Math.Max(current, 0) + 0.5f) * row);
		lyricsBrush.StopAnimation("Offset");
		if (!animated || Still)
		{
			lyricsBrush.Offset = vector;
			return;
		}
		Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
		vector2KeyFrameAnimation.InsertKeyFrame(1f, vector, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.45);
		lyricsBrush.StartAnimation("Offset", vector2KeyFrameAnimation);
	}

	public TimeSpan? UntilNextLine()
	{
		ILockLyrics lockLyrics = lyrics;
		if (lockLyrics != null && lockLyrics.Status == LockLyricsStatus.Synced)
		{
			Track track = this.track;
			if ((object)track != null && track.Playing)
			{
				double position = Position();
				LockLyricLine lockLyricLine = lockLyrics.Lines.FirstOrDefault((LockLyricLine x) => x.Time > position + LyricLead);
				if (!(lockLyricLine == null))
				{
					return TimeSpan.FromSeconds(Math.Max(0.05, lockLyricLine.Time - LyricLead - position));
				}
				return null;
			}
		}
		return null;
	}

	private void DrawCorner()
	{
		float bs = 34f;
		bool open = FontsOpen;
		bool hovered = fontHovered;
		fontButton.Brush = p.Brush(new Vector2(bs, bs), scale, delegate(ID2D1DeviceContext ctx)
		{
			Vector2 point = new Vector2(bs / 2f, bs / 2f);
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White((open || hovered) ? 0.26 : 0.12)))
			{
				ctx.FillEllipse(new Ellipse(in point, bs / 2f, bs / 2f), brush);
			}
			using (ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.White(0.2)))
			{
				ctx.DrawEllipse(new Ellipse(in point, bs / 2f - 0.25f, bs / 2f - 0.25f), brush2, 0.5f);
			}
			p.Glyph(ctx, open ? "xmark" : "textformat", 13f, point, LockPainter.White(0.92));
		});
		Vector2 size = fontCard.Size;
		string time = LockText.Time(Clock());
		string day = ClockText.Day(Clock());
		LockClockFont font = clockFont;
		bool glassOn = clockGlass;
		fontCard.Brush = p.Brush(size, scale, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF r = new RectangleF(0f, 0f, size.X, size.Y);
			using (ID2D1RoundedRectangleGeometry geometry = p.Rounded(r, 22f))
			{
				using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White(0.1));
				ctx.FillGeometry(geometry, brush);
			}
			using (ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(LockPainter.White(0.2)))
			{
				ctx.DrawRoundedRectangle(new RoundedRectangle
				{
					Rect = LockPainter.Inset(r, 0.25f),
					RadiusX = 21.75f,
					RadiusY = 21.75f
				}, brush2, 0.5f);
			}
			using (IDWriteTextLayout layout = p.Layout(Strings.Get("Lock.ClockFont"), 13f, Weight.Semibold))
			{
				p.Text(ctx, layout, new Vector2(16f, 14f), LockPainter.White(0.92));
			}
			for (int i = 0; i < LockClockFonts.All.Length; i++)
			{
				RectangleF value = TileRect(i);
				LockClockFont lockClockFont = LockClockFonts.All[i];
				bool flag = lockClockFont == font;
				using (ID2D1SolidColorBrush brush3 = ctx.CreateSolidColorBrush(LockPainter.White(flag ? 0.22 : 0.07)))
				{
					ctx.FillRoundedRectangle(new RoundedRectangle
					{
						Rect = value,
						RadiusX = 13f,
						RadiusY = 13f
					}, brush3);
				}
				if (flag)
				{
					using ID2D1SolidColorBrush brush4 = ctx.CreateSolidColorBrush(LockPainter.White(0.6));
					ctx.DrawRoundedRectangle(new RoundedRectangle
					{
						Rect = LockPainter.Inset(value, 0.5f),
						RadiusX = 12.5f,
						RadiusY = 12.5f
					}, brush4, 1f);
				}
				float num = 54f;
				float num2 = value.Y + (value.Height - num) / 2f;
				if (LockClockFonts.Weekday(lockClockFont))
				{
					double num3 = ClockPieces.Letters.Width(day, ClockPieces.OtherWidth);
					float num4 = (float)Math.Min(16.0, (double)(value.Width - 24f) / Math.Max(1.0, num3));
					ClockPieces.Word(ctx, p, day, new Vector2(value.X + (value.Width - (float)(num3 * (double)num4)) / 2f, num2 + 19f - num4 / 2f), num4, LockPainter.White(1.0));
				}
				else
				{
					var (design, weight, num5) = LockPainter.Face(LockClockFonts.Face(lockClockFont), 27.0);
					using IDWriteTextLayout iDWriteTextLayout = p.Layout(time, num5, weight, design);
					float val = LockPainter.Width(iDWriteTextLayout);
					float num6 = MathF.Min(1f, (value.Width - 8f) / Math.Max(1f, val));
					if (num6 < 1f)
					{
						iDWriteTextLayout.SetFontSize(num5 * Math.Max(0.5f, num6), new TextRange(0u, (uint)time.Length));
					}
					p.Text(ctx, iDWriteTextLayout, new Vector2(value.X + (value.Width - LockPainter.Width(iDWriteTextLayout)) / 2f, num2 + 19f - LockPainter.Height(iDWriteTextLayout) / 2f), LockPainter.White(1.0));
				}
				using IDWriteTextLayout layout2 = p.Layout(Strings.Get("Lock.Font." + LockClockFonts.Title(lockClockFont)), 10.5f, Weight.Medium);
				p.Text(ctx, layout2, new Vector2(value.X + (value.Width - LockPainter.Width(layout2)) / 2f, num2 + 41f), LockPainter.White(flag ? 0.95 : 0.65));
			}
			RectangleF rectangleF = GlassRow();
			float mid = rectangleF.Y + rectangleF.Height / 2f;
			p.Glyph(ctx, "drop.halffull", 12f, new Vector2(rectangleF.X + 4f + 8f, mid), LockPainter.White(0.92));
			using IDWriteTextLayout layout3 = p.Layout(Strings.Get("Lock.Glass"), 12.5f, Weight.Semibold);
			p.Text(ctx, layout3, new Vector2(rectangleF.X + 4f + 16f + 8f, mid - LockPainter.Height(layout3) / 2f), LockPainter.White(0.92));
			using IDWriteTextLayout layout4 = p.Layout(Strings.Get("Lock.GlassDetail"), 11f, Weight.Regular);
			p.Text(ctx, layout4, new Vector2(rectangleF.X + 4f + 16f + 8f + LockPainter.Width(layout3) + 8f, mid - LockPainter.Height(layout4) / 2f), LockPainter.White(0.55));
			RectangleF value2 = new RectangleF(rectangleF.Right - 4f - 32f, mid - 9.5f, 32f, 19f);
			using (ID2D1SolidColorBrush brush5 = ctx.CreateSolidColorBrush(glassOn ? new Color4(0.2f, 0.78f, 0.4f) : LockPainter.White(0.2)))
			{
				ctx.FillRoundedRectangle(new RoundedRectangle
				{
					Rect = value2,
					RadiusX = 9.5f,
					RadiusY = 9.5f
				}, brush5);
			}
			float kx = (glassOn ? (value2.Right - 9.5f) : (value2.X + 9.5f));
			p.Shadow(ctx, 1.0, 0.5f, 0.2, delegate(ID2D1DeviceContext k)
			{
				using ID2D1SolidColorBrush brush6 = k.CreateSolidColorBrush(LockPainter.White(1.0));
				k.FillEllipse(new Ellipse(new Vector2(kx, mid), 7.5f, 7.5f), brush6);
			});
		});
	}

	private static RectangleF TileRect(int i)
	{
		return Card(ClockFontCorner.Tile(i));
	}

	private static RectangleF GlassRow()
	{
		return Card(ClockFontCorner.GlassRow);
	}

	private static RectangleF Card(SceneRect r)
	{
		return new RectangleF((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height);
	}

	private CardFrame? Frame()
	{
		LockPlacement lockPlacement = LockLayout.Place(Mode, record, Stage, ShowDevices);
		if (lockPlacement.CardOpacity <= 0.0)
		{
			return null;
		}
		return CardFrame.Of(lockPlacement, player.Offset.X, player.Offset.Y, u);
	}

	private static LockHit ToLock(CardHit hit)
	{
		return hit switch
		{
			CardHit.Previous => LockHit.Previous, 
			CardHit.PlayPause => LockHit.PlayPause, 
			CardHit.Next => LockHit.Next, 
			CardHit.Shuffle => LockHit.Shuffle, 
			CardHit.Output => LockHit.Output, 
			CardHit.Scrub => LockHit.Scrub, 
			CardHit.Device => LockHit.Device, 
			CardHit.Volume => LockHit.Volume, 
			_ => LockHit.None, 
		};
	}

	public (LockHit hit, int index) HitTest(double x, double y)
	{
		double num = x - (double)corner.Offset.X;
		double num2 = y - (double)corner.Offset.Y;
		if (OnFontButton(x, y))
		{
			return (hit: LockHit.FontButton, index: 0);
		}
		if (FontsOpen)
		{
			double num3 = num - (double)fontCard.Offset.X;
			double num4 = num2 - (double)fontCard.Offset.Y;
			if (num3 >= 0.0 && num4 >= 0.0 && num3 <= ClockFontCorner.Card.Width && num4 <= ClockFontCorner.Card.Height)
			{
				int? num5 = ClockFontCorner.TileAt(num3, num4);
				if (num5.HasValue)
				{
					int valueOrDefault = num5.GetValueOrDefault();
					return (hit: LockHit.FontTile, index: valueOrDefault);
				}
				if (GlassRow().Contains((float)num3, (float)num4))
				{
					return (hit: LockHit.ClockGlass, index: 0);
				}
				return (hit: LockHit.Inert, index: 0);
			}
		}
		if (quiet || SceneView.HasValue)
		{
			return (hit: LockHit.None, index: 0);
		}
		double num6 = (x - (double)player.Offset.X) / u;
		double num7 = (y - (double)player.Offset.Y) / u;
		LockPlacement lockPlacement = LockLayout.Place(Mode, record, Stage, ShowDevices);
		double num8 = lockPlacement.CoverSize / 2.0;
		if (lockPlacement.CoverOpacity > 0.0 && Math.Abs(num6 - lockPlacement.CoverCenter.X) <= num8 && Math.Abs(num7 - lockPlacement.CoverCenter.Y) <= num8)
		{
			return (hit: LockHit.Cover, index: 0);
		}
		if (lockPlacement.VinylOpacity > 0.0 && Mode != LockMode.Normal && Math.Pow(num6 - lockPlacement.VinylCenter.X, 2.0) + Math.Pow(num7 - lockPlacement.VinylCenter.Y, 2.0) <= Math.Pow(lockPlacement.VinylSize / 2.0, 2.0))
		{
			return (hit: LockHit.Vinyl, index: 0);
		}
		CardFrame? cardFrame = Frame();
		if (cardFrame.HasValue)
		{
			CardFrame valueOrDefault2 = cardFrame.GetValueOrDefault();
			var (hit, item) = valueOrDefault2.HitTest(x, y, Content().State(valueOrDefault2.Shape));
			return (hit: ToLock(hit), index: item);
		}
		return (hit: LockHit.None, index: 0);
	}

	private bool OnFontButton(double x, double y)
	{
		double num = x - (double)corner.Offset.X;
		double num2 = y - (double)corner.Offset.Y;
		Vector3 offset = fontButton.Offset;
		if (num >= (double)offset.X && num <= (double)offset.X + 34.0 && num2 >= (double)offset.Y)
		{
			return num2 <= (double)offset.Y + 34.0;
		}
		return false;
	}

	public void Hover(double? x, double? y)
	{
		int num;
		if (x.HasValue)
		{
			double valueOrDefault = x.GetValueOrDefault();
			if (y.HasValue)
			{
				double valueOrDefault2 = y.GetValueOrDefault();
				num = (OnFontButton(valueOrDefault, valueOrDefault2) ? 1 : 0);
				goto IL_002d;
			}
		}
		num = 0;
		goto IL_002d;
		IL_002d:
		bool flag = (byte)num != 0;
		if (flag != fontHovered)
		{
			fontHovered = flag;
			DrawCorner();
			float num2 = (flag ? 1.06f : 1f);
			fontButton.StopAnimation("Scale");
			if (Still)
			{
				fontButton.Scale = new Vector3(num2, num2, 1f);
				return;
			}
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			vector3KeyFrameAnimation.InsertKeyFrame(1f, new Vector3(num2, num2, 1f), easeOut);
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.15);
			fontButton.StartAnimation("Scale", vector3KeyFrameAnimation);
		}
	}

	public void HoldScrub(double fraction)
	{
		scrubDrag = Math.Clamp(fraction, 0.0, 1.0);
		UpdateScrub();
	}

	public double ScrubFractionAt(double x, double y)
	{
		return Frame()?.ScrubFraction(x, track?.Duration ?? 0.0) ?? scrubDrag.GetValueOrDefault();
	}

	public double? ReleaseScrub()
	{
		double? result = scrubDrag;
		scrubDrag = null;
		UpdateScrub();
		return result;
	}

	public void HoldVolume(bool on)
	{
		if (volumeDrag != on)
		{
			volumeDrag = on;
			DrawCards(fade: false, visibleOnly: true);
		}
	}

	public double VolumeFractionAt(double x, double y)
	{
		CardFrame? cardFrame = Frame();
		if (cardFrame.HasValue)
		{
			CardFrame valueOrDefault = cardFrame.GetValueOrDefault();
			return valueOrDefault.Shape.VolumeAt(valueOrDefault.ToCard(x, y).X);
		}
		return volume;
	}

	public void Wheel(double x, double y, int delta)
	{
		if (!ShowDevices || outputs.Count <= 3 || delta == 0)
		{
			return;
		}
		CardFrame? cardFrame = Frame();
		if (!cardFrame.HasValue)
		{
			return;
		}
		CardFrame valueOrDefault = cardFrame.GetValueOrDefault();
		(double X, double Y) tuple = valueOrDefault.ToCard(x, y);
		double item = tuple.X;
		double item2 = tuple.Y;
		CardShape shape = valueOrDefault.Shape;
		if (!(item2 < shape.ListTop) && !(item2 >= shape.ListTop + shape.ListHeight) && !(item < 0.0) && !(item > shape.Base.Width))
		{
			int num = Math.Clamp(deviceTop - Math.Sign(delta), 0, outputs.Count - 3);
			if (num != deviceTop)
			{
				deviceTop = num;
				DrawCards(fade: false, visibleOnly: true);
			}
		}
	}

	public void Press(LockHit hit, double x, double y)
	{
		if ((uint)(hit - 3) > 2u)
		{
			return;
		}
		LockPlacement lockPlacement = LockLayout.Place(Mode, record, Stage, ShowDevices);
		if (lockPlacement.CardOpacity <= 0.0)
		{
			return;
		}
		CardFrame cardFrame = CardFrame.Of(lockPlacement, 0.0, 0.0, u);
		(double, double)? tuple = cardFrame.Shape.Centre(hit switch
		{
			LockHit.Previous => CardHit.Previous, 
			LockHit.PlayPause => CardHit.PlayPause, 
			_ => CardHit.Next, 
		});
		if (!tuple.HasValue)
		{
			return;
		}
		(double, double) valueOrDefault = tuple.GetValueOrDefault();
		(double X, double Y) tuple2 = cardFrame.ToScreen(valueOrDefault.Item1, valueOrDefault.Item2);
		double item = tuple2.X;
		double item2 = tuple2.Y;
		float side = (float)(26.0 * cardFrame.Unit);
		press.Size = new Vector2(side, side);
		press.Offset = new Vector3((float)item, (float)item2, 0f);
		press.Brush = p.Brush(press.Size, scale, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(LockPainter.White(0.13));
			ctx.FillEllipse(new Ellipse(new Vector2(side / 2f, side / 2f), side / 2f, side / 2f), brush);
		});
		Float(press, "Opacity", 1f, delegate(float v)
		{
			press.Opacity = v;
		}, !Still, 0.12, easeOut);
	}

	public void Unpress()
	{
		Float(press, "Opacity", 0f, delegate(float v)
		{
			press.Opacity = v;
		}, !Still, 0.28, easeOut);
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		try
		{
			weather?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Warn("Melora lock: the weather (" + ex.Message + ")");
		}
		try
		{
			wordStage?.Dispose();
		}
		catch (Exception ex2)
		{
			Log.Warn("Melora lock: the words (" + ex2.Message + ")");
		}
		wordStage = null;
		try
		{
			backdrop?.Dispose();
		}
		catch (Exception ex3)
		{
			Log.Warn("Melora lock: the backdrop (" + ex3.Message + ")");
		}
		backdrop = null;
		Visual[] array = new Visual[4] { under, frost, film, wallpaperSprite };
		foreach (Visual visual in array)
		{
			if (visual != null)
			{
				Drop(wallpaper, visual);
			}
		}
		under = null;
		frost = null;
		film = null;
		wallpaperSprite = null;
		try
		{
			Root.Children.RemoveAll();
		}
		catch (ObjectDisposedException)
		{
		}
	}
}
