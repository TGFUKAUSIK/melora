using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Melora.Animation;
using Melora.Audio;
using Melora.Diagnostics;
using Melora.Hardware;
using Melora.Headphones;
using Melora.Island;
using Melora.Licence;
using Melora.Localization;
using Melora.Media;
using Melora.Mirror;
using Melora.Platform;
using Melora.Rendering;
using Melora.Rendering.M9;
using Melora.Settings;
using Melora.Weather;
using Vortice;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Windows.UI;
using Windows.UI.Composition;

namespace Melora.App;

public sealed class IslandView
{
	private sealed record PickerRow(string Id, bool App, float SliderX, float SliderW);

	private sealed class TaskRowShown(string id, Visual row, float y)
	{
		public string Id { get; } = id;

		public Visual Row { get; } = row;

		public float Y { get; set; } = y;

		public bool Going { get; set; }
	}

	private const float Perspective = 312f;

	private const double TurnCap = 0.5;

	private const float RingLine = 4.5f;

	private const float RingGap = 2.5f;

	private const float RingMargin = 5f;

	private const float MinArc = 0.006f;

	private const float CentreBox = 60f;

	private static readonly Color4 CpuColor = M9Art.Accent;

	private static readonly Color4 GpuColor = M9Art.Orange;

	private static readonly Color4 RamColor = M9Art.LevelGreen;

	private SpringValue? turn;

	private CircleFace turnFrom;

	private double turnEnds;

	private int turnId;

	private ContainerVisual? circleLayer;

	private ContainerVisual? circleHost;

	private (ContainerVisual Card, Visual Front, Visual? Back)? card;

	private readonly Dictionary<HardwareReadout, SpringValue> ringValues = new Dictionary<HardwareReadout, SpringValue>();

	private readonly Dictionary<HardwareReadout, CompositionEllipseGeometry> ringArcs = new Dictionary<HardwareReadout, CompositionEllipseGeometry>();

	private HardwareReadout[] ringsBuilt = Array.Empty<HardwareReadout>();

	private SpriteVisual? centre;

	private static bool? lastGpu;

	private const double MirrorFade = 0.25;

	private ContainerVisual? mirrorFace;

	private SpriteVisual? mirrorLabel;

	private bool mirrorLabelNoAccess;

	private MirrorPicture? mirrorPicture;

	private bool mirrorPictureShown;

	private const float Inset = 20f;

	private const float Art = 46f;

	private static readonly Vector2 VideoArt = new Vector2(70f, 40f);

	private const float U = 1.05f;

	private const float LineU = 1.3f;

	private const float LineThick = 4.5f;

	private readonly IslandVisual island;

	private readonly Painter paint;

	private readonly Compositor c;

	private readonly NotchGeometry geometry;

	private readonly IslandState state;

	private readonly Func<double> now;

	private readonly ContainerVisual artBox;

	private readonly ContainerVisual wave;

	private readonly SpriteVisual vinyl;

	private readonly SpriteVisual sheen;

	private SpriteVisual cover;

	private ContainerVisual? coverHolder;

	private readonly List<SpriteVisual> bars = new List<SpriteVisual>();

	private ContainerVisual? layer;

	private IslandMode? layerMode;

	private List<Hit> hits = new List<Hit>();

	private Track? track;

	private Artwork? artwork;

	private bool spinning;

	private double spinStart;

	private double spinBase;

	private SpriteVisual? timeLeft;

	private SpriteVisual? fill;

	private ContainerVisual? playerLayer;

	private ContainerVisual? progressLayer;

	private float lineWidth;

	private (Vector3 at, float boxW)? timeLeftPlace;

	public Action? OnPlayPause;

	public Action? OnNext;

	public Action? OnPrevious;

	public Action? OnToggleCover;

	public Action? OnTitle;

	public Action? OnToggleStyle;

	public Action? OnCaption;

	public Action<double>? OnSeek;

	public Action? OnToggleDevices;

	private readonly SpriteVisual appIcon;

	private bool hasAppIcon;

	private (bool video, bool notMusic) coverShape;

	private readonly List<SpriteVisual> playerBars = new List<SpriteVisual>();

	private Visual? hoverTile;

	private (double X, double Y)? hoverAt;

	private ContainerVisual? bottom;

	private int commonHits;

	private int bottomHits;

	private const float RowH = 18.15f;

	private float rowH = 18.15f;

	private float lineU = 1.3f;

	private SpriteVisual? lineTrack;

	private ContainerVisual? scroller;

	private ContainerVisual? volumeBar;

	private SpriteVisual? volumeTrack;

	private SpriteVisual? volumeFill;

	private float scroll;

	private float listTop;

	private float listHeight;

	private float rowsHeight;

	private float volumeX0;

	private float volumeW;

	private bool volumeDragging;

	private readonly List<PickerRow> rows = new List<PickerRow>();

	private readonly Dictionary<string, (SpriteVisual fill, float width)> appFills = new Dictionary<string, (SpriteVisual, float)>();

	private readonly Dictionary<string, Artwork?> appIcons = new Dictionary<string, Artwork>();

	private const float AppSliderW = 72f;

	private const float AppThick = 3f;

	private float listLeft = 20f;

	private float appThick = 3f;

	private float volumeU = 1.05f;

	public const string VolumeRow = "volume-row";

	private SpriteVisual? playButtonGlyph;

	private Visual? playButtonBox;

	private float playButtonSize = 29f;

	private const float CaptionSize = 11.5f;

	private const float CaptionGap = 6f;

	private (TimeSpan Length, double Width)? captionRow;

	private ContainerVisual? levelLayer;

	private SpriteVisual? levelSymbol;

	private SpriteVisual? levelFill;

	private string levelSymbolName = "";

	private LevelKind levelKind;

	private bool levelMuted;

	private float levelBarW;

	private float levelThick;

	private SpringValue? levelWidth;

	private string? leyHover;

	private readonly List<(string Path, Melora.Island.Rect Area, Visual Cross)> leyCrosses = new List<(string, Melora.Island.Rect, Visual)>();

	private float leyRowWidth;

	private float leyViewWidth;

	private const float TileW = 70f;

	private const float TileGap = 12f;

	private const float Thumb = 58f;

	private const float NameGap = 4f;

	private const float NameH = 12f;

	private const float HeaderH = 13.5f;

	private const float HeaderGap = 8f;

	private Melora.Island.Rect leyRowArea;

	private Sketch? sketch;

	private const float WeatherPanelHeight = 110f;

	private static readonly (string key, int seconds, int range, string suffix)[] Units = new(string, int, int, string)[3]
	{
		("h", 3600, 24, "h"),
		("m", 60, 60, "m"),
		("s", 1, 60, "s")
	};

	private (float X, float W) alarmLine;

	private bool alarmDragging;

	private float alarmU = 1f;

	private (SpriteVisual V, CompositionRoundedRectangleGeometry G)? alarmTrack;

	private (SpriteVisual V, CompositionRoundedRectangleGeometry G)? alarmFill;

	private (ContainerVisual Into, float X, float Y, float Width, Track? Track, SpriteVisual? Drawn)? bigScrub;

	private (ContainerVisual Into, ShapeVisual Track, ShapeVisual Fill, CompositionRoundedRectangleGeometry FillShape, float Thick)? bigLine;

	private const float NoticeTitle = 13.5f;

	private const float NoticeBody = 11.5f;

	private const float NoticePillH = 28f;

	private const float NoticePillText = 12f;

	private const float NoticePillPad = 14f;

	private const float NoticePillGap = 8f;

	private const float NoticeClose = 22f;

	private const float TaskRowH = 22f;

	private const float TaskPitch = 24f;

	private const float TaskRowsTop = 32f;

	private const int TaskRowsShown = 4;

	private static readonly TimeSpan TaskLeave = TimeSpan.FromSeconds(0.25);

	private readonly List<TaskRowShown> taskRows = new List<TaskRowShown>();

	private List<Hit>? taskRowsBuild;

	private int tasksLeave;

	public double? StillTurn { get; set; }

	public Melora.Island.Rect? CircleArea { get; private set; }

	public bool CircleTurning
	{
		get
		{
			if (turn != null)
			{
				return now() < turnEnds;
			}
			return false;
		}
	}

	private bool CircleOnScreen
	{
		get
		{
			if (circleLayer != null && (object)circleLayer == layer)
			{
				return circleHost != null;
			}
			return false;
		}
	}

	public (float Dips, float Scale)? MirrorSize
	{
		get
		{
			if (CircleOnScreen && mirrorFace != null)
			{
				Melora.Island.Rect? circleArea = CircleArea;
				if (circleArea.HasValue)
				{
					return ((float)circleArea.GetValueOrDefault().Width, paint.Scale);
				}
			}
			return null;
		}
	}

	public int MirrorPixels => (int)Math.Ceiling((CircleArea?.Width ?? 104.0) * (double)paint.Scale);

	private float K => (float)state.Scale;

	private float ArtTop => (float)geometry.Notch.Height + 6f * K;

	private float PlayerWidth => (float)Melora.Island.Island.Size(geometry.NotchSize, IslandMode.Player, 0, BigTab.Need, bare: false, state.Scale).Width;

	public Func<double, double> PositionAt { get; set; } = (double _) => 0.0;

	public IReadOnlyList<Hit> Hits => hits;

	public bool Still { get; set; }

	private bool BigMusicShows
	{
		get
		{
			if (layerMode == IslandMode.Big)
			{
				return state.BigTab == BigTab.Need;
			}
			return false;
		}
	}

	private bool Video => track?.Video ?? false;

	private bool NotMusic => track?.NotMusic ?? false;

	private float OutputSide => 31f * K;

	private static float CaptionIcon => MathF.Ceiling(15.224999f);

	private float LevelGlyph => 16f * K;

	private float LevelGlyphBox => 30f * K;

	public float LeyScroll { get; private set; }

	public Func<string, Artwork?>? LeyPicture { get; set; }

	public bool Glass { get; set; }

	private Sketch Sk
	{
		get
		{
			Sketch obj = this.sketch;
			if (obj == null)
			{
				Sketch obj2 = new Sketch(paint.Graphics, paint.Fonts)
				{
					Scale = paint.Scale
				};
				Sketch sketch = obj2;
				this.sketch = obj2;
				obj = sketch;
			}
			return obj;
		}
	}

	public Action<string>? OnM9 { get; set; }

	public bool Hour24 { get; set; } = true;

	private float PageU => (float)(1.15 * state.Scale);

	private float PageX => (float)(17.25 * state.Scale);

	public string TaskDraft { get; set; } = "";

	private void ForgetStaleTurn()
	{
		if (turn != null && !(now() < turnEnds))
		{
			turn = null;
			turnId++;
		}
	}

	private static CircleFace Other(CircleFace f)
	{
		if (f != CircleFace.Mirror)
		{
			return CircleFace.Mirror;
		}
		return CircleFace.Hardware;
	}

	private void TwoSidedCircle(ContainerVisual l, float x, float y, float d)
	{
		circleLayer = l;
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(d, d);
		float num = d / 2f;
		Matrix4x4 identity = Matrix4x4.Identity;
		identity.M34 = -0.0032051282f;
		containerVisual.TransformMatrix = Matrix4x4.CreateTranslation(0f - num, 0f - num, 0f) * identity * Matrix4x4.CreateTranslation(num, num, 0f);
		Put(l, containerVisual, x, y);
		circleHost = containerVisual;
		CircleArea = new Melora.Island.Rect(x, y, d, d);
		BuildCard();
		hits.Add(new Hit("circle", new Melora.Island.Rect(x, y, d, d), delegate
		{
			Ask("circle.tap");
		}));
		Ask("circle.placed");
	}

	private void BuildCard()
	{
		ContainerVisual containerVisual = circleHost;
		if ((object)containerVisual != null)
		{
			if (!StillTurn.HasValue)
			{
				ForgetStaleTurn();
			}
			containerVisual.Children.RemoveAll();
			ringArcs.Clear();
			centre = null;
			mirrorFace = null;
			mirrorLabel = null;
			float x = containerVisual.Size.X;
			float num = x / 2f;
			ContainerVisual containerVisual2 = c.CreateContainerVisual();
			containerVisual2.Size = containerVisual.Size;
			containerVisual2.CenterPoint = new Vector3(num, num, 0f);
			containerVisual2.RotationAxis = Vector3.UnitY;
			containerVisual.Children.InsertAtTop(containerVisual2);
			bool flag = turn != null || StillTurn.HasValue;
			ContainerVisual containerVisual3 = Face(flag ? turnFrom : state.Face, x);
			containerVisual2.Children.InsertAtTop(containerVisual3);
			Visual visual = null;
			if (flag)
			{
				visual = Face(Other(turnFrom), x);
				visual.CenterPoint = new Vector3(num, num, 0f);
				visual.RotationAxis = Vector3.UnitY;
				visual.RotationAngleInDegrees = 180f;
				containerVisual2.Children.InsertAtTop(visual);
			}
			card = (containerVisual2, containerVisual3, visual);
			double? stillTurn = StillTurn;
			if (stillTurn.HasValue)
			{
				double valueOrDefault = stillTurn.GetValueOrDefault();
				Pose((float)valueOrDefault);
			}
			else if (turn != null)
			{
				RunTurn();
			}
		}
	}

	private ContainerVisual Face(CircleFace face, float d)
	{
		if (face != CircleFace.Mirror)
		{
			return HardwareFace(d);
		}
		return MirrorFace(d);
	}

	private static bool CameraRunning(MirrorLook look)
	{
		if ((uint)(look - 1) <= 1u)
		{
			return true;
		}
		return false;
	}

	private ContainerVisual MirrorFace(float d)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(d, d);
		containerVisual.Children.InsertAtTop(Sk.Sprite(new Vector2(d, d), delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(W(0.1f));
			ctx.FillEllipse(new Ellipse(new Vector2(d / 2f, d / 2f), d / 2f, d / 2f), brush);
		}));
		bool flag = CameraRunning(state.Mirror);
		if (!flag)
		{
			mirrorPictureShown = false;
		}
		mirrorLabelNoAccess = state.Mirror == MirrorLook.NoAccess;
		mirrorLabel = MirrorLabel(d, mirrorLabelNoAccess);
		mirrorLabel.Opacity = ((!flag) ? 1 : 0);
		containerVisual.Children.InsertAtTop(mirrorLabel);
		mirrorFace = containerVisual;
		MirrorPicture mirrorPicture = this.mirrorPicture;
		if (mirrorPicture != null)
		{
			PutPicture(mirrorPicture, containerVisual, flag && mirrorPictureShown);
		}
		return containerVisual;
	}

	private SpriteVisual MirrorLabel(float d, bool noAccess)
	{
		return Sk.Sprite(new Vector2(d, d), delegate(ID2D1DeviceContext ctx)
		{
			string text = Strings.Get(noAccess ? "M9.Big.NoAccess" : "M9.Big.Mirror");
			Vector2 vector = Sk.Measure(text, 11f, Weight.Semibold);
			float num = 28f + vector.Y;
			float num2 = d / 2f - num / 2f;
			Sk.Glyph(ctx, noAccess ? "video.slash" : "web.camera", 20f, new Vector2(d / 2f, num2 + 12f), W(0.55f));
			Sk.Text(ctx, text, 11f, Weight.Semibold, new Vector2(d / 2f - vector.X / 2f, num2 + 28f), W(0.55f));
		});
	}

	private static void PutPicture(MirrorPicture p, ContainerVisual face, bool shown)
	{
		if ((object)p.Visual.Parent != face)
		{
			p.Visual.Parent?.Children.Remove(p.Visual);
			face.Children.InsertAtTop(p.Visual);
		}
		p.Visual.Opacity = (shown ? 1 : 0);
	}

	public void MirrorChanged()
	{
		bool flag = CameraRunning(state.Mirror);
		bool flag2 = state.Mirror == MirrorLook.NoAccess;
		if (!flag)
		{
			mirrorPictureShown = false;
		}
		if (CircleOnScreen)
		{
			ContainerVisual containerVisual = mirrorFace;
			if ((object)containerVisual != null)
			{
				SpriteVisual label = mirrorLabel;
				if ((object)label != null)
				{
					float num = ((!flag) ? 1 : 0);
					if (flag2 != mirrorLabelNoAccess && num > 0f)
					{
						SpriteVisual spriteVisual = MirrorLabel(containerVisual.Size.X, flag2);
						spriteVisual.Opacity = 0f;
						containerVisual.Children.InsertAbove(spriteVisual, label);
						mirrorLabel = spriteVisual;
						mirrorLabelNoAccess = flag2;
						MirrorFadeTo(spriteVisual, 1f);
						MirrorFadeTo(label, 0f, delegate
						{
							label.Parent?.Children.Remove(label);
							Release(label.Brush);
						});
					}
					else
					{
						MirrorFadeTo(label, num);
					}
					if (flag)
					{
						return;
					}
					MirrorPicture p = mirrorPicture;
					if (p == null)
					{
						return;
					}
					MirrorFadeTo(p.Visual, 0f, delegate
					{
						if (!CameraRunning(state.Mirror))
						{
							p.Clear();
						}
					});
					return;
				}
			}
		}
		if (!flag)
		{
			mirrorPicture?.Clear();
		}
	}

	public void MirrorShown(MirrorPicture? p)
	{
		if (p == null)
		{
			mirrorPicture = null;
			mirrorPictureShown = false;
			return;
		}
		mirrorPicture = p;
		if (!CircleOnScreen)
		{
			return;
		}
		ContainerVisual containerVisual = mirrorFace;
		if ((object)containerVisual != null && CameraRunning(state.Mirror))
		{
			if ((object)p.Visual.Parent != containerVisual)
			{
				PutPicture(p, containerVisual, mirrorPictureShown);
			}
			if (!mirrorPictureShown)
			{
				mirrorPictureShown = true;
				MirrorFadeTo(p.Visual, 1f);
			}
		}
	}

	private void MirrorFadeTo(Visual v, float to, Action? done = null)
	{
		if (Still)
		{
			v.Opacity = to;
			done?.Invoke();
			return;
		}
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.25);
		if (done == null)
		{
			v.StartAnimation("Opacity", scalarKeyFrameAnimation);
			return;
		}
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("island: the mirror's fade", done);
		};
	}

	private ContainerVisual HardwareFace(float d)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(d, d);
		float r = d / 2f;
		containerVisual.Children.InsertAtTop(Sk.Sprite(new Vector2(d, d), delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(W(0.1f));
			ctx.FillEllipse(new Ellipse(new Vector2(r, r), r, r), brush);
		}));
		HardwareSnapshot hardware = state.Hardware;
		if (hardware == null)
		{
			ringValues.Clear();
		}
		ringsBuilt = Rings(hardware);
		ShapeVisual shapeVisual = c.CreateShapeVisual();
		shapeVisual.Size = new Vector2(d, d);
		double t = now();
		for (int num = 0; num < ringsBuilt.Length; num++)
		{
			HardwareReadout hardwareReadout = ringsBuilt[num];
			float rr = r - 5f - 2.25f - (float)num * 7f;
			Color4 color = RingColor(hardwareReadout);
			shapeVisual.Shapes.Add(Arc(r, rr, color, 0.18f).Shape);
			(CompositionSpriteShape Shape, CompositionEllipseGeometry Geometry) tuple = Arc(r, rr, color, 1f);
			CompositionSpriteShape item = tuple.Shape;
			CompositionEllipseGeometry item2 = tuple.Geometry;
			SpringValue value;
			SpringValue springValue = (ringValues.TryGetValue(hardwareReadout, out value) ? value : null);
			item2.TrimEnd = Fraction(springValue?.Value(t) ?? 0.0);
			shapeVisual.Shapes.Add(item);
			ringArcs[hardwareReadout] = item2;
			if (springValue != null && !Still)
			{
				AnimateArc(item2, springValue, t);
			}
		}
		containerVisual.Children.InsertAtTop(shapeVisual);
		centre = Sk.Sprite(new Vector2(60f, 60f), DrawCentre);
		centre.Offset = new Vector3(r - 30f, r - 30f, 0f);
		containerVisual.Children.InsertAtTop(centre);
		return containerVisual;
	}

	private static HardwareReadout[] Rings(HardwareSnapshot? s)
	{
		if ((s != null) ? s.Gpu.HasValue : (lastGpu ?? true))
		{
			return new HardwareReadout[3]
			{
				HardwareReadout.Cpu,
				HardwareReadout.Gpu,
				HardwareReadout.Ram
			};
		}
		return new HardwareReadout[2]
		{
			HardwareReadout.Cpu,
			HardwareReadout.Ram
		};
	}

	private static Color4 RingColor(HardwareReadout r)
	{
		return r switch
		{
			HardwareReadout.Cpu => CpuColor, 
			HardwareReadout.Gpu => GpuColor, 
			_ => RamColor, 
		};
	}

	private static double? Reading(HardwareReadout r, HardwareSnapshot s)
	{
		return r switch
		{
			HardwareReadout.Cpu => s.Cpu, 
			HardwareReadout.Gpu => s.Gpu, 
			HardwareReadout.Ram => s.Ram, 
			_ => null, 
		};
	}

	private static float Fraction(double v)
	{
		return (float)Math.Clamp(v, 0.006000000052154064, 1.0);
	}

	private (CompositionSpriteShape Shape, CompositionEllipseGeometry Geometry) Arc(float r0, float rr, Color4 color, float alpha)
	{
		CompositionEllipseGeometry compositionEllipseGeometry = c.CreateEllipseGeometry();
		compositionEllipseGeometry.Center = new Vector2(r0, r0);
		compositionEllipseGeometry.Radius = new Vector2(rr, rr);
		CompositionSpriteShape compositionSpriteShape = c.CreateSpriteShape(compositionEllipseGeometry);
		compositionSpriteShape.StrokeBrush = c.CreateColorBrush(Windows.UI.Color.FromArgb((byte)Math.Round(255f * alpha * color.A), (byte)Math.Round(255f * color.R), (byte)Math.Round(255f * color.G), (byte)Math.Round(255f * color.B)));
		compositionSpriteShape.StrokeThickness = 4.5f;
		compositionSpriteShape.StrokeStartCap = CompositionStrokeCap.Round;
		compositionSpriteShape.StrokeEndCap = CompositionStrokeCap.Round;
		return (Shape: compositionSpriteShape, Geometry: compositionEllipseGeometry);
	}

	private void AnimateArc(CompositionEllipseGeometry geo, SpringValue value, double t)
	{
		double num = Math.Min(value.Remaining(t), 0.9);
		if (num <= 0.01)
		{
			geo.StopAnimation("TrimEnd");
			geo.TrimEnd = Fraction(value.Target);
			return;
		}
		int num2 = Math.Clamp((int)(num * 60.0), 2, 60);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		for (int i = 0; i <= num2; i++)
		{
			scalarKeyFrameAnimation.InsertKeyFrame((float)i / (float)num2, Fraction((i == num2) ? value.Target : value.Value(t + num * (double)i / (double)num2)), c.CreateLinearEasingFunction());
		}
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(num);
		geo.StartAnimation("TrimEnd", scalarKeyFrameAnimation);
	}

	public void CircleSample()
	{
		HardwareSnapshot hardware = state.Hardware;
		if (hardware != null)
		{
			lastGpu = hardware.Gpu.HasValue;
		}
		if (!CircleOnScreen || hardware == null)
		{
			return;
		}
		if (!((ReadOnlySpan<HardwareReadout>)ringsBuilt).SequenceEqual((ReadOnlySpan<HardwareReadout>)Rings(hardware), (IEqualityComparer<HardwareReadout>?)null) && (state.Face == CircleFace.Hardware || turn != null))
		{
			BuildCard();
			return;
		}
		double t = now();
		foreach (KeyValuePair<HardwareReadout, CompositionEllipseGeometry> ringArc in ringArcs)
		{
			ringArc.Deconstruct(out var key, out var value);
			HardwareReadout hardwareReadout = key;
			CompositionEllipseGeometry compositionEllipseGeometry = value;
			double? num = Reading(hardwareReadout, hardware);
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				if (!ringValues.TryGetValue(hardwareReadout, out SpringValue value2))
				{
					value2 = (ringValues[hardwareReadout] = new SpringValue(0.0));
				}
				value2.Retarget(Math.Clamp(valueOrDefault, 0.0, 100.0) / 100.0, Melora.Island.Island.Ease, t);
				if (Still)
				{
					value2.Set(value2.Target);
					compositionEllipseGeometry.TrimEnd = Fraction(value2.Target);
				}
				else
				{
					AnimateArc(compositionEllipseGeometry, value2, t);
				}
			}
		}
		SpriteVisual spriteVisual = centre;
		if ((object)spriteVisual != null)
		{
			CompositionBrush brush = spriteVisual.Brush;
			spriteVisual.Brush = Sk.Brush(new Vector2(60f, 60f), DrawCentre);
			Release(brush);
		}
	}

	public void CircleReadoutChanged()
	{
		if (!CircleOnScreen)
		{
			return;
		}
		SpriteVisual old = centre;
		if ((object)old == null)
		{
			return;
		}
		ContainerVisual face = old.Parent;
		if ((object)face == null)
		{
			return;
		}
		SpriteVisual spriteVisual = Sk.Sprite(new Vector2(60f, 60f), DrawCentre);
		spriteVisual.Offset = old.Offset;
		face.Children.InsertAbove(spriteVisual, old);
		centre = spriteVisual;
		if (Still)
		{
			face.Children.Remove(old);
			Release(old.Brush);
			return;
		}
		spriteVisual.Opacity = 0f;
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.2);
		spriteVisual.StartAnimation("Opacity", scalarKeyFrameAnimation);
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation2 = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation2.InsertKeyFrame(1f, 0f);
		scalarKeyFrameAnimation2.Duration = TimeSpan.FromSeconds(0.12);
		old.StartAnimation("Opacity", scalarKeyFrameAnimation2);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("island: the circle's middle", delegate
			{
				face.Children.Remove(old);
				Release(old.Brush);
			});
		};
	}

	private static void Release(CompositionBrush? brush)
	{
		if (brush is CompositionSurfaceBrush { Surface: IDisposable surface })
		{
			surface.Dispose();
		}
		brush?.Dispose();
	}

	private void DrawCentre(ID2D1DeviceContext ctx)
	{
		HardwareSnapshot hardware = state.Hardware;
		HardwareReadout hardwareReadout = Readouts.Shown(state.Readout, hardware);
		if (hardwareReadout == HardwareReadout.Network)
		{
			NetworkCentre(ctx, hardware, 30f);
			return;
		}
		(string Big, string Caption, string? Second) tuple = CircleText.Centre(hardwareReadout, hardware);
		string item = tuple.Big;
		string item2 = tuple.Caption;
		string item3 = tuple.Second;
		bool flag = (uint)hardwareReadout <= 2u;
		Color4 color = ((flag && MemoryExtensions.Contains(ringsBuilt, hardwareReadout, null)) ? RingColor(hardwareReadout) : W(0.55f));
		Vector2 vector = Sk.Measure(item, 17f, Weight.Semibold, FontDesign.Rounded);
		Vector2 vector2 = Sk.Measure(item2, 8.5f, Weight.Semibold);
		Vector2 vector3 = ((item3 != null) ? Sk.Measure(item3, 7f, Weight.Medium) : Vector2.Zero);
		float num = 17f;
		float num2 = 8.075f;
		float num3 = 6.65f;
		float num4 = num + 2f + num2 + ((item3 != null) ? (1.5f + num3) : 0f);
		float num5 = 30f - num4 / 2f;
		Sk.Text(ctx, item, 17f, Weight.Semibold, new Vector2(30f - vector.X / 2f, num5 - (vector.Y - num) / 2f), W(1f), FontDesign.Rounded, tabular: true);
		float num6 = num5 + num + 2f;
		Sk.Text(ctx, item2, 8.5f, Weight.Semibold, new Vector2(30f - vector2.X / 2f, num6 - (vector2.Y - num2) / 2f), color);
		if (item3 != null)
		{
			num6 += num2 + 1.5f;
			Sk.Text(ctx, item3, 7f, Weight.Medium, new Vector2(30f - vector3.X / 2f, num6 - (vector3.Y - num3) / 2f), W(0.55f), FontDesign.Default, tabular: true);
		}
	}

	private void NetworkCentre(ID2D1DeviceContext ctx, HardwareSnapshot? s, float mid)
	{
		(string, string)[] array = new(string, string)[2];
		for (int i = 0; i < 2; i++)
		{
			double? num = ((i != 0) ? s?.Up : s?.Down);
			string key = ((i == 0) ? "Hw.Down" : "Hw.Up");
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				if ((object)s != null && s.Down.HasValue && s.Up.HasValue)
				{
					var (text, rateUnit) = HardwareUnits.Rate(valueOrDefault);
					array[i] = (Strings.Format(key, text), Strings.Get("Hw." + rateUnit));
					continue;
				}
			}
			array[i] = (Strings.Format(key, "–"), "");
		}
		string text2 = CircleText.Name(HardwareReadout.Network);
		Vector2 vector = Sk.Measure(text2, 8f, Weight.Semibold);
		float num2 = 9.974999f;
		float num3 = 7.6f;
		float num4 = 3f;
		float num5 = 2f * num2 + num4 + 3f + num3;
		float num6 = mid - num5 / 2f;
		(string, string)[] array2 = array;
		for (int j = 0; j < array2.Length; j++)
		{
			(string, string) tuple2 = array2[j];
			string item = tuple2.Item1;
			string item2 = tuple2.Item2;
			Vector2 vector2 = Sk.Measure(item, 10.5f, Weight.Semibold);
			Vector2 vector3 = ((item2.Length > 0) ? Sk.Measure(item2, 7.5f, Weight.Semibold) : Vector2.Zero);
			float num7 = vector2.X + ((item2.Length > 0) ? (3f + vector3.X) : 0f);
			float num8 = mid - num7 / 2f;
			float num9 = num6 - (vector2.Y - num2) / 2f;
			Sk.Text(ctx, item, 10.5f, Weight.Semibold, new Vector2(num8, num9), W(1f), FontDesign.Default, tabular: true);
			if (item2.Length > 0)
			{
				Sk.Text(ctx, item2, 7.5f, Weight.Semibold, new Vector2(num8 + vector2.X + 3f, num9 + 2.91f), W(0.55f));
			}
			num6 += num2 + num4;
		}
		Sk.Text(ctx, text2, 8f, Weight.Semibold, new Vector2(mid - vector.X / 2f, num6 + 3f - num4 - (vector.Y - num3) / 2f), W(0.55f));
	}

	public void TurnCircle()
	{
		double num = now();
		ForgetStaleTurn();
		if (turn == null)
		{
			turnFrom = state.Face;
			turn = new SpringValue(0.0);
			turn.Retarget(180.0, Melora.Island.Island.Ease, num);
			state.Face = Other(turnFrom);
		}
		else
		{
			bool flag = turn.Target < 90.0;
			turn.Retarget(flag ? 180 : 0, Melora.Island.Island.Ease, num);
			state.Face = (flag ? Other(turnFrom) : turnFrom);
		}
		turnEnds = num + Math.Min(turn.Remaining(num), 0.5);
		turnId++;
		if (Still || !CircleOnScreen)
		{
			SettleTurn();
			return;
		}
		(ContainerVisual, Visual, Visual)? tuple = card;
		if (tuple.HasValue && (object)tuple.GetValueOrDefault().Item3 == null)
		{
			BuildCard();
		}
		else
		{
			RunTurn();
		}
	}

	private void RunTurn()
	{
		SpringValue springValue = turn;
		if (springValue == null)
		{
			return;
		}
		(ContainerVisual, Visual, Visual)? tuple = card;
		if (!tuple.HasValue)
		{
			return;
		}
		(ContainerVisual, Visual, Visual) valueOrDefault = tuple.GetValueOrDefault();
		Visual item = valueOrDefault.Item3;
		if ((object)item == null)
		{
			return;
		}
		double num = now();
		double num2 = turnEnds - num;
		if (num2 <= 0.01)
		{
			SettleTurn();
			return;
		}
		int num3 = Math.Clamp((int)(num2 * 60.0), 2, 60);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		ScalarKeyFrameAnimation scalarKeyFrameAnimation2 = c.CreateScalarKeyFrameAnimation();
		ScalarKeyFrameAnimation scalarKeyFrameAnimation3 = c.CreateScalarKeyFrameAnimation();
		for (int i = 0; i <= num3; i++)
		{
			float num4 = (float)i / (float)num3;
			float num5 = (float)((i == num3) ? springValue.Target : springValue.Value(num + num2 * (double)num4));
			scalarKeyFrameAnimation.InsertKeyFrame(num4, num5, c.CreateLinearEasingFunction());
			scalarKeyFrameAnimation2.InsertKeyFrame(num4, (num5 < 90f) ? 1 : 0, c.CreateLinearEasingFunction());
			scalarKeyFrameAnimation3.InsertKeyFrame(num4, (!(num5 < 90f)) ? 1 : 0, c.CreateLinearEasingFunction());
		}
		ScalarKeyFrameAnimation[] array = new ScalarKeyFrameAnimation[3] { scalarKeyFrameAnimation, scalarKeyFrameAnimation2, scalarKeyFrameAnimation3 };
		for (int j = 0; j < array.Length; j++)
		{
			array[j].Duration = TimeSpan.FromSeconds(num2);
		}
		Pose((float)springValue.Value(num));
		int id = turnId;
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		valueOrDefault.Item1.StartAnimation("RotationAngleInDegrees", scalarKeyFrameAnimation);
		valueOrDefault.Item2.StartAnimation("Opacity", scalarKeyFrameAnimation2);
		item.StartAnimation("Opacity", scalarKeyFrameAnimation3);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("island: the circle's turn", delegate
			{
				if (id == turnId)
				{
					SettleTurn();
				}
			});
		};
	}

	private void Pose(float angle)
	{
		(ContainerVisual, Visual, Visual)? tuple = card;
		if (tuple.HasValue)
		{
			(ContainerVisual, Visual, Visual) valueOrDefault = tuple.GetValueOrDefault();
			valueOrDefault.Item1.RotationAngleInDegrees = angle;
			valueOrDefault.Item2.Opacity = ((angle < 90f) ? 1 : 0);
			if (valueOrDefault.Item3 != null)
			{
				valueOrDefault.Item3.Opacity = ((!(angle < 90f)) ? 1 : 0);
			}
		}
	}

	private void SettleTurn()
	{
		turn = null;
		turnId++;
		if (CircleOnScreen)
		{
			BuildCard();
		}
	}

	public void HoldTurn(CircleFace from, double angle)
	{
		turnFrom = from;
		StillTurn = angle;
		state.Face = Other(from);
	}

	public IslandView(IslandVisual island, Painter paint, NotchGeometry geometry, IslandState state, Func<double> now)
	{
		this.island = island;
		this.paint = paint;
		c = island.Compositor;
		this.geometry = geometry;
		this.state = state;
		this.now = now;
		ContainerVisual content = island.Content;
		string[] array = new string[13]
		{
			"ax", "ay", "aw", "ah", "ar", "vo", "co", "ao", "wx", "wy",
			"wo", "io", "bi"
		};
		foreach (string name in array)
		{
			island.Define(name, 0.0);
		}
		artBox = c.CreateContainerVisual();
		island.Bind(artBox, "Offset", $"Vector3({IslandVisual.Snap(IslandVisual.Left + " + p.ax - p.aw / 2")}, {IslandVisual.Snap("p.t + p.ay - p.ah / 2")}, 0)");
		island.Bind(artBox, "Size", "Vector2(p.aw, p.ah)");
		island.Bind(artBox, "Opacity", "p.ao");
		vinyl = c.CreateSpriteVisual();
		vinyl.RelativeSizeAdjustment = Vector2.One;
		island.Bind(vinyl, "CenterPoint", "Vector3(p.aw / 2, p.ah / 2, 0)");
		island.Bind(vinyl, "Opacity", "p.vo");
		DropShadow dropShadow = c.CreateDropShadow();
		dropShadow.Color = Windows.UI.Color.FromArgb(114, 0, 0, 0);
		island.Bind(dropShadow, "BlurRadius", "p.aw * 0.16");
		island.Bind(dropShadow, "Offset", "Vector3(0, p.aw * 0.065, 0)");
		vinyl.Shadow = dropShadow;
		sheen = c.CreateSpriteVisual();
		sheen.RelativeSizeAdjustment = Vector2.One;
		island.Bind(sheen, "Opacity", "p.vo");
		cover = NewCover();
		artBox.Children.InsertAtTop(vinyl);
		artBox.Children.InsertAtTop(sheen);
		content.Children.InsertAtTop(artBox);
		wave = Wave(bars);
		island.Bind(wave, "Offset", $"Vector3({IslandVisual.Snap(IslandVisual.Right + " - p.wx - 10")}, {IslandVisual.Snap("p.t + p.wy - 7")}, 0)");
		island.Bind(wave, "Opacity", "p.wo");
		content.Children.InsertAtTop(wave);
		appIcon = c.CreateSpriteVisual();
		island.Bind(appIcon, "Offset", $"Vector3({IslandVisual.Snap(IslandVisual.Right + " - p.wx - p.bi / 2")}, {IslandVisual.Snap("p.t + p.wy - p.bi / 2")}, 0)");
		island.Bind(appIcon, "Size", "Vector2(p.bi, p.bi)");
		island.Bind(appIcon, "Opacity", "p.io");
		content.Children.InsertAtTop(appIcon);
		SetArtwork(null);
	}

	public void SetAppIcon(Artwork? icon)
	{
		hasAppIcon = icon != null;
		appIcon.Brush = ((icon == null) ? null : paint.Cover(icon, new Vector2(24f, 24f), Windows.UI.Color.FromArgb(0, 0, 0, 0)));
	}

	private SpriteVisual NewCover(string opacity = "p.co")
	{
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.RelativeSizeAdjustment = Vector2.One;
		CompositionRoundedRectangleGeometry o = c.CreateRoundedRectangleGeometry();
		island.Bind(o, "Size", "Vector2(p.aw, p.ah)");
		island.Bind(o, "CornerRadius", "Vector2(p.ar, p.ar)");
		spriteVisual.Clip = c.CreateGeometricClip(o);
		island.Bind(spriteVisual, "Opacity", opacity);
		return spriteVisual;
	}

	private void FillCover(ContainerVisual holder, Artwork? art)
	{
		float k = K;
		Windows.UI.Color placeholder = Painter.Gray(Video ? 0.2 : 0.3);
		Vector2 size = (Video ? (VideoArt * k) : new Vector2(46f * k, 46f * k));
		bool flag = Video || NotMusic;
		if (flag)
		{
			SpriteVisual spriteVisual = NewCover("p.co * Clamp((35 - p.aw) * 100, 0, 1)");
			spriteVisual.Brush = Fitted(paint.Cover(art, new Vector2(20f, 20f), placeholder));
			holder.Children.InsertAtTop(spriteVisual);
		}
		cover = NewCover(flag ? "p.co * Clamp((p.aw - 20) / 15, 0, 1)" : "p.co");
		cover.Brush = Fitted(paint.Cover(art, size, placeholder));
		holder.Children.InsertAtTop(cover);
	}

	private static CompositionSurfaceBrush Fitted(CompositionSurfaceBrush b)
	{
		b.Stretch = CompositionStretch.UniformToFill;
		return b;
	}

	public void RedrawCover()
	{
		if (coverHolder == null)
		{
			return;
		}
		foreach (Visual item in coverHolder.Children.ToList())
		{
			coverHolder.Children.Remove(item);
		}
		FillCover(coverHolder, artwork);
		coverShape = (video: Video, notMusic: NotMusic);
	}

	private ContainerVisual Wave(List<SpriteVisual> into)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(20f, 14f);
		for (int i = 0; i < 5; i++)
		{
			SpriteVisual spriteVisual = paint.Capsule(new Vector2(2.4f, 14f), Artwork.NoTint, 1.2f);
			spriteVisual.Offset = new Vector3((float)i * 4.4f, 0f, 0f);
			spriteVisual.CenterPoint = new Vector3(1.2f, 7f, 0f);
			spriteVisual.Scale = new Vector3(1f, 0.3f, 1f);
			containerVisual.Children.InsertAtTop(spriteVisual);
			into.Add(spriteVisual);
		}
		return containerVisual;
	}

	private void TintWave(List<SpriteVisual> list)
	{
		Windows.UI.Color color = artwork?.Tint ?? Artwork.NoTint;
		foreach (SpriteVisual item in list)
		{
			item.Brush = c.CreateColorBrush(color);
		}
	}

	public void SetTrack(Track? t)
	{
		bool num = (layerMode == IslandMode.Player && (t?.Title != track?.Title || t?.Artist != track?.Artist || t?.Video != track?.Video || t?.Duration != track?.Duration)) | (BigMusicShows && (t?.Title != track?.Title || t?.Artist != track?.Artist || t?.Video != track?.Video || t?.Duration != track?.Duration || t?.Playing != track?.Playing || t == null != (track == null)));
		track = t;
		bool video = Video;
		bool notMusic = NotMusic;
		(bool, bool) tuple = coverShape;
		if (video != tuple.Item1 || notMusic != tuple.Item2)
		{
			RedrawCover();
		}
		SetPlaying(t?.Playing ?? false);
		if (num)
		{
			RebuildLayer();
		}
		else if (layerMode == IslandMode.Player)
		{
			UpdatePlayButton();
			UpdateProgress();
		}
	}

	public void SetArtwork(Artwork? art, bool animated = true)
	{
		artwork = art;
		vinyl.Brush = paint.VinylDisc(art, 20f);
		sheen.Brush = paint.VinylSheen(20f);
		ContainerVisual old = coverHolder;
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.RelativeSizeAdjustment = Vector2.One;
		FillCover(containerVisual, art);
		coverShape = (video: Video, notMusic: NotMusic);
		artBox.Children.InsertAtTop(containerVisual);
		coverHolder = containerVisual;
		if (old != null && !animated)
		{
			Detach(old);
		}
		else if (old != null)
		{
			CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			scalarKeyFrameAnimation.InsertKeyFrame(0f, 0f);
			scalarKeyFrameAnimation.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f)));
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.45);
			containerVisual.StartAnimation("Opacity", scalarKeyFrameAnimation);
			compositionScopedBatch.End();
			compositionScopedBatch.Completed += delegate
			{
				Detach(old);
			};
		}
		TintWave(bars);
		if (playerLayer != null || BigMusicShows)
		{
			RebuildLayer();
		}
	}

	public void SetPlaying(bool playing)
	{
		if (playing == spinning)
		{
			return;
		}
		if (Still)
		{
			spinning = playing;
			Animate(bars, playing);
			return;
		}
		double num = now();
		if (playing)
		{
			spinStart = num;
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			scalarKeyFrameAnimation.InsertKeyFrame(0f, (float)spinBase, c.CreateLinearEasingFunction());
			scalarKeyFrameAnimation.InsertKeyFrame(1f, (float)spinBase + 360f, c.CreateLinearEasingFunction());
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(1.8);
			scalarKeyFrameAnimation.IterationBehavior = AnimationIterationBehavior.Forever;
			vinyl.StartAnimation("RotationAngleInDegrees", scalarKeyFrameAnimation);
		}
		else
		{
			spinBase = (spinBase + (num - spinStart) * 200.0) % 360.0;
			vinyl.StopAnimation("RotationAngleInDegrees");
			vinyl.RotationAngleInDegrees = (float)spinBase;
		}
		spinning = playing;
		Animate(bars, playing);
		if (playerBars.Count > 0)
		{
			Animate(playerBars, playing);
		}
	}

	private void Animate(List<SpriteVisual> list, bool playing)
	{
		double num = Math.PI * 5.0 / 14.0;
		for (int i = 0; i < list.Count; i++)
		{
			if (Still)
			{
				list[i].Scale = new Vector3(1f, playing ? ((float)(0.3 + 0.7 * Math.Abs(Math.Sin((double)i * 1.1)))) : 0.3f, 1f);
				continue;
			}
			if (!playing)
			{
				list[i].StopAnimation("Scale");
				list[i].Scale = new Vector3(1f, 0.3f, 1f);
				continue;
			}
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
			for (int j = 0; j <= 30; j++)
			{
				double num2 = num * (double)j / 30.0;
				vector3KeyFrameAnimation.InsertKeyFrame((float)j / 30f, new Vector3(1f, (float)(0.3 + 0.7 * Math.Abs(Math.Sin(num2 * 2.8 + (double)i * 1.1))), 1f), easingFunction);
			}
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num);
			vector3KeyFrameAnimation.IterationBehavior = AnimationIterationBehavior.Forever;
			list[i].StartAnimation("Scale", vector3KeyFrameAnimation);
		}
	}

	public Dictionary<string, double> Targets(IslandMode mode, Melora.Island.Size size)
	{
		Dictionary<string, double> dictionary = IslandVisual.Shape(size, Melora.Island.Island.Flare(mode, geometry.HasNotch), Melora.Island.Island.Corner(mode, geometry.HasNotch, size.Height, state.Scale));
		bool flag = mode == IslandMode.Player;
		bool flag2 = mode == IslandMode.Peek;
		bool flag3 = flag;
		double num = (flag2 ? 20 : 17);
		double num2 = (flag2 ? (size.Height / 2.0) : (geometry.Notch.Height / 2.0));
		float k = K;
		double num3 = ArtTop;
		Vector2 vector = ((!flag3) ? new Vector2((float)num, (float)num) : (Video ? (VideoArt * k) : new Vector2(46f * k, 46f * k)));
		dictionary["aw"] = vector.X;
		dictionary["ah"] = vector.Y;
		dictionary["ax"] = (flag3 ? ((double)(20f * k + vector.X / 2f)) : (11.0 + num / 2.0));
		dictionary["ay"] = (flag3 ? (num3 + (double)(vector.Y / 2f)) : num2);
		dictionary["ar"] = ((!Video) ? (flag3 ? ((double)(10f * k)) : (NotMusic ? 4.5 : ((double)(vector.X / 2f)))) : (flag3 ? ((double)(8f * k)) : 4.5));
		dictionary["vo"] = ((!flag3 && !Video && !NotMusic) ? 1 : 0);
		dictionary["co"] = ((Video || flag3 || NotMusic) ? 1 : 0);
		bool flag4 = state.Bare;
		if (!flag4)
		{
			bool flag5 = ((mode == IslandMode.Caption || (uint)(mode - 4) <= 13u) ? true : false);
			flag4 = flag5;
		}
		bool flag6 = flag4;
		dictionary["ao"] = ((!flag6 && !state.CoverLifted) ? 1 : 0);
		bool flag7 = mode == IslandMode.Lock && state.HasMusic;
		double num4 = ((!flag && !state.Bare && (!flag6 || flag7)) ? 1 : 0);
		int num5;
		if (Video && hasAppIcon)
		{
			Track? obj = track;
			num5 = (((object)obj == null || !obj.NotMusic) ? 1 : 0);
		}
		else
		{
			num5 = 0;
		}
		bool flag8 = (byte)num5 != 0;
		dictionary["wo"] = (flag8 ? 0.0 : num4);
		dictionary["io"] = (flag8 ? num4 : 0.0);
		dictionary["bi"] = num + 1.0;
		dictionary["wx"] = 9.0 + (flag2 ? 10.5 : 9.0);
		dictionary["wy"] = num2;
		return dictionary;
	}

	public void ModeChanged(IslandMode mode, bool animated)
	{
		if (layerMode == mode && layer != null)
		{
			return;
		}
		ContainerVisual containerVisual = layer;
		layerMode = mode;
		BuildLayer(mode);
		if (containerVisual != null)
		{
			if (animated)
			{
				FadeOut(containerVisual);
				Slide(containerVisual, incoming: false);
			}
			else
			{
				Detach(containerVisual);
			}
		}
		if (layer != null)
		{
			if (animated)
			{
				FadeIn(layer);
				Slide(layer, incoming: true);
			}
			else
			{
				layer.Opacity = 1f;
			}
		}
	}

	public void RebuildLayer()
	{
		IslandMode? islandMode = layerMode;
		if (islandMode.HasValue)
		{
			IslandMode valueOrDefault = islandMode.GetValueOrDefault();
			ContainerVisual containerVisual = layer;
			BuildLayer(valueOrDefault);
			if (containerVisual != null)
			{
				Detach(containerVisual);
			}
			if (layer != null)
			{
				layer.Opacity = 1f;
			}
		}
	}

	private void FadeIn(Visual v)
	{
		v.Opacity = 0f;
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(0f, 0f);
		scalarKeyFrameAnimation.InsertKeyFrame(1f, 1f, c.CreateCubicBezierEasingFunction(new Vector2(0f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = Melora.Island.Island.ContentIn;
		scalarKeyFrameAnimation.DelayTime = Melora.Island.Island.ContentInDelay;
		scalarKeyFrameAnimation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
	}

	private void FadeOut(Visual v)
	{
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, 0f, c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(1f, 1f)));
		scalarKeyFrameAnimation.Duration = Melora.Island.Island.ContentOut;
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		compositionScopedBatch.End();
		compositionScopedBatch.Completed += delegate
		{
			Detach(v);
		};
	}

	private void BuildLayer(IslandMode mode)
	{
		layer = null;
		playerLayer = null;
		progressLayer = null;
		timeLeftPlace = null;
		timeLeft = null;
		fill = null;
		bigScrub = null;
		playerBars.Clear();
		hits = new List<Hit>();
		hoverTile = null;
		Melora.Island.Size size = Melora.Island.Island.Size(geometry.NotchSize, mode, state.PickerRows, state.BigTab, state.Bare, state.Scale, CaptionRow());
		switch (mode)
		{
		case IslandMode.Player:
			layer = BuildPlayer(size);
			playerLayer = layer;
			UpdateProgress();
			break;
		case IslandMode.Caption:
			layer = BuildCaption(size);
			break;
		case IslandMode.Level:
			layer = BuildLevel(size);
			break;
		case IslandMode.Notice:
			layer = BuildNotice(size);
			break;
		case IslandMode.Hud:
		{
			LevelHud? hud = state.Hud;
			if ((object)hud == null || hud.Kind != LevelKind.Charging)
			{
				layer = BuildHud(size);
				break;
			}
			goto default;
		}
		case IslandMode.Lock:
			layer = BuildLock(size);
			break;
		default:
			layer = BuildM9(mode, size);
			break;
		}
		if (layer != null)
		{
			PageChrome(layer, mode, (float)size.Width);
		}
		if (layer != null)
		{
			layer.RelativeSizeAdjustment = Vector2.One;
			island.Content.Children.InsertAtTop(layer);
		}
		ShowHover(animated: false);
	}

	public void HoverAt(double? x, double y)
	{
		(double, double)? obj;
		if (x.HasValue)
		{
			double valueOrDefault = x.GetValueOrDefault();
			obj = (valueOrDefault, y);
		}
		else
		{
			obj = null;
		}
		hoverAt = obj;
		ShowHover(animated: true);
	}

	private void ShowHover(bool animated)
	{
		(double, double)? tuple = hoverAt;
		object obj;
		if (tuple.HasValue)
		{
			(double, double) valueOrDefault = tuple.GetValueOrDefault();
			obj = HitTest(valueOrDefault.Item1, valueOrDefault.Item2)?.Hover;
		}
		else
		{
			obj = null;
		}
		Visual visual = (Visual)obj;
		if ((object)visual != hoverTile)
		{
			if (hoverTile != null)
			{
				FadeTile(hoverTile, 0f, animated);
			}
			hoverTile = visual;
			if (visual != null)
			{
				FadeTile(visual, 1f, animated);
			}
		}
	}

	private void FadeTile(Visual v, float to, bool animated)
	{
		if (!animated || Still)
		{
			v.StopAnimation("Opacity");
			v.Opacity = to;
			return;
		}
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		scalarKeyFrameAnimation.InsertKeyFrame(1f, to, c.CreateCubicBezierEasingFunction(new Vector2(0f, 0f), new Vector2(0.58f, 1f)));
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.14);
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
	}

	private SpriteVisual HoverSquare(float side)
	{
		SpriteVisual spriteVisual = paint.Capsule(new Vector2(side, side), Painter.White(0.1), side * 0.3f);
		spriteVisual.Opacity = 0f;
		return spriteVisual;
	}

	private void Put(ContainerVisual into, Visual v, float x, float y, string from = "left")
	{
		string text = ((from == "right") ? (IslandVisual.Right + " - " + F(x)) : ((!(from == "centre")) ? (IslandVisual.Left + " + " + F(x)) : $"({IslandVisual.Left} + {IslandVisual.Right}) / 2 + {F(x)}"));
		string dips = text;
		island.Bind(v, "Offset", $"Vector3({IslandVisual.Snap(dips)}, {IslandVisual.Snap("p.t + " + F(y))}, 0)");
		into.Children.InsertAtTop(v);
	}

	private static string F(float v)
	{
		return v.ToString("0.###", CultureInfo.InvariantCulture);
	}

	private ContainerVisual BuildPlayer(Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		float num = (float)size.Width;
		float k = K;
		float num2 = 20f * k;
		float num3 = 46f * k;
		float artTop = ArtTop;
		Vector2 vector = VideoArt * k;
		bool video = Video;
		bool flag = true;
		float num4 = (video ? vector.X : num3);
		float num5 = (flag ? (num2 + num4 + 12f * k) : num2);
		float maxWidth = num - num5 - num2 - (flag ? 0f : (28f * k)) - 28f * k;
		Track track = this.track;
		if (video && track != null)
		{
			bool flag2 = track.Site == "YouTube";
			SpriteVisual spriteVisual = paint.Glyph(flag2 ? "play.rectangle.fill" : "play.circle.fill", 8.5f * k, flag2 ? Windows.UI.Color.FromArgb(byte.MaxValue, byte.MaxValue, 51, 51) : Painter.White(0.7));
			SpriteVisual spriteVisual2 = paint.Text(track.Site, 9f * k, Weight.Medium, Painter.White(0.7), vector.X - spriteVisual.Size.X - 3f * k);
			float num6 = spriteVisual.Size.X + 3f * k + spriteVisual2.Size.X;
			float num7 = num2 + (vector.X - num6) / 2f;
			float num8 = artTop + vector.Y + 2f * k;
			Put(containerVisual, spriteVisual, num7, num8 + (spriteVisual2.Size.Y - spriteVisual.Size.Y) / 2f);
			Put(containerVisual, spriteVisual2, num7 + spriteVisual.Size.X + 3f * k, num8);
		}
		Painter painter = paint;
		string text = track?.Title;
		SpriteVisual spriteVisual3 = painter.Text((text != null && text.Length > 0) ? text : Strings.Get("Player.NotPlaying"), 13.5f * k, Weight.Bold, Painter.White(1.0), maxWidth);
		SpriteVisual spriteVisual4 = paint.Text(track?.Artist ?? "", 11.5f * k, Weight.Medium, Painter.White(0.6), maxWidth);
		float num9 = spriteVisual3.Size.Y + 1f * k + spriteVisual4.Size.Y;
		float num10 = artTop + (num3 - num9) / 2f;
		if (flag)
		{
			Put(containerVisual, spriteVisual3, num5, num10);
			Put(containerVisual, spriteVisual4, num5, num10 + spriteVisual3.Size.Y + 1f * k);
		}
		else
		{
			Put(containerVisual, spriteVisual3, (0f - spriteVisual3.Size.X) / 2f, num10, "centre");
			Put(containerVisual, spriteVisual4, (0f - spriteVisual4.Size.X) / 2f, num10 + spriteVisual3.Size.Y + 1f * k, "centre");
		}
		hits.Add(new Hit("title", new Melora.Island.Rect(num5, artTop, num - num5 - num2 - 28f * k, num3), delegate
		{
			OnTitle?.Invoke();
		}));
		hits.Add(new Hit("cover", new Melora.Island.Rect(num2, artTop, num4, video ? vector.Y : num3), delegate
		{
		}));
		ContainerVisual v = Wave(playerBars);
		TintWave(playerBars);
		Put(containerVisual, v, num2 + 20f, artTop + num3 / 2f - 7f, "right");
		Animate(playerBars, track?.Playing ?? false);
		SpriteVisual v2 = paint.Capsule(new Vector2(22f, 22f), Painter.White(0.12), 11f);
		SpriteVisual v3 = StyleArrows("arrow.up.left.and.arrow.down.right");
		float num11 = (float)geometry.Notch.Height / 2f - 11f;
		Put(containerVisual, v2, 34f, num11, "right");
		Put(containerVisual, v3, 34f, num11, "right");
		hits.Add(new Hit("style", new Melora.Island.Rect(num - 12f - 22f, num11, 22.0, 22.0), delegate
		{
			OnToggleStyle?.Invoke();
		}));
		commonHits = hits.Count;
		bottom = BuildBottom(num, artTop);
		bottomHits = hits.Count;
		containerVisual.Children.InsertAtTop(bottom);
		return containerVisual;
	}

	private ContainerVisual BuildBottom(float w, float artTop)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.RelativeSizeAdjustment = Vector2.One;
		progressLayer = null;
		timeLeft = null;
		fill = null;
		lineTrack = null;
		timeLeftPlace = null;
		playButtonBox = null;
		playButtonGlyph = null;
		scroller = null;
		volumeBar = null;
		rows.Clear();
		appFills.Clear();
		if (state.ShowDevices)
		{
			BuildPicker(containerVisual, w, artTop);
		}
		else
		{
			BuildControls(containerVisual, w, artTop);
		}
		return containerVisual;
	}

	public void DevicesChanged(bool animated)
	{
		ContainerVisual containerVisual = playerLayer;
		if ((object)containerVisual == null)
		{
			return;
		}
		ContainerVisual old = bottom;
		if ((object)old == null)
		{
			return;
		}
		if (state.ShowDevices)
		{
			scroll = 0f;
		}
		int bottomCount = Math.Clamp(bottomHits, commonHits, hits.Count);
		List<Hit> chrome = hits.GetRange(bottomCount, hits.Count - bottomCount);
		hits.RemoveRange(commonHits, hits.Count - commonHits);
		if (hoverTile != null)
		{
			FadeTile(hoverTile, 0f, animated: false);
			hoverTile = null;
		}
		bottom = BuildBottom(PlayerWidth, ArtTop);
		bottomHits = hits.Count;
		hits.AddRange(chrome);
		containerVisual.Children.InsertAtTop(bottom);
		ShowHover(animated: false);
		if (!state.ShowDevices)
		{
			UpdateProgress();
		}
		if (!animated || Still)
		{
			Detach(old);
			return;
		}
		SpringOpacity(old, 1f, 0f, Melora.Island.Island.Ease, delegate
		{
			Detach(old);
		});
		SpringOpacity(bottom, 0f, 1f, Melora.Island.Island.Ease);
	}

	public void AudioChanged(bool listChanged)
	{
		if (playerLayer == null)
		{
			return;
		}
		if (listChanged)
		{
			DevicesChanged(animated: false);
			return;
		}
		SetVolumeLine(state.OutputVolume);
		foreach (AppAudio pickerApp in state.PickerApps)
		{
			if (appFills.TryGetValue(pickerApp.Key, out (SpriteVisual, float) value))
			{
				SetAppLine(value, pickerApp.Volume, pickerApp.Muted);
			}
		}
	}

	private void BuildControls(ContainerVisual b, float w, float artTop)
	{
		Track track = this.track;
		bool video = Video;
		float k = K;
		float num = 20f * k;
		float num2 = 46f * k;
		progressLayer = b;
		bool num3 = !video || !((track?.Duration ?? 0.0) <= 0.0);
		lineU = 1.3f * k;
		if (num3)
		{
			float num4 = lineU;
			double num5 = Math.Max(track?.Duration ?? 0.0, 1.0);
			float num6 = (float)Formats.TimeWidth(num5, 22.0) * num4;
			float num7 = (float)Formats.TimeWidth(num5, 24.0) * num4;
			float num8 = artTop + num2 + 6f * k + 9f * k;
			float num9 = num + num6 + 4f * num4;
			lineWidth = w - 2f * num - num6 - num7 - 8f * num4;
			float num10 = 4.5f * num4;
			lineTrack = LiveCapsule(Painter.White(0.25), num10);
			lineTrack.Size = new Vector2(lineWidth, num10);
			lineTrack.AnchorPoint = new Vector2(0f, 0.5f);
			Put(b, lineTrack, num9, num8);
			fill = LiveCapsule(artwork?.Tint ?? Artwork.NoTint, num10);
			fill.AnchorPoint = new Vector2(0f, 0.5f);
			Put(b, fill, num9, num8);
			timeLeftPlace = (new Vector3(num, num8, 0f), num6);
			SpriteVisual spriteVisual = paint.Text(Formats.Time(num5), 8f * num4, Weight.Semibold, Painter.White(0.85), num7, tabular: true);
			Put(b, spriteVisual, num + spriteVisual.Size.X, num8 - spriteVisual.Size.Y / 2f, "right");
			hits.Add(new Hit("scrub", new Melora.Island.Rect(num9, num8 - 7f * num4, lineWidth, 14f * num4)));
		}
		float num11 = artTop + num2 + 34f * k + 19f * k;
		string symbol = (video ? "gobackward.15" : "backward.fill");
		string symbol2 = (video ? "goforward.15" : "forward.fill");
		bool enabled = track?.Controls ?? true;
		float num12 = 38f * k + 24f * k;
		Control(b, w, "previous", symbol, 20f, 0f - num12, num11, enabled, delegate
		{
			OnPrevious?.Invoke();
		});
		Control(b, w, "playpause", ((object)track != null && track.Playing) ? "pause.fill" : "play.fill", 29f, 0f, num11, enabled, delegate
		{
			OnPlayPause?.Invoke();
		});
		Control(b, w, "next", symbol2, 20f, num12, num11, enabled, delegate
		{
			OnNext?.Invoke();
		});
		float outputSide = OutputSide;
		Visual v = OutputButton(lit: false);
		Put(b, v, num + 2f * k + outputSide, num11 - outputSide / 2f, "right");
		hits.Add(new Hit("output", new Melora.Island.Rect(w - num - 2f * k - outputSide, num11 - 14f * k, outputSide, 28f * k), delegate
		{
			OnToggleDevices?.Invoke();
		}));
	}

	private Visual OutputButton(bool lit)
	{
		float k = K;
		float outputSide = OutputSide;
		if (state.CurrentIsAirPods)
		{
			SpriteVisual spriteVisual = AirPodsSheet.Picture(paint.Graphics, new Vector2(28f, 21.33f) * k, turning: false);
			if ((object)spriteVisual != null)
			{
				ContainerVisual containerVisual = c.CreateContainerVisual();
				containerVisual.Size = new Vector2(outputSide, outputSide);
				spriteVisual.Offset = new Vector3(outputSide / 2f - spriteVisual.Size.X / 2f, outputSide / 2f - spriteVisual.Size.Y / 2f, 0f);
				containerVisual.Children.InsertAtTop(spriteVisual);
				containerVisual.Opacity = (lit ? 1f : 0.85f);
				return containerVisual;
			}
		}
		return paint.Glyph(state.CurrentSymbol, OutputGlyph(state.CurrentSymbol, 18f * k, 1.3f), Painter.White(lit ? 1.0 : 0.75), outputSide);
	}

	private void BuildPicker(ContainerVisual b, float w, float artTop)
	{
		float k = K;
		float num = 20f * k;
		float num2 = w - 2f * num;
		float num3 = artTop + 46f * k + 6f * k;
		float num4 = (float)((double)Math.Min(Math.Max(1, state.Outputs.Count + state.PickerApps.Count), 2) * 18.5) * k;
		float num5 = 18.15f * k;
		float num6 = num;
		float num7 = 3f * k;
		rowH = num5;
		listLeft = num6;
		appThick = num7;
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(num2, num4);
		containerVisual.Clip = c.CreateInsetClip();
		Put(b, containerVisual, num, num3);
		ContainerVisual containerVisual2 = c.CreateContainerVisual();
		containerVisual2.Size = new Vector2(num2, num4);
		containerVisual.Children.InsertAtTop(containerVisual2);
		scroller = containerVisual2;
		float num8 = 0f;
		foreach (OutputDevice output in state.Outputs)
		{
			DeviceRow(containerVisual2, output, num8, num2);
			num8 += rowH;
		}
		foreach (AppAudio pickerApp in state.PickerApps)
		{
			AppRow(containerVisual2, pickerApp, num8, num2);
			num8 += rowH;
		}
		if (state.Outputs.Count == 0 && state.PickerApps.Count == 0)
		{
			NoOutputRow(containerVisual2, num2);
		}
		num7 = num3;
		num6 = num4;
		num5 = num8;
		listTop = num7;
		listHeight = num6;
		rowsHeight = num5;
		scroll = Math.Clamp(scroll, 0f, MathF.Max(0f, rowsHeight - listHeight));
		containerVisual2.Offset = new Vector3(0f, 0f - scroll, 0f);
		hits.Add(new Hit("list", new Melora.Island.Rect(num, num3, num2, num4)));
		float num9 = num3 + num4 + 6f * k + 10f * k;
		float num10 = 8f * k;
		float num11 = 12.5f * k;
		float num12 = 8f * k;
		float outputSide = OutputSide;
		volumeX0 = num + num10 + num12;
		volumeW = num2 - num10 - num11 - outputSide - 3f * num12;
		volumeU = 1.05f * k;
		float opacity = (state.HasVolume ? 1f : 0.35f);
		SpriteVisual spriteVisual = paint.Glyph("speaker.fill", 8f * k, Painter.White(0.7));
		spriteVisual.Opacity = opacity;
		Put(b, spriteVisual, num + num10 / 2f - spriteVisual.Size.X / 2f, num9 - spriteVisual.Size.Y / 2f);
		SpriteVisual spriteVisual2 = paint.Glyph("speaker.wave.3.fill", 8f * k, Painter.White(0.7));
		spriteVisual2.Opacity = opacity;
		Put(b, spriteVisual2, volumeX0 + volumeW + num12 + num11 / 2f - spriteVisual2.Size.X / 2f, num9 - spriteVisual2.Size.Y / 2f);
		float num13 = 14f * volumeU;
		ContainerVisual containerVisual3 = c.CreateContainerVisual();
		containerVisual3.Size = new Vector2(volumeW, num13);
		containerVisual3.Opacity = opacity;
		volumeTrack = LiveCapsule(Painter.White(0.25), 3f * volumeU);
		volumeFill = LiveCapsule(Painter.White(0.9), 3f * volumeU);
		containerVisual3.Children.InsertAtTop(volumeTrack);
		containerVisual3.Children.InsertAtTop(volumeFill);
		Put(b, containerVisual3, volumeX0, num9 - num13 / 2f);
		volumeBar = containerVisual3;
		SetVolumeLine(state.HasVolume ? state.OutputVolume : 0.0);
		VolumeHits(num, volumeX0 + volumeW + num12 + num11, num9, 20f * k, num13);
		float num14 = 27f * k;
		SpriteVisual v = paint.Capsule(new Vector2(num14, num14), Painter.White(0.18), num14 / 2f);
		Put(b, v, num + outputSide / 2f + num14 / 2f, num9 - num14 / 2f, "right");
		Visual v2 = OutputButton(lit: true);
		Put(b, v2, num + outputSide, num9 - outputSide / 2f, "right");
		hits.Add(new Hit("output", new Melora.Island.Rect(w - num - outputSide, num9 - 14f * k, outputSide, 28f * k), delegate
		{
			OnToggleDevices?.Invoke();
		}));
	}

	private void VolumeHits(float left, float right, float mid, float rowHeight, float barH)
	{
		hits.Add(new Hit("volume-row", new Melora.Island.Rect(left, mid - rowHeight / 2f, right - left, rowHeight), delegate
		{
		}));
		if (state.HasVolume)
		{
			hits.Add(new Hit("volume", new Melora.Island.Rect(volumeX0, mid - barH / 2f, volumeW, barH)));
		}
	}

	private void NoOutputRow(ContainerVisual list, float listW)
	{
		Windows.UI.Color color = Painter.White(0.5);
		float num = 1.1f * K;
		float num2 = 9f * num + 5.5f * num;
		float num3 = 7f * num;
		float num4 = 22f * K;
		SpriteVisual spriteVisual = paint.Glyph("speaker.slash.fill", 9f * num, color, num4);
		spriteVisual.Offset = new Vector3((num2 - num4) / 2f, (rowH - num4) / 2f, 0f);
		list.Children.InsertAtTop(spriteVisual);
		SpriteVisual spriteVisual2 = paint.Text(Strings.Get("Island.NoOutput"), 10f * num, Weight.Regular, color, listW - num2 - num3);
		spriteVisual2.Offset = new Vector3(num2 + num3, (rowH - spriteVisual2.Size.Y) / 2f, 0f);
		list.Children.InsertAtTop(spriteVisual2);
	}

	private static float OutputGlyph(string symbol, float size, float wide = 1.45f)
	{
		if (!(symbol == "laptopcomputer"))
		{
			return size;
		}
		return size * wide;
	}

	private void DeviceRow(ContainerVisual list, OutputDevice d, float y, float listW)
	{
		bool flag = d.Id == state.CurrentOutput;
		Windows.UI.Color color = Painter.White(flag ? 1.0 : 0.75);
		float num = 1.1f * K;
		float num2 = 9f * num + 5.5f * num;
		float num3 = 7f * num;
		float num4 = 22f * K;
		SpriteVisual spriteVisual = paint.Glyph(state.OutputSymbol(d), OutputGlyph(state.OutputSymbol(d), 9f * num), color, num4);
		spriteVisual.Offset = new Vector3((num2 - num4) / 2f, y + (rowH - num4) / 2f, 0f);
		list.Children.InsertAtTop(spriteVisual);
		float num5 = listW - num2 - num3;
		if (flag)
		{
			SpriteVisual spriteVisual2 = paint.Glyph("checkmark.bold", 8f * num * 1.15f, color);
			spriteVisual2.Offset = new Vector3(listW - spriteVisual2.Size.X, y + (rowH - spriteVisual2.Size.Y) / 2f, 0f);
			list.Children.InsertAtTop(spriteVisual2);
			num5 -= spriteVisual2.Size.X + num3;
		}
		SpriteVisual spriteVisual3 = paint.Text(d.Name, 10f * num, flag ? Weight.Semibold : Weight.Regular, color, num5);
		spriteVisual3.Offset = new Vector3(num2 + num3, y + (rowH - spriteVisual3.Size.Y) / 2f, 0f);
		list.Children.InsertAtTop(spriteVisual3);
		rows.Add(new PickerRow(d.Id, App: false, 0f, 0f));
	}

	private void AppRow(ContainerVisual list, AppAudio a, float y, float listW)
	{
		float k = K;
		float num = 1.1f * k;
		float num2 = 9f * num + 5.5f * num;
		float num3 = 7f * num;
		float num4 = 12f * k;
		float num5 = 72f * k;
		Windows.UI.Color color = Painter.White(0.75);
		Artwork artwork = AppIcon(a.IconPath);
		SpriteVisual spriteVisual;
		if (artwork != null)
		{
			spriteVisual = c.CreateSpriteVisual();
			spriteVisual.Size = new Vector2(num4, num4);
			spriteVisual.Brush = paint.Cover(artwork, new Vector2(num4, num4), Windows.UI.Color.FromArgb(0, 0, 0, 0));
			spriteVisual.Offset = new Vector3((num2 - num4) / 2f, y + (rowH - num4) / 2f, 0f);
		}
		else
		{
			spriteVisual = paint.Glyph("macwindow", 9f * num, color, num2);
			spriteVisual.Offset = new Vector3(0f, y + (rowH - num2) / 2f, 0f);
		}
		list.Children.InsertAtTop(spriteVisual);
		SpriteVisual spriteVisual2 = paint.Text(a.Name, 10f * num, Weight.Regular, color, listW - num2 - 2f * num3 - num5);
		spriteVisual2.Offset = new Vector3(num2 + num3, y + (rowH - spriteVisual2.Size.Y) / 2f, 0f);
		list.Children.InsertAtTop(spriteVisual2);
		float num6 = listW - num5;
		float y2 = y + rowH / 2f - appThick / 2f;
		SpriteVisual spriteVisual3 = paint.Capsule(new Vector2(num5, appThick), Painter.White(0.25));
		spriteVisual3.Offset = new Vector3(num6, y2, 0f);
		list.Children.InsertAtTop(spriteVisual3);
		SpriteVisual spriteVisual4 = LiveCapsule(Painter.White(1.0), appThick);
		spriteVisual4.Offset = new Vector3(num6, y2, 0f);
		list.Children.InsertAtTop(spriteVisual4);
		appFills[a.Key] = (spriteVisual4, num5);
		SetAppLine(appFills[a.Key], a.Volume, a.Muted);
		rows.Add(new PickerRow(a.Key, App: true, num6, num5));
	}

	private Artwork? AppIcon(string? path)
	{
		if (path == null)
		{
			return null;
		}
		if (appIcons.TryGetValue(path, out Artwork value))
		{
			return value;
		}
		Artwork artwork = null;
		try
		{
			AppIcons.Icon icon = AppIcons.FromFile(path, 32);
			if ((object)icon != null)
			{
				artwork = new Artwork
				{
					Key = "icon:" + path,
					Width = icon.Size,
					Height = icon.Size,
					Pixels = icon.Pixels
				};
			}
		}
		catch (Exception ex)
		{
			Log.Info("island: no icon from " + path + ": " + ex.Message);
		}
		appIcons[path] = artwork;
		return artwork;
	}

	private void SetAppLine((SpriteVisual fill, float width) f, double level, bool muted)
	{
		f.fill.Size = new Vector2(MathF.Max(appThick, f.width * (float)Math.Clamp(level, 0.0, 1.0)), appThick);
		f.fill.Opacity = (muted ? 0.35f : 0.9f);
	}

	private void SetVolumeLine(double level)
	{
		if (!(volumeBar == null) && !(volumeTrack == null) && !(volumeFill == null))
		{
			float num = (float)(volumeDragging ? 5 : 3) * volumeU;
			float num2 = volumeBar.Size.Y / 2f;
			volumeTrack.Size = new Vector2(volumeW, num);
			volumeTrack.Offset = new Vector3(0f, num2 - num / 2f, 0f);
			volumeFill.Size = new Vector2(MathF.Max(num, volumeW * (float)Math.Clamp(level, 0.0, 1.0)), num);
			volumeFill.Offset = new Vector3(0f, num2 - num / 2f, 0f);
		}
	}

	public void DragVolume(bool dragging, double level)
	{
		volumeDragging = dragging;
		SetVolumeLine(level);
	}

	public double VolumeAt(double bodyX)
	{
		if (!(volumeW <= 0f))
		{
			return Math.Clamp((bodyX - (double)volumeX0) / (double)volumeW, 0.0, 1.0);
		}
		return 0.0;
	}

	public (string Id, bool App, double? Level)? RowAt(double bodyX, double bodyY)
	{
		if (scroller == null || bodyY < (double)listTop || bodyY >= (double)(listTop + listHeight))
		{
			return null;
		}
		int num = (int)((bodyY - (double)listTop + (double)scroll) / (double)rowH);
		if (num < 0 || num >= rows.Count)
		{
			return null;
		}
		PickerRow pickerRow = rows[num];
		double num2 = bodyX - (double)listLeft;
		double? item = ((pickerRow.App && num2 >= (double)(pickerRow.SliderX - 6f) && num2 <= (double)(pickerRow.SliderX + pickerRow.SliderW + 6f)) ? new double?(Math.Clamp((num2 - (double)pickerRow.SliderX) / (double)pickerRow.SliderW, 0.0, 1.0)) : ((double?)null));
		return (pickerRow.Id, pickerRow.App, item);
	}

	public double? AppLineAt(string key, double bodyX)
	{
		PickerRow pickerRow = rows.FirstOrDefault((PickerRow r) => r.App && r.Id == key);
		if ((object)pickerRow == null)
		{
			return null;
		}
		return Math.Clamp((bodyX - (double)listLeft - (double)pickerRow.SliderX) / (double)pickerRow.SliderW, 0.0, 1.0);
	}

	public void DragApp(string key, double level)
	{
		bool muted = state.PickerApps.FirstOrDefault((AppAudio a) => a.Key == key)?.Muted ?? false;
		if (appFills.TryGetValue(key, out (SpriteVisual, float) value))
		{
			SetAppLine(value, level, muted);
		}
	}

	public void ScrollList(double notches)
	{
		if (scroller == null)
		{
			return;
		}
		float num = Math.Clamp(scroll - (float)notches * rowH, 0f, MathF.Max(0f, rowsHeight - listHeight));
		if (num != scroll)
		{
			scroll = num;
			if (Still)
			{
				scroller.Offset = new Vector3(0f, 0f - num, 0f);
				return;
			}
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			vector3KeyFrameAnimation.InsertKeyFrame(1f, new Vector3(0f, 0f - num, 0f), c.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0.2f, 1f)));
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.2);
			scroller.StartAnimation("Offset", vector3KeyFrameAnimation);
		}
	}

	private void SpringOpacity(Visual v, float from, float to, Spring spring, Action? done = null)
	{
		double num = spring.SettleTime(from - to, 0.0);
		int num2 = Math.Clamp((int)(num * 60.0), 2, 120);
		ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
		for (int i = 0; i <= num2; i++)
		{
			scalarKeyFrameAnimation.InsertKeyFrame((float)i / (float)num2, Math.Clamp(to + (float)spring.At(num * (double)i / (double)num2, from - to, 0.0).Offset, 0f, 1f), c.CreateLinearEasingFunction());
		}
		scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(num);
		v.Opacity = from;
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		compositionScopedBatch.End();
		if (done != null)
		{
			compositionScopedBatch.Completed += delegate
			{
				Guard.Run("island: an animation's end", done);
			};
		}
	}

	private void Control(ContainerVisual l, float w, string name, string symbol, float size, float fromCentre, float midY, bool enabled, Action tap)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		float k = K;
		float num = 38f * k;
		float num2 = 38f * k;
		float num3 = MathF.Max(num, num2) + 6f;
		containerVisual.Size = new Vector2(num3, num3);
		containerVisual.CenterPoint = new Vector3(num3 / 2f, num3 / 2f, 0f);
		SpriteVisual spriteVisual = paint.Capsule(new Vector2(num3, num3), Painter.White(0.13), num3 / 2f);
		spriteVisual.Opacity = 0f;
		containerVisual.Children.InsertAtTop(spriteVisual);
		SpriteVisual spriteVisual2 = HoverSquare(num3);
		containerVisual.Children.InsertAtTop(spriteVisual2);
		SpriteVisual newChild = paint.Glyph(symbol, size * k, Painter.White(enabled ? 1.0 : 0.35), num3);
		containerVisual.Children.InsertAtTop(newChild);
		Put(l, containerVisual, fromCentre - num3 / 2f, midY - num3 / 2f, "centre");
		if (name == "playpause")
		{
			playButtonGlyph = newChild;
			playButtonBox = containerVisual;
			playButtonSize = size * k;
		}
		if (enabled)
		{
			hits.Add(new Hit(name, new Melora.Island.Rect(w / 2f + fromCentre - num / 2f, midY - num2 / 2f, num, num2), tap, containerVisual, spriteVisual2));
		}
	}

	private void UpdatePlayButton()
	{
		CubicBezierEasingFunction ease;
		if (playButtonBox is ContainerVisual containerVisual)
		{
			SpriteVisual spriteVisual = playButtonGlyph;
			if ((object)spriteVisual != null)
			{
				Painter painter = paint;
				Track? obj = track;
				SpriteVisual spriteVisual2 = painter.Glyph(((object)obj != null && obj.Playing) ? "pause.fill" : "play.fill", playButtonSize, Painter.White(1.0), containerVisual.Size.X);
				spriteVisual2.Offset = new Vector3(0f, -4f, 0f);
				spriteVisual2.Opacity = 0f;
				containerVisual.Children.InsertAtTop(spriteVisual2);
				ease = c.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0.2f, 1f));
				To(spriteVisual, 4f, 0f);
				To(spriteVisual2, 0f, 1f);
				playButtonGlyph = spriteVisual2;
			}
		}
		void To(Visual v, float y, float o)
		{
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			vector3KeyFrameAnimation.InsertKeyFrame(1f, new Vector3(0f, y, 0f), ease);
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.22);
			ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
			scalarKeyFrameAnimation.InsertKeyFrame(1f, o, ease);
			scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.22);
			v.StartAnimation("Offset", vector3KeyFrameAnimation);
			v.StartAnimation("Opacity", scalarKeyFrameAnimation);
		}
	}

	public void SetPressed(Visual box, bool pressed)
	{
		Spring spring = new Spring(0.28, 0.55);
		float x = box.Scale.X;
		float num = (pressed ? 1.14f : 1f);
		Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
		double num2 = spring.SettleTime(x - num, 0.0);
		int num3 = Math.Clamp((int)(num2 * 120.0), 2, 200);
		for (int i = 0; i <= num3; i++)
		{
			float num4 = num + (float)spring.At(num2 * (double)i / (double)num3, x - num, 0.0).Offset;
			vector3KeyFrameAnimation.InsertKeyFrame((float)i / (float)num3, new Vector3(num4, num4, 1f), c.CreateLinearEasingFunction());
		}
		vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num2);
		box.StartAnimation("Scale", vector3KeyFrameAnimation);
		box.Scale = new Vector3(num, num, 1f);
		if (box is ContainerVisual containerVisual)
		{
			Visual visual = containerVisual.Children.FirstOrDefault();
			if ((object)visual != null)
			{
				ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
				scalarKeyFrameAnimation.InsertKeyFrame(1f, pressed ? 1 : 0);
				scalarKeyFrameAnimation.Duration = TimeSpan.FromSeconds(0.15);
				visual.StartAnimation("Opacity", scalarKeyFrameAnimation);
			}
		}
	}

	private SpriteVisual LiveCapsule(Windows.UI.Color color, float height)
	{
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(height, height);
		spriteVisual.Brush = c.CreateColorBrush(color);
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		compositionRoundedRectangleGeometry.CornerRadius = new Vector2(height / 2f, height / 2f);
		ExpressionAnimation expressionAnimation = c.CreateExpressionAnimation("v.Size");
		expressionAnimation.SetReferenceParameter("v", spriteVisual);
		compositionRoundedRectangleGeometry.StartAnimation("Size", expressionAnimation);
		spriteVisual.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
		return spriteVisual;
	}

	public void UpdateProgress(double? scrubFraction = null)
	{
		UpdateBigScrub(scrubFraction);
		ContainerVisual containerVisual = progressLayer;
		if ((object)containerVisual == null)
		{
			return;
		}
		(Vector3, float)? tuple = timeLeftPlace;
		if (!tuple.HasValue)
		{
			return;
		}
		(Vector3, float) valueOrDefault = tuple.GetValueOrDefault();
		double num = Math.Max(track?.Duration ?? 0.0, 1.0);
		double num2 = Math.Min(PositionAt(now()), num);
		double num3;
		if (scrubFraction.HasValue)
		{
			double valueOrDefault2 = scrubFraction.GetValueOrDefault();
			num3 = valueOrDefault2 * num;
		}
		else
		{
			num3 = num2;
		}
		double num4 = num3;
		SpriteVisual spriteVisual = paint.Text(Formats.Time(num4), 8f * lineU, Weight.Semibold, Painter.White((!scrubFraction.HasValue) ? 0.85 : 1.0), valueOrDefault.Item2, tabular: true);
		if (timeLeft != null)
		{
			Detach(timeLeft);
		}
		timeLeft = spriteVisual;
		Put(containerVisual, spriteVisual, valueOrDefault.Item1.X, valueOrDefault.Item1.Y - spriteVisual.Size.Y / 2f);
		if (fill == null)
		{
			return;
		}
		float thick = ((!scrubFraction.HasValue) ? 4.5f : MathF.Max(5f, 6.1f)) * lineU;
		if (lineTrack != null)
		{
			lineTrack.Size = new Vector2(lineWidth, thick);
		}
		fill.StopAnimation("Size");
		fill.Size = new Vector2(Width(num4 / num), thick);
		if (!scrubFraction.HasValue)
		{
			Track? obj = track;
			if ((object)obj != null && obj.Playing && num > 1.0)
			{
				Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
				vector2KeyFrameAnimation.InsertKeyFrame(0f, new Vector2(Width(num2 / num), thick));
				vector2KeyFrameAnimation.InsertKeyFrame(1f, new Vector2(Width(1.0), thick), c.CreateLinearEasingFunction());
				vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(Math.Max(0.1, num - num2));
				fill.StartAnimation("Size", vector2KeyFrameAnimation);
			}
		}
		float Width(double fraction)
		{
			return MathF.Max(thick, lineWidth * (float)fraction);
		}
	}

	private static (string Up, string Length) CaptionWords(TimeSpan length)
	{
		return (Up: Strings.Get("Caption.TimesUp"), Length: "  ·  " + Strings.Format("Caption.TimerLength", Formats.TimerLength(length.TotalSeconds)));
	}

	public double CaptionRow()
	{
		TimeSpan? timerNotice = state.TimerNotice;
		if (timerNotice.HasValue)
		{
			TimeSpan valueOrDefault = timerNotice.GetValueOrDefault();
			(TimeSpan, double)? tuple = captionRow;
			if (tuple.HasValue)
			{
				(TimeSpan, double) valueOrDefault2 = tuple.GetValueOrDefault();
				if (valueOrDefault2.Item1 == valueOrDefault)
				{
					return valueOrDefault2.Item2;
				}
			}
			(string Up, string Length) tuple2 = CaptionWords(valueOrDefault);
			string item = tuple2.Up;
			string item2 = tuple2.Length;
			double num = CaptionIcon + 6f + paint.RunsWidth(11.5f, (item, Weight.Semibold), (item2, Weight.Regular));
			captionRow = (valueOrDefault, num);
			return num;
		}
		return 0.0;
	}

	private ContainerVisual BuildCaption(Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		float num = (float)size.Width;
		float num2 = (float)geometry.Notch.Height / 2f;
		TimeSpan? timerNotice = state.TimerNotice;
		if (timerNotice.HasValue)
		{
			TimeSpan valueOrDefault = timerNotice.GetValueOrDefault();
			SpriteVisual v = paint.Glyph("timer", 11.5f, Windows.UI.Color.FromArgb(byte.MaxValue, byte.MaxValue, 159, 10), CaptionIcon);
			(string Up, string Length) tuple = CaptionWords(valueOrDefault);
			string item = tuple.Up;
			string item2 = tuple.Length;
			float maxWidth = MathF.Max(1f, num - 32f - CaptionIcon - 6f);
			SpriteVisual spriteVisual = paint.Runs(11.5f, maxWidth, (item, Weight.Semibold, Painter.White(1.0)), (item2, Weight.Regular, Painter.White(0.65)));
			float num3 = CaptionIcon + 6f + spriteVisual.Size.X;
			Put(containerVisual, v, (0f - num3) / 2f, num2 - CaptionIcon / 2f, "centre");
			Put(containerVisual, spriteVisual, (0f - num3) / 2f + CaptionIcon + 6f, num2 - spriteVisual.Size.Y / 2f, "centre");
		}
		hits.Add(new Hit("caption", new Melora.Island.Rect(0.0, 0.0, num, size.Height), delegate
		{
			OnCaption?.Invoke();
		}));
		return containerVisual;
	}

	private ContainerVisual BuildHud(Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		LevelHud hud = state.Hud;
		if ((object)hud == null)
		{
			return containerVisual;
		}
		float num = (float)size.Height;
		SpriteVisual v = paint.Glyph(hud.Symbol, 12f, Painter.White(1.0), 22f);
		Put(containerVisual, v, 12f, num / 2f - 11f);
		float num2 = 30f;
		SpriteVisual v2 = paint.Capsule(new Vector2(num2, 4f), Painter.White(0.2));
		Put(containerVisual, v2, 12f + num2, num / 2f - 2f, "right");
		SpriteVisual v3 = paint.Capsule(new Vector2(MathF.Max(4f, num2 * (float)hud.Level), 4f), Painter.White(hud.Muted ? 0.35 : 1.0));
		Put(containerVisual, v3, 12f + num2, num / 2f - 2f, "right");
		return containerVisual;
	}

	private static Windows.UI.Color LevelFillColor(bool muted)
	{
		return Painter.White(muted ? 0.35 : 1.0);
	}

	private float LevelWidth(double level)
	{
		return levelBarW * (float)Math.Clamp(level, 0.0, 1.0);
	}

	private ContainerVisual BuildLevel(Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		levelLayer = null;
		LevelHud hud = state.Hud;
		if ((object)hud == null)
		{
			return containerVisual;
		}
		float k = K;
		float num = (float)size.Width;
		float num2 = (float)size.Height / 2f;
		float num3 = 24f * k;
		float num4 = 16f * k;
		float num5 = num3 + num4 + 19f * k;
		levelThick = 10f * k;
		levelBarW = num - num5 - 18f * k;
		levelSymbolName = LevelPanel.Symbol(hud.Kind, hud.Level, hud.Muted);
		levelSymbol = paint.Glyph(levelSymbolName, LevelGlyph, Painter.White(1.0), LevelGlyphBox);
		Put(containerVisual, levelSymbol, num3 + num4 / 2f - LevelGlyphBox / 2f, num2 - LevelGlyphBox / 2f);
		ContainerVisual containerVisual2 = c.CreateContainerVisual();
		containerVisual2.Size = new Vector2(levelBarW, levelThick);
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		compositionRoundedRectangleGeometry.Size = containerVisual2.Size;
		compositionRoundedRectangleGeometry.CornerRadius = new Vector2(levelThick / 2f, levelThick / 2f);
		containerVisual2.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.RelativeSizeAdjustment = Vector2.One;
		spriteVisual.Brush = c.CreateColorBrush(Painter.White(0.18));
		containerVisual2.Children.InsertAtTop(spriteVisual);
		float num6 = LevelWidth(hud.Level);
		levelFill = FillCapsule(LevelFillColor(hud.Muted), levelThick);
		levelFill.Size = new Vector2(num6, levelThick);
		containerVisual2.Children.InsertAtTop(levelFill);
		Put(containerVisual, containerVisual2, num5, num2 - levelThick / 2f);
		levelWidth = new SpringValue(num6);
		LevelKind kind = hud.Kind;
		bool muted = hud.Muted;
		ContainerVisual containerVisual3 = containerVisual;
		levelKind = kind;
		levelMuted = muted;
		levelLayer = containerVisual3;
		return containerVisual;
	}

	private SpriteVisual FillCapsule(Windows.UI.Color color, float thick)
	{
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Brush = c.CreateColorBrush(color);
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		ExpressionAnimation expressionAnimation = c.CreateExpressionAnimation("v.Size");
		expressionAnimation.SetReferenceParameter("v", spriteVisual);
		compositionRoundedRectangleGeometry.StartAnimation("Size", expressionAnimation);
		string value = "Min(" + F(thick / 2f) + ", v.Size.X / 2)";
		ExpressionAnimation expressionAnimation2 = c.CreateExpressionAnimation($"Vector2({value}, {value})");
		expressionAnimation2.SetReferenceParameter("v", spriteVisual);
		compositionRoundedRectangleGeometry.StartAnimation("CornerRadius", expressionAnimation2);
		spriteVisual.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
		return spriteVisual;
	}

	public bool UpdateHud()
	{
		if (layerMode == IslandMode.Level && !(layer == null) && !(layer != levelLayer) && !(levelFill == null) && !(levelSymbol == null) && levelWidth != null)
		{
			LevelHud hud = state.Hud;
			if ((object)hud != null && hud.Kind == levelKind)
			{
				string text = LevelPanel.Symbol(hud.Kind, hud.Level, hud.Muted);
				if (text != levelSymbolName)
				{
					levelSymbolName = text;
					levelSymbol.Brush = paint.Glyph(text, LevelGlyph, Painter.White(1.0), LevelGlyphBox).Brush;
				}
				if (hud.Muted != levelMuted)
				{
					levelMuted = hud.Muted;
					levelFill.Brush = c.CreateColorBrush(LevelFillColor(hud.Muted));
				}
				float num = LevelWidth(hud.Level);
				float y = levelThick;
				if (Still)
				{
					levelFill.Size = new Vector2(num, y);
					return true;
				}
				double num2 = now();
				SpringValue springValue = levelWidth;
				springValue.Retarget(num, Melora.Island.Island.LevelStep, num2);
				double num3 = springValue.Remaining(num2);
				if (num3 <= 0.0)
				{
					levelFill.StopAnimation("Size");
					levelFill.Size = new Vector2(num, y);
					return true;
				}
				int num4 = Math.Clamp((int)Math.Ceiling(num3 * 120.0), 2, 240);
				Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
				LinearEasingFunction easingFunction = c.CreateLinearEasingFunction();
				for (int i = 0; i <= num4; i++)
				{
					vector2KeyFrameAnimation.InsertKeyFrame((float)i / (float)num4, new Vector2(MathF.Max(0f, (float)springValue.Value(num2 + num3 * (double)i / (double)num4)), y), easingFunction);
				}
				vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num3);
				levelFill.StartAnimation("Size", vector2KeyFrameAnimation);
				return true;
			}
		}
		return false;
	}

	public Hit? HitTest(double x, double y)
	{
		return hits.LastOrDefault((Hit h) => h.Area.Contains(x, y));
	}

	private SpriteVisual StyleArrows(string symbol)
	{
		SpriteVisual spriteVisual = paint.Glyph(symbol, 9.5f, Painter.White(0.75), 22f);
		spriteVisual.CenterPoint = new Vector3(spriteVisual.Size.X / 2f, spriteVisual.Size.Y / 2f, 0f);
		spriteVisual.Scale = new Vector3(-1f, 1f, 1f);
		return spriteVisual;
	}

	private static void Detach(Visual v)
	{
		v.Parent?.Children.Remove(v);
	}

	private void LeyTab(ContainerVisual l, float x0, float y0, float bw, float bh)
	{
		leyCrosses.Clear();
		if (state.FileDrag)
		{
			DropZones(l, x0, y0, bw, bh);
			return;
		}
		IReadOnlyList<string> leyFiles = state.LeyFiles;
		if (leyFiles.Count == 0)
		{
			EmptyShelf(l, x0, y0, bw, bh);
			return;
		}
		float num = 78f;
		float num2 = 21.5f + num;
		float num3 = y0 + (bh - num2) / 2f;
		Header(l, x0, num3, bw, leyFiles.Count);
		float rowTop = num3 + 13.5f + 8f + 2f;
		Tiles(l, x0, rowTop, bw, leyFiles);
	}

	private void Header(ContainerVisual l, float x0, float top, float bw, int count)
	{
		string what = ((count == 1) ? Strings.Get("M9.Ley.OneFile") : Strings.Format("M9.Ley.Files", count));
		string share = Strings.Get("M9.Ley.ShareAll");
		string clear = Strings.Get("M9.Ley.Clear");
		Vector2 size = Sk.Measure(what, 11f, Weight.Semibold);
		Vector2 size2 = Sk.Measure(share, 11f, Weight.Semibold);
		Vector2 size3 = Sk.Measure(clear, 11f, Weight.Semibold);
		float num = top + 6.75f;
		Picture(l, x0, num - size.Y / 2f, size, delegate(ID2D1DeviceContext ctx)
		{
			Sk.Text(ctx, what, 11f, Weight.Semibold, Vector2.Zero, W(0.5f));
		});
		float num2 = x0 + bw - size3.X;
		float num3 = num2 - 8f - size2.X;
		Picture(l, num3, num - size2.Y / 2f, size2, delegate(ID2D1DeviceContext ctx)
		{
			Sk.Text(ctx, share, 11f, Weight.Semibold, Vector2.Zero, M9Art.Accent);
		});
		Picture(l, num2, num - size3.Y / 2f, size3, delegate(ID2D1DeviceContext ctx)
		{
			Sk.Text(ctx, clear, 11f, Weight.Semibold, Vector2.Zero, W(0.5f));
		});
		hits.Add(new Hit("ley.shareall", new Melora.Island.Rect(num3 - 4f, num - 10f, size2.X + 8f, 20.0), delegate
		{
			Ask("ley.shareall");
		}));
		hits.Add(new Hit("ley.clear", new Melora.Island.Rect(num2 - 4f, num - 10f, size3.X + 8f, 20.0), delegate
		{
			Ask("ley.clear");
		}));
	}

	private void Tiles(ContainerVisual l, float x0, float rowTop, float bw, IReadOnlyList<string> files)
	{
		leyViewWidth = bw;
		leyRowWidth = (float)files.Count * 82f - 12f;
		LeyScroll = Math.Clamp(LeyScroll, 0f, MathF.Max(0f, leyRowWidth - leyViewWidth));
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(bw, 86f);
		containerVisual.Clip = c.CreateInsetClip();
		Put(l, containerVisual, x0, rowTop - 8f);
		ContainerVisual containerVisual2 = c.CreateContainerVisual();
		containerVisual2.Offset = new Vector3(0f - LeyScroll, 0f, 0f);
		containerVisual.Children.InsertAtTop(containerVisual2);
		for (int i = 0; i < files.Count; i++)
		{
			string text = files[i];
			float num = (float)i * 82f;
			if (num + 70f < LeyScroll - 70f || num > LeyScroll + bw + 70f)
			{
				continue;
			}
			SpriteVisual spriteVisual = Tile(text);
			spriteVisual.Offset = new Vector3(num, 8f, 0f);
			containerVisual2.Children.InsertAtTop(spriteVisual);
			SpriteVisual spriteVisual2 = Sk.Sprite(new Vector2(16f, 16f), delegate(ID2D1DeviceContext ctx)
			{
				using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.3f, 0.3f, 0.3f)))
				{
					ctx.FillEllipse(new Ellipse(new Vector2(8f, 8f), 7f, 7f), brush);
				}
				Sk.Glyph(ctx, "xmark", 7f, new Vector2(8f, 8f), W(1f));
			});
			spriteVisual2.Offset = new Vector3(num + 6f + 58f + 6f - 15f, 1f, 0f);
			spriteVisual2.Opacity = ((text == leyHover) ? 1 : 0);
			containerVisual2.Children.InsertAtTop(spriteVisual2);
			float num2 = x0 + num - LeyScroll;
			Melora.Island.Rect rect = Clamp(new Melora.Island.Rect(num2, rowTop - 7f, 70.0, 85.0), x0, x0 + bw);
			if (rect.Width <= 0.0)
			{
				continue;
			}
			hits.Add(new Hit("ley.file." + i, rect));
			leyCrosses.Add((text, rect, spriteVisual2));
			Melora.Island.Rect area = Clamp(new Melora.Island.Rect(num2 + 6f + 58f + 6f - 16f, rowTop - 8f, 18.0, 18.0), x0, x0 + bw);
			int index = i;
			if (area.Width > 0.0)
			{
				hits.Add(new Hit("ley.remove." + index, area, delegate
				{
					Ask("ley.remove." + index);
				}));
			}
		}
		leyRowArea = new Melora.Island.Rect(x0, rowTop - 8f, bw, 86.0);
	}

	private static Melora.Island.Rect Clamp(Melora.Island.Rect r, float left, float right)
	{
		double num = Math.Max(r.X, left);
		double num2 = Math.Min(r.Right, right);
		return new Melora.Island.Rect(num, r.Y, Math.Max(0.0, num2 - num), r.Height);
	}

	private SpriteVisual Tile(string path)
	{
		string name = Middle(LeyShelf.NameOf(path), 10f, 70f);
		Artwork art = LeyPicture?.Invoke(path);
		return Sk.Sprite(new Vector2(70f, 76f), delegate(ID2D1DeviceContext ctx)
		{
			RectangleF rectangleF = Sketch.R(6f, 0f, 58f, 58f);
			using ID2D1Bitmap1 iD2D1Bitmap = M9Art.Bitmap(ctx, art);
			if (iD2D1Bitmap != null && art != null)
			{
				float num = MathF.Min(58f / (float)art.Width, 58f / (float)art.Height);
				float num2 = (float)art.Width * num;
				float num3 = (float)art.Height * num;
				ctx.DrawBitmap(iD2D1Bitmap, new RawRectF(rectangleF.X + (58f - num2) / 2f, rectangleF.Y + (58f - num3) / 2f, rectangleF.X + (58f + num2) / 2f, rectangleF.Y + (58f + num3) / 2f), 1f, InterpolationMode.HighQualityCubic, null, null);
			}
			else
			{
				Sk.Glyph(ctx, "doc", 26f, new Vector2(35f, 29f), W(0.5f));
			}
			using IDWriteTextFormat iDWriteTextFormat = Sk.Fonts.Format(10f);
			iDWriteTextFormat.TextAlignment = TextAlignment.Center;
			iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
			using IDWriteTextLayout textLayout = Sk.Fonts.Layout(name, iDWriteTextFormat, 70f, 14f);
			using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(W(0.7f));
			ctx.DrawTextLayout(new Vector2(0f, 62f), textLayout, defaultForegroundBrush);
		});
	}

	private string Middle(string name, float size, float width)
	{
		if (Sk.Measure(name, size, Weight.Regular).X <= width)
		{
			return name;
		}
		int num = 1;
		int num2 = name.Length - 1;
		int keep = 1;
		while (num <= num2)
		{
			int num3 = (num + num2) / 2;
			if (Sk.Measure(Cut(name, num3), size, Weight.Regular).X <= width)
			{
				keep = num3;
				num = num3 + 1;
			}
			else
			{
				num2 = num3 - 1;
			}
		}
		return Cut(name, keep);
		static string Cut(string s, int num5)
		{
			int num4 = (num5 + 1) / 2;
			int num6 = num5 - num4;
			if (num4 > 0 && char.IsHighSurrogate(s[num4 - 1]))
			{
				num4--;
			}
			int num7;
			if (num6 > 0)
			{
				num7 = num6;
				if (char.IsLowSurrogate(s[s.Length - num7]))
				{
					num6--;
				}
			}
			string text = s.Substring(0, num4);
			num7 = num6;
			return text + "…" + s.Substring(s.Length - num7);
		}
	}

	private void Backing(ID2D1DeviceContext ctx, RectangleF r, float radius)
	{
		if (Glass)
		{
			Sketch.FillRound(ctx, r, radius, new Color4(0f, 0f, 0f, 0.45f));
		}
	}

	private void EmptyShelf(ContainerVisual l, float x0, float y0, float bw, float bh)
	{
		string text = Strings.Get("M9.Ley.Empty");
		Vector2 ts = Sk.Measure(text, 11.5f, Weight.Regular);
		Picture(l, x0, y0, new Vector2(bw, bh), delegate(ID2D1DeviceContext ctx)
		{
			Backing(ctx, Sketch.R(0f, 0f, bw, bh), 14f);
			Dashed(ctx, Sketch.R(0f, 0f, bw, bh), 14f, W(0.15f), 1f, 5f, 4f);
			float num = 32.4f + ts.Y;
			float num2 = bh / 2f - num / 2f;
			Sk.Glyph(ctx, "tray", 22f, new Vector2(bw / 2f, num2 + 13.200001f), W(0.4f));
			Sk.Text(ctx, text, 11.5f, Weight.Regular, new Vector2(bw / 2f - ts.X / 2f, num2 + 26.400002f + 6f), W(0.4f));
		});
	}

	private void DropZones(ContainerVisual l, float x0, float y0, float bw, float bh)
	{
		float num = (bw - 10f) / 2f;
		Zone(l, x0, y0, num, bh, Strings.Get("M9.Ley.Keep"), "tray.and.arrow.down", state.DropTarget == LeyZone.Keep);
		Zone(l, x0 + num + 10f, y0, num, bh, Strings.Get("M9.Ley.Share"), "square.and.arrow.up", state.DropTarget == LeyZone.Share);
	}

	private void Zone(ContainerVisual l, float x, float y, float w, float h, string title, string sf, bool on)
	{
		Color4 color = (on ? M9Art.Accent : W(0.55f));
		Vector2 ts = Sk.Measure(title, 12f, Weight.Semibold);
		SpriteVisual spriteVisual = Picture(l, x, y, new Vector2(w, h), delegate(ID2D1DeviceContext ctx)
		{
			RectangleF r = Sketch.R(0f, 0f, w, h);
			Backing(ctx, r, 16f);
			Color4 color2 = (on ? new Color4(M9Art.Accent.R, M9Art.Accent.G, M9Art.Accent.B, 0.15f) : W(0.04f));
			Sketch.FillRound(ctx, r, 16f, color2);
			Dashed(ctx, r, 16f, on ? M9Art.Accent : W(0.2f), 1.5f, 6f, 5f);
			float num = 36.800003f + ts.Y;
			float num2 = h / 2f - num / 2f;
			Sk.Glyph(ctx, sf, 24f, new Vector2(w / 2f, num2 + 14.400001f), color);
			Sk.Text(ctx, title, 12f, Weight.Semibold, new Vector2(w / 2f - ts.X / 2f, num2 + 28.800001f + 8f), color);
		});
		spriteVisual.CenterPoint = new Vector3(w / 2f, h / 2f, 0f);
		spriteVisual.Scale = new Vector3(on ? 1.03f : 1f, on ? 1.03f : 1f, 1f);
	}

	private static void Dashed(ID2D1DeviceContext ctx, RectangleF r, float radius, Color4 color, float width, float on, float off)
	{
		using ID2D1Factory iD2D1Factory = ctx.Factory;
		using ID2D1StrokeStyle strokeStyle = iD2D1Factory.CreateStrokeStyle(new StrokeStyleProperties
		{
			StartCap = CapStyle.Flat,
			EndCap = CapStyle.Flat,
			DashCap = CapStyle.Flat,
			LineJoin = LineJoin.Round,
			MiterLimit = 10f,
			DashStyle = DashStyle.Custom,
			DashOffset = 0f
		}, new float[2]
		{
			on / width,
			off / width
		});
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(color);
		float num = width / 2f;
		ctx.DrawRoundedRectangle(new RoundedRectangle
		{
			Rect = Sketch.R(r.X + num, r.Y + num, r.Width - width, r.Height - width),
			RadiusX = MathF.Max(0f, radius - num),
			RadiusY = MathF.Max(0f, radius - num)
		}, brush, width, strokeStyle);
	}

	private void TrayCount(ContainerVisual l, float w, float nh, float right)
	{
		int count = state.LeyFiles.Count;
		if (count != 0)
		{
			string n = count.ToString(CultureInfo.CurrentCulture);
			Vector2 ns = Sk.Measure(n, 11.5f, Weight.Bold);
			float cw = 24f + ns.X + 8f;
			Picture(l, w - right - cw, nh / 2f - 11f, new Vector2(cw, 22f), delegate(ID2D1DeviceContext ctx)
			{
				Sketch.FillRound(ctx, Sketch.R(0f, 0f, cw, 22f), 11f, M9Art.Accent);
				Sk.Glyph(ctx, "tray.full.fill", 10f, new Vector2(14f, 11f), W(1f));
				Sk.Text(ctx, n, 11.5f, Weight.Bold, new Vector2(24f, 11f - ns.Y / 2f), W(1f), FontDesign.Default, tabular: true);
			});
			hits.Add(new Hit("ley.count", new Melora.Island.Rect(w - right - cw, nh / 2f - 11f, cw, 22.0), delegate
			{
				Ask("big.ley");
			}));
		}
	}

	public void LeyPointer(double? x, double y)
	{
		string text = null;
		if (x.HasValue)
		{
			double valueOrDefault = x.GetValueOrDefault();
			foreach (var (text2, rect, _) in leyCrosses)
			{
				if (valueOrDefault >= rect.X && valueOrDefault <= rect.Right && y >= rect.Y - 2.0 && y <= rect.Bottom)
				{
					text = text2;
					break;
				}
			}
		}
		if (text == leyHover)
		{
			return;
		}
		leyHover = text;
		foreach (var leyCross in leyCrosses)
		{
			var (text3, _, _) = leyCross;
			leyCross.Cross.Opacity = ((text3 == text) ? 1 : 0);
		}
	}

	public bool ScrollLey(double x, double y, double notches)
	{
		if (leyCrosses.Count == 0 || !leyRowArea.Contains(x, y))
		{
			return false;
		}
		float num = MathF.Max(0f, leyRowWidth - leyViewWidth);
		if (num <= 0f)
		{
			return false;
		}
		float num2 = Math.Clamp(LeyScroll - (float)notches * 40f, 0f, num);
		if (num2 == LeyScroll)
		{
			return true;
		}
		LeyScroll = num2;
		RebuildLayer();
		return true;
	}

	public void ResetLey()
	{
		LeyScroll = 0f;
		leyHover = null;
	}

	private ContainerVisual BuildLock(Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		float num = (float)geometry.Notch.Height;
		Picture(containerVisual, 11f, num / 2f - 8.5f, new Vector2(17f, 17f), Padlock);
		return containerVisual;
	}

	private static void Padlock(ID2D1DeviceContext ctx)
	{
		using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(M9Art.White(1f));
		using ID2D1StrokeStyle strokeStyle = ctx.Factory.CreateStrokeStyle(new StrokeStyleProperties
		{
			StartCap = CapStyle.Round,
			EndCap = CapStyle.Round,
			LineJoin = LineJoin.Round
		});
		using ID2D1PathGeometry iD2D1PathGeometry = ctx.Factory.CreatePathGeometry();
		using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
		{
			iD2D1GeometrySink.BeginFigure(new Vector2(5.6f, 8.8f), FigureBegin.Hollow);
			iD2D1GeometrySink.AddLine(new Vector2(5.6f, 6f));
			iD2D1GeometrySink.AddArc(new ArcSegment
			{
				Point = new Vector2(11.4f, 6f),
				Size = new Vortice.Mathematics.Size(2.8999999f, 2.8999999f),
				SweepDirection = SweepDirection.Clockwise,
				ArcSize = ArcSize.Small
			});
			iD2D1GeometrySink.AddLine(new Vector2(11.4f, 11.6f));
			iD2D1GeometrySink.EndFigure(FigureEnd.Open);
			iD2D1GeometrySink.Close();
		}
		ctx.DrawGeometry(iD2D1PathGeometry, brush, 1.7f, strokeStyle);
		Sketch.FillRound(ctx, Sketch.R(3.3000002f, 8.5f, 10.4f, 7.8f), 2.1f, M9Art.White(1f));
	}

	private static Color4 W(float a)
	{
		return M9Art.White(a);
	}

	private void Ask(string what)
	{
		OnM9?.Invoke(what);
	}

	private SpriteVisual Picture(ContainerVisual into, float x, float y, Vector2 size, Action<ID2D1DeviceContext> draw)
	{
		SpriteVisual spriteVisual = Sk.Sprite(size, draw);
		Put(into, spriteVisual, x, y);
		return spriteVisual;
	}

	private ContainerVisual? BuildM9(IslandMode mode, Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		float num = (float)size.Width;
		float h = (float)size.Height;
		float num2 = (float)geometry.Notch.Height;
		switch (mode)
		{
		case IslandMode.Weather:
		case IslandMode.WeatherPeek:
		{
			Forecast weather = state.Weather;
			if ((object)weather != null)
			{
				WeatherWings(containerVisual, weather, num, h, mode == IslandMode.WeatherPeek);
				break;
			}
			goto default;
		}
		case IslandMode.WeatherOpen:
		{
			Forecast weather2 = state.Weather;
			if ((object)weather2 != null)
			{
				float u = PageU;
				float pageX = PageX;
				float pw = num - 2f * pageX;
				Picture(containerVisual, pageX, num2 + 7f * K, new Vector2(pw, 110f * u), delegate(ID2D1DeviceContext ctx)
				{
					ctx.Transform = Matrix3x2.CreateScale(u) * ctx.Transform;
					WeatherPanel(ctx, weather2, pw / u);
				});
				break;
			}
			goto default;
		}
		case IslandMode.TimerOpen:
			TimerPage(containerVisual, PageX, num2 + 2f * K, 270f, 120.86957f, PageU);
			break;
		case IslandMode.NotesOpen:
			NotesPage(containerVisual, PageX, num2 + 4f * K, num - 2f * PageX, 120f * K);
			break;
		case IslandMode.Headphones:
		case IslandMode.HeadphonesPeek:
		{
			HeadphonesInfo idleHeadphones = state.IdleHeadphones;
			if ((object)idleHeadphones != null)
			{
				HeadphonesWings(containerVisual, idleHeadphones, num, h, mode == IslandMode.HeadphonesPeek);
				break;
			}
			goto default;
		}
		case IslandMode.HeadphonesOpen:
		{
			HeadphonesInfo idleHeadphones2 = state.IdleHeadphones;
			if ((object)idleHeadphones2 != null)
			{
				HeadphonesPanel(containerVisual, idleHeadphones2, num, num2);
				break;
			}
			goto default;
		}
		case IslandMode.Device:
		{
			HeadphonesInfo headphonesInfo = state.Headphones ?? state.IdleHeadphones;
			if ((object)headphonesInfo != null)
			{
				HeadphonesToast(containerVisual, headphonesInfo, num, num2);
				break;
			}
			goto default;
		}
		case IslandMode.Big:
			BigIsland(containerVisual, num, (float)size.Height, num2);
			break;
		case IslandMode.Hud:
		{
			LevelHud hud = state.Hud;
			if ((object)hud != null && hud.Kind == LevelKind.Charging)
			{
				ChargingHud(containerVisual, hud, num, h);
				break;
			}
			goto default;
		}
		default:
			return null;
		}
		return containerVisual;
	}

	private void PageChrome(ContainerVisual l, IslandMode mode, float w)
	{
		if (!state.Paged)
		{
			return;
		}
		float num = (float)geometry.Notch.Height;
		if (mode != IslandMode.Player && !state.ScreenLocked)
		{
			SpriteVisual v = paint.Capsule(new Vector2(22f, 22f), Painter.White(0.12), 11f);
			SpriteVisual v2 = StyleArrows("arrow.up.left.and.arrow.down.right");
			Put(l, v, 34f, num / 2f - 11f, "right");
			Put(l, v2, 34f, num / 2f - 11f, "right");
			hits.Add(new Hit("style", new Melora.Island.Rect(w - 12f - 22f, num / 2f - 11f, 22.0, 22.0), delegate
			{
				OnToggleStyle?.Invoke();
			}));
		}
		IReadOnlyList<IslandPage> pages = state.Pages;
		if (pages.Count < 2)
		{
			return;
		}
		int at = state.PageIndex;
		float num2 = pages.Count * 5 + 6 + (pages.Count - 1) * 4;
		Picture(l, 20f, num / 2f - 2.5f, new Vector2(num2, 5f), delegate(ID2D1DeviceContext ctx)
		{
			float num3 = 0f;
			for (int i = 0; i < pages.Count; i++)
			{
				float num4 = ((i == at) ? 11 : 5);
				Sketch.FillRound(ctx, Sketch.R(num3, 0f, num4, 5f), 2.5f, W((i == at) ? 0.9f : 0.28f));
				num3 += num4 + 4f;
			}
		});
		hits.Add(new Hit("dots", new Melora.Island.Rect(14.0, 0.0, num2 + 12f, num), delegate
		{
			Ask("page.cycle");
		}));
	}

	private void WeatherWings(ContainerVisual l, Forecast f, float w, float h, bool grown)
	{
		ForecastHour forecastHour = f.Now(DateTimeOffset.Now);
		string sf = WeatherSymbol.Of(forecastHour?.Symbol ?? "");
		float num = (grown ? 14 : 12);
		float glyph = (grown ? 15 : 13);
		float text = (grown ? 14f : 12.5f);
		string temp = ((forecastHour != null) ? Temperature.Text(forecastHour.Temp) : "–");
		Vector2 size = Sk.Measure(temp, text, Weight.Semibold, FontDesign.Rounded);
		Picture(l, num, h / 2f - glyph, new Vector2(glyph * 2f, glyph * 2f), delegate(ID2D1DeviceContext ctx)
		{
			Sk.Glyph(ctx, sf, glyph, new Vector2(glyph * 0.8f, glyph), M9Art.WeatherColor(sf));
		});
		Picture(l, w - num - size.X, h / 2f - size.Y / 2f, size, delegate(ID2D1DeviceContext ctx)
		{
			Sk.Text(ctx, temp, text, Weight.Semibold, Vector2.Zero, W(1f), FontDesign.Rounded, tabular: true);
		});
	}

	private void WeatherPanel(ID2D1DeviceContext ctx, Forecast f, float width)
	{
		DateTimeOffset dateTimeOffset = DateTimeOffset.Now;
		ForecastHour forecastHour = f.Now(dateTimeOffset);
		string sf = WeatherSymbol.Of(forecastHour?.Symbol ?? "");
		string text = ((forecastHour != null) ? Temperature.Text(forecastHour.Temp) : "–");
		Vector2 vector = Sk.Measure(text, 22f, Weight.Semibold, FontDesign.Rounded);
		string text2 = f.Summary(dateTimeOffset, Hour24);
		Sk.Measure(text2, 12f, Weight.Medium);
		(double, double)? tuple = f.Range(dateTimeOffset);
		object obj;
		if (tuple.HasValue)
		{
			(double, double) valueOrDefault = tuple.GetValueOrDefault();
			obj = "↑" + Temperature.Text(valueOrDefault.Item1) + "  ↓" + Temperature.Text(valueOrDefault.Item2);
		}
		else
		{
			obj = "";
		}
		string place = f.Place;
		string text3 = (string?)obj + ((place != null && place.Length > 0) ? ("  · " + place) : "");
		Vector2 vector2 = Sk.Measure((text3.Length > 0) ? text3 : " ", 10.5f, Weight.Regular);
		float num = 26.18f;
		float num2 = num + 1f + vector2.Y;
		Sk.Glyph(ctx, sf, 35.100002f, new Vector2(17f, num2 / 2f), M9Art.WeatherColor(sf));
		float num3 = 44f;
		Sk.Text(ctx, text, 22f, Weight.Semibold, new Vector2(num3, 0f), W(1f), FontDesign.Rounded);
		float y = 21.34f - 11.64f;
		Sk.Text(ctx, text2, 12f, Weight.Medium, new Vector2(num3 + vector.X + 6f, y), W(0.85f));
		if (text3.Length > 0)
		{
			Sk.Text(ctx, text3.TrimStart(), 10.5f, Weight.Regular, new Vector2(num3, num + 1f), W(0.55f));
		}
		float num4 = num2 + 10f;
		float num5 = width / 6f;
		IReadOnlyList<ForecastHour> readOnlyList = f.Upcoming(6, dateTimeOffset);
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			ForecastHour forecastHour2 = readOnlyList[i];
			float num6 = num5 * (float)i + num5 / 2f;
			string text4 = Forecast.Hour(forecastHour2.Time, Hour24);
			Vector2 vector3 = Sk.Measure(text4, 9.5f, Weight.Medium);
			Sk.Text(ctx, text4, 9.5f, Weight.Medium, new Vector2(num6 - vector3.X / 2f, num4), W(0.55f));
			string sf2 = WeatherSymbol.Of(forecastHour2.Symbol);
			Sk.Glyph(ctx, sf2, 17.550001f, new Vector2(num6, num4 + vector3.Y + 4f + 8f), M9Art.WeatherColor(sf2));
			string text5 = Temperature.Text(forecastHour2.Temp);
			Vector2 vector4 = Sk.Measure(text5, 11f, Weight.Semibold, FontDesign.Rounded);
			Sk.Text(ctx, text5, 11f, Weight.Semibold, new Vector2(num6 - vector4.X / 2f, num4 + vector3.Y + 4f + 16f + 4f), W(1f), FontDesign.Rounded);
		}
		float num7 = 48.805004f;
		string text6 = Strings.Get("M9.Weather.Credit");
		Vector2 vector5 = Sk.Measure(text6, 8f, Weight.Regular);
		Sk.Text(ctx, text6, 8f, Weight.Regular, new Vector2(width - vector5.X, num4 + num7 + 10f), W(0.3f));
	}

	private void TimerPage(ContainerVisual l, float x0, float y0, float pw, float ph, float u = 1f)
	{
		if (state.AlarmOpen)
		{
			AlarmPage(l, x0, y0, pw, ph, u);
			return;
		}
		IslandTimer timer = state.Timer;
		int left = (int)Math.Ceiling(timer?.Remaining(DateTimeOffset.Now) ?? 300.0);
		bool running = timer?.Running ?? false;
		bool started = timer?.Started ?? false;
		bool finished = timer?.Finished ?? false;
		float lw = (float)TimerLayout.BandWidth(pw);
		float mid = ph / 2f;
		Melora.Island.Rect cross = TimerLayout.Reset;
		Melora.Island.Rect gear = TimerLayout.Gear(pw);
		Vector2 colon = Sk.Measure(":", 16f, Weight.Bold, FontDesign.Rounded);
		float colonW = colon.X + 2f;
		float num = 141f + 2f * colonW;
		float gx = (lw - num) / 2f;
		Color4 tint = ((started && !running) ? W(0.8f) : M9Art.Accent);
		Picture(l, x0 - 6f * u, y0, new Vector2(lw + 12f, ph) * u, delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateTranslation(6f, 0f) * Matrix3x2.CreateScale(u) * ctx.Transform;
			Sketch.FillRound(ctx, Sketch.R(0f, mid - 19f, lw, 38f), 19f, W(0.08f));
			if (finished)
			{
				ctx.PushLayer(new LayerParameters1
				{
					ContentBounds = new RawRectF(0f, 0f, lw, ph),
					Opacity = 0.12f,
					MaskTransform = Matrix3x2.Identity
				}, null);
			}
			float num6 = gx;
			for (int i = 0; i < 3; i++)
			{
				(string key, int seconds, int range, string suffix) tuple = Units[i];
				int item2 = tuple.seconds;
				int item3 = tuple.range;
				string item4 = tuple.suffix;
				int num7 = left / item2 % item3;
				for (int j = -2; j <= 2; j++)
				{
					int num8 = ((num7 + j) % item3 + item3) % item3;
					float num9 = Math.Abs(j);
					float num10 = MathF.Max(0.7f, 1f - num9 * 0.24f);
					float num11 = ((num9 < 0.5f) ? 1f : MathF.Max(0f, 0.4f - (num9 - 1f) * 0.28f));
					Color4 color = ((num9 < 0.5f) ? tint : W(1f));
					color = new Color4(color.R, color.G, color.B, color.A * num11);
					string text = num8.ToString("00");
					Vector2 vector = Sk.Measure(text, 21f * num10, Weight.Semibold, FontDesign.Rounded);
					Vector2 vector2 = Sk.Measure(item4, 10f * num10, Weight.Semibold, FontDesign.Rounded);
					float num12 = vector.X + 1f + vector2.X;
					float num13 = mid + (float)(j * 25) - vector.Y / 2f;
					Sk.Text(ctx, text, 21f * num10, Weight.Semibold, new Vector2(num6 + 23.5f - num12 / 2f, num13), color, FontDesign.Rounded, tabular: true);
					Sk.Text(ctx, item4, 10f * num10, Weight.Semibold, new Vector2(num6 + 23.5f - num12 / 2f + vector.X + 1f, num13 + 11f * num10 * 0.97f), color, FontDesign.Rounded);
				}
				num6 += 47f;
				if (i < 2)
				{
					Sk.Text(ctx, ":", 16f, Weight.Bold, new Vector2(num6 + 1f, mid - colon.Y / 2f - 1f), W(0.4f), FontDesign.Rounded);
					num6 += colonW;
				}
			}
			if (finished)
			{
				ctx.PopLayer();
			}
			if (finished)
			{
				string text2 = Strings.Get("Caption.TimesUp");
				Vector2 vector3 = Sk.Measure(text2, 20f, Weight.Semibold, FontDesign.Rounded);
				Sk.Text(ctx, text2, 20f, Weight.Semibold, new Vector2(lw / 2f - vector3.X / 2f, mid - vector3.Y / 2f), M9Art.Orange, FontDesign.Rounded);
			}
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(new Color4(0.22f, 0.22f, 0.22f));
			Vector2 point = new Vector2((float)(cross.X + cross.Width / 2.0), (float)(cross.Y + cross.Height / 2.0));
			Vector2 point2 = new Vector2((float)(gear.X + gear.Width / 2.0), (float)(gear.Y + gear.Height / 2.0));
			float num14 = 10f;
			if (started || finished)
			{
				ctx.FillEllipse(new Ellipse(in point, num14, num14), brush);
				Sk.Glyph(ctx, "xmark", 9f, point, W(1f));
			}
			ctx.FillEllipse(new Ellipse(in point2, num14, num14), brush);
			Sk.Glyph(ctx, "gearshape.fill", 9.5f, point2, W(0.75f));
		});
		float num2 = gx;
		for (int num3 = 0; num3 < 3; num3++)
		{
			string item = Units[num3].key;
			hits.Add(new Hit("timer.wheel." + item, At(num2, 0f, 47f, ph), delegate
			{
			}));
			num2 += 47f + colonW;
		}
		if (started || finished)
		{
			hits.Add(new Hit("timer.reset", On(TimerLayout.ResetHit), delegate
			{
				Ask("timer.reset");
			}));
		}
		hits.Add(new Hit("timer.gear", On(TimerLayout.GearHit(pw)), delegate
		{
			Ask("timer.gear");
		}));
		float num4 = pw - 40f;
		float num5 = (float)TimerLayout.ColumnTop(ph);
		Picture(l, x0 + num4 * u, y0 + num5 * u, new Vector2(40f, 116f) * u, delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateScale(u) * ctx.Transform;
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(W(0.12f));
			for (int i = 0; i < 2; i++)
			{
				Vector2 point = new Vector2(20f, 16 + i * 38);
				ctx.FillEllipse(new Ellipse(in point, 16f, 16f), brush);
				string text = Strings.Format("M9.Timer.Preset", (i == 0) ? 1 : 5);
				Vector2 vector = Sk.Measure(text, 11f, Weight.Bold);
				Sk.Text(ctx, text, 11f, Weight.Bold, point - vector / 2f, W(1f));
			}
			bool flag = started || (timer?.Duration ?? 300.0) >= 1.0;
			using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(new Color4(M9Art.Accent.R, M9Art.Accent.G, M9Art.Accent.B, flag ? 1f : 0.4f));
			ctx.FillEllipse(new Ellipse(new Vector2(20f, 96f), 20f, 20f), brush2);
			Sk.Glyph(ctx, running ? "pause.fill" : "play.fill", 15f, new Vector2(20.5f, 96f), W(1f));
		});
		hits.Add(new Hit("timer.1", On(TimerLayout.OneMinute(pw, ph)), delegate
		{
			Ask("timer.1");
		}));
		hits.Add(new Hit("timer.5", On(TimerLayout.FiveMinutes(pw, ph)), delegate
		{
			Ask("timer.5");
		}));
		hits.Add(new Hit("timer.play", On(TimerLayout.Play(pw, ph)), delegate
		{
			Ask("timer.play");
		}));
		Melora.Island.Rect At(float num6, float num7, float rw, float rh)
		{
			return new Melora.Island.Rect(x0 + num6 * u, y0 + num7 * u, rw * u, rh * u);
		}
		Melora.Island.Rect On(Melora.Island.Rect r)
		{
			return At((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height);
		}
	}

	private void AlarmPage(ContainerVisual l, float x0, float y0, float pw, float ph, float u)
	{
		AlarmLayout lay = new AlarmLayout(pw, ph);
		float top = (float)lay.Top;
		(string Family, int Number) picked = AlarmSounds.Parse(state.AlarmSound) ?? ("Alarm", 1);
		IReadOnlyList<string> here = state.AlarmSoundsHere;
		string[] families = new string[2] { "Alarm", "Ring" };
		float rowVol = (float)lay.VolumeRow;
		float num = (float)lay.Line.X;
		float num2 = (float)lay.Line.Width;
		alarmLine = (X: x0 + num * u, W: num2 * u);
		Picture(l, x0, y0, new Vector2(pw, ph) * u, delegate(ID2D1DeviceContext ctx)
		{
			ctx.Transform = Matrix3x2.CreateScale(u) * ctx.Transform;
			Sk.Glyph(ctx, "bell.fill", 11f, new Vector2(8f, top + 11f), W(0.9f));
			string text = Strings.Get("M9.Alarm.Title");
			Vector2 vector = Sk.Measure(text, 12f, Weight.Semibold);
			Sk.Text(ctx, text, 12f, Weight.Semibold, new Vector2(19f, top + 11f - vector.Y / 2f), W(0.9f));
			Melora.Island.Rect done = lay.Done;
			Vector2 point = new Vector2((float)(done.X + done.Width / 2.0), (float)(done.Y + done.Height / 2.0));
			using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(M9Art.Accent))
			{
				ctx.FillEllipse(new Ellipse(in point, (float)done.Width / 2f, (float)done.Height / 2f), brush);
			}
			Sk.Glyph(ctx, "checkmark", 9f, point, W(1f));
			int k;
			for (k = 0; k < 2; k++)
			{
				Capsule(ctx, lay.Family(k), Strings.Get("M9.Alarm.Family." + families[k]), picked.Family == families[k], here.Any((string s) => AlarmSounds.Parse(s)?.Family == families[k]));
			}
			for (int num5 = 1; num5 <= 10; num5++)
			{
				Capsule(ctx, lay.Number(num5), num5.ToString(CultureInfo.CurrentCulture), picked.Number == num5, here.Contains(AlarmSounds.Name(picked.Family, num5)));
			}
			float y1 = rowVol + 8f;
			Sk.Glyph(ctx, "speaker.fill", 9f, new Vector2(5f, y1), W(0.55f));
			Sk.Glyph(ctx, "speaker.wave.3.fill", 9f, new Vector2(pw - 6f, y1), W(0.55f));
		});
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(num2, 16f) * u;
		alarmU = u;
		alarmTrack = AlarmCapsule(Painter.White(0.2));
		alarmFill = AlarmCapsule(Painter.White(0.9));
		containerVisual.Children.InsertAtTop(alarmTrack.Value.V);
		containerVisual.Children.InsertAtTop(alarmFill.Value.V);
		Put(l, containerVisual, x0 + num * u, y0 + rowVol * u);
		SetAlarmLine(state.AlarmVolume);
		hits.Add(new Hit("alarm.done", On(lay.DoneHit), delegate
		{
			Ask("alarm.done");
		}));
		for (int num3 = 0; num3 < 2; num3++)
		{
			string family = families[num3];
			hits.Add(new Hit("alarm.family." + family, On(lay.Family(num3)), delegate
			{
				Ask("alarm.family." + family);
			}));
		}
		for (int num4 = 1; num4 <= 10; num4++)
		{
			string name = AlarmSounds.Name(picked.Family, num4);
			if (here.Contains(name))
			{
				hits.Add(new Hit("alarm.sound." + name, On(lay.Number(num4)), delegate
				{
					Ask("alarm.sound." + name);
				}));
			}
			else
			{
				hits.Add(new Hit("alarm.missing." + name, On(lay.Number(num4)), delegate
				{
				}));
			}
		}
		hits.Add(new Hit("alarm.volume", On(lay.LineHit)));
		void Capsule(ID2D1DeviceContext ctx, Melora.Island.Rect at, string label, bool on, bool there)
		{
			float num5 = (float)at.X;
			float num6 = (float)at.Y;
			float num7 = (float)at.Width;
			Sketch.FillRound(ctx, Sketch.R(num5, num6, num7, 24f), 12f, on ? M9Art.Accent : W(there ? 0.1f : 0.04f));
			Weight weight = (on ? Weight.Bold : Weight.Medium);
			Vector2 vector = Sk.Measure(label, 11f, weight);
			Sk.Text(ctx, label, 11f, weight, new Vector2(num5 + num7 / 2f - vector.X / 2f, num6 + 12f - vector.Y / 2f), on ? W(1f) : W(there ? 0.75f : 0.25f), FontDesign.Default, tabular: true);
		}
		Melora.Island.Rect On(Melora.Island.Rect r)
		{
			return new Melora.Island.Rect((double)x0 + r.X * (double)u, (double)y0 + r.Y * (double)u, r.Width * (double)u, r.Height * (double)u);
		}
	}

	public double AlarmVolumeAt(double bodyX)
	{
		return AlarmSounds.VolumeAt((alarmLine.W <= 0f) ? 0.0 : ((bodyX - (double)alarmLine.X) / (double)alarmLine.W));
	}

	public void DragAlarm(bool dragging, double level)
	{
		alarmDragging = dragging;
		SetAlarmLine(level);
	}

	private (SpriteVisual V, CompositionRoundedRectangleGeometry G) AlarmCapsule(Windows.UI.Color color)
	{
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Brush = c.CreateColorBrush(color);
		CompositionRoundedRectangleGeometry item = c.CreateRoundedRectangleGeometry();
		spriteVisual.Clip = c.CreateGeometricClip(item);
		return (V: spriteVisual, G: item);
	}

	private void SetAlarmLine(double level)
	{
		(SpriteVisual, CompositionRoundedRectangleGeometry)? tuple = alarmTrack;
		if (!tuple.HasValue)
		{
			return;
		}
		(SpriteVisual, CompositionRoundedRectangleGeometry) valueOrDefault = tuple.GetValueOrDefault();
		tuple = alarmFill;
		if (tuple.HasValue)
		{
			(SpriteVisual, CompositionRoundedRectangleGeometry) valueOrDefault2 = tuple.GetValueOrDefault();
			float num = (float)(alarmDragging ? 6 : 4) * alarmU;
			float y = 8f * alarmU - num / 2f;
			float item = MathF.Max(num, alarmLine.W * (float)Math.Clamp(level, 0.0, 1.0));
			((SpriteVisual, CompositionRoundedRectangleGeometry), float)[] array = new((SpriteVisual, CompositionRoundedRectangleGeometry), float)[2]
			{
				(valueOrDefault, alarmLine.W),
				(valueOrDefault2, item)
			};
			for (int i = 0; i < array.Length; i++)
			{
				var (tuple3, x) = array[i];
				tuple3.Item1.Size = new Vector2(x, num);
				tuple3.Item1.Offset = new Vector3(0f, y, 0f);
				tuple3.Item2.Size = tuple3.Item1.Size;
				tuple3.Item2.CornerRadius = new Vector2(num / 2f);
			}
		}
	}

	public (int seconds, int range)? TimerUnitAt(double x, double y)
	{
		return HitTest(x, y)?.Name switch
		{
			"timer.wheel.h" => (3600, 24), 
			"timer.wheel.m" => (60, 60), 
			"timer.wheel.s" => (1, 60), 
			_ => null, 
		};
	}

	private void NotesPage(ContainerVisual l, float x0, float y0, float pw, float ph)
	{
		string text = state.Notes;
		bool placeholder = text.Length == 0 && !Still;
		if (text.Length == 0 && Still)
		{
			text = Strings.Get("M9.Notes.Sample");
		}
		bool editing = state.NotesEditing;
		Picture(l, x0, y0, new Vector2(pw, ph), delegate(ID2D1DeviceContext ctx)
		{
			Sketch.FillRound(ctx, Sketch.R(0f, 0f, pw, ph), 12f, W(0.07f));
			using IDWriteTextFormat iDWriteTextFormat = Sk.Fonts.Format(12.5f);
			iDWriteTextFormat.WordWrapping = WordWrapping.Wrap;
			string text2 = (placeholder ? Strings.Get("M9.Notes.Placeholder") : text);
			using IDWriteTextLayout iDWriteTextLayout = Sk.Fonts.Layout(text2, iDWriteTextFormat, pw - 20f, ph - 16f);
			ctx.PushAxisAlignedClip(new RawRectF(0f, 0f, pw, ph - 6f), AntialiasMode.Aliased);
			float num = MathF.Max(0f, iDWriteTextLayout.Metrics.Height - (ph - 20f));
			using (ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(W(placeholder ? 0.35f : 1f)))
			{
				ctx.DrawTextLayout(new Vector2(10f, 10f - num), iDWriteTextLayout, defaultForegroundBrush);
			}
			if (editing)
			{
				iDWriteTextLayout.HitTestTextPosition((!placeholder) ? ((uint)text2.Length) : 0u, false, out var pointX, out var pointY, out var hitTestMetrics);
				using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(M9Art.Accent);
				ctx.FillRectangle(Sketch.R(10f + pointX, 10f - num + pointY, 1.5f, hitTestMetrics.Height), brush);
			}
			ctx.PopAxisAlignedClip();
		});
		hits.Add(new Hit("notes", new Melora.Island.Rect(x0, y0, pw, ph), delegate
		{
			Ask("notes.edit");
		}));
	}

	private void HeadphonesArt(ContainerVisual l, HeadphonesInfo hp, float cx, float cy, Vector2 box)
	{
		if (AppleProximity.ShowsAirPods(hp.Name))
		{
			SpriteVisual spriteVisual = AirPodsSheet.Picture(paint.Graphics, box, !Still);
			if ((object)spriteVisual != null)
			{
				Put(l, spriteVisual, cx - spriteVisual.Size.X / 2f, cy - spriteVisual.Size.Y / 2f);
				return;
			}
		}
		SpriteVisual spriteVisual2 = paint.Glyph("headphones", MathF.Min(box.X, box.Y) * 0.72f, Painter.White(1.0), MathF.Max(box.X, box.Y));
		Put(l, spriteVisual2, cx - spriteVisual2.Size.X / 2f, cy - spriteVisual2.Size.Y / 2f);
	}

	private void BatteryRing(ContainerVisual l, int? level, float cx, float cy, float d, float lineWidth, bool number = false, float numberSize = 9.5f)
	{
		float side = d + lineWidth + 2f;
		Picture(l, cx - side / 2f, cy - side / 2f, new Vector2(side, side), delegate(ID2D1DeviceContext ctx)
		{
			M9Art.Ring(ctx, new Vector2(side / 2f, side / 2f), d, lineWidth, (double)level.GetValueOrDefault() / 100.0, M9Art.BatteryColor(level));
			if (number)
			{
				string text = level?.ToString() ?? "–";
				Vector2 vector = Sk.Measure(text, numberSize, Weight.Semibold);
				Sk.Text(ctx, text, numberSize, Weight.Semibold, new Vector2(side / 2f - vector.X / 2f, side / 2f - vector.Y / 2f), W(1f), FontDesign.Default, tabular: true);
			}
		});
	}

	private void HeadphonesWings(ContainerVisual l, HeadphonesInfo hp, float w, float h, bool peek)
	{
		Vector2 box = (peek ? new Vector2(30f, 23f) : new Vector2(26f, 20f));
		HeadphonesArt(l, hp, 8f + box.X / 2f, h / 2f, box);
		float num = (peek ? 17 : 15);
		BatteryRing(l, hp.Battery, w - 10f - num / 2f, h / 2f, num - (peek ? 2.4f : 2.2f), peek ? 2.4f : 2.2f);
	}

	private void HeadphonesToast(ContainerVisual l, HeadphonesInfo hp, float w, float nh)
	{
		HeadphonesArt(l, hp, 26f, nh / 2f, new Vector2(32f, 25f));
		BatteryRing(l, hp.Battery, w - 13f - 9f, nh / 2f, 15.5f, 2.5f);
	}

	private void HeadphonesPanel(ContainerVisual l, HeadphonesInfo hp, float w, float nh)
	{
		float u = PageU;
		float pageX = PageX;
		float num = w - 2f * pageX;
		float num2 = nh + 6f * K;
		HeadphonesArt(l, hp, pageX + 24f * u, num2 + 19f * u, new Vector2(48f, 38f) * u);
		string text = Strings.Get(state.HeadphonesPlaying ? "M9.Headphones.PlayingHere" : "M9.Headphones.Connected");
		float x = pageX + 59f * u;
		float maxWidth = num - 91f * u;
		SpriteVisual spriteVisual = paint.Text(hp.Name, 12.5f * u, Weight.Semibold, Painter.White(1.0), maxWidth);
		SpriteVisual spriteVisual2 = paint.Text(text, 10.5f * u, Weight.Regular, Painter.White(0.55), maxWidth);
		float num3 = spriteVisual.Size.Y + 1f * u + spriteVisual2.Size.Y;
		Put(l, spriteVisual, x, num2 + 19f * u - num3 / 2f);
		Put(l, spriteVisual2, x, num2 + 19f * u - num3 / 2f + spriteVisual.Size.Y + 1f * u);
		BatteryRing(l, hp.Battery, pageX + num - 14f * u, num2 + 19f * u, 25.2f * u, 2.8f * u, number: true, 9.5f * u);
		num2 += 48f * u;
		if (hp.Left.HasValue || hp.Right.HasValue || hp.Case.HasValue)
		{
			(string, int?)[] array = new(string, int?)[3]
			{
				("M9.Headphones.Left", hp.Left),
				("M9.Headphones.Right", hp.Right),
				("M9.Headphones.Case", hp.Case)
			};
			float num4 = num / 3f;
			for (int i = 0; i < 3; i++)
			{
				(string, int?) tuple = array[i];
				string item = tuple.Item1;
				int? item2 = tuple.Item2;
				string label = Strings.Get(item);
				object obj;
				if (item2.HasValue)
				{
					int valueOrDefault = item2.GetValueOrDefault();
					obj = $"{valueOrDefault}%";
				}
				else
				{
					obj = "–";
				}
				string value = (string)obj;
				Vector2 ls = Sk.Measure(label, 9f * u, Weight.Regular);
				Vector2 vector = Sk.Measure(value, 11f * u, Weight.Semibold);
				float num5 = 21f * u + MathF.Max(ls.X, vector.X);
				float num6 = pageX + num4 * (float)i + num4 / 2f - num5 / 2f;
				ContainerVisual containerVisual = c.CreateContainerVisual();
				containerVisual.Opacity = ((!item2.HasValue) ? 0.4f : 1f);
				containerVisual.RelativeSizeAdjustment = Vector2.One;
				BatteryRing(containerVisual, item2, num6 + 7.5f * u, num2 + 11f * u, 12.8f * u, 2.2f * u);
				Picture(containerVisual, num6 + 21f * u, num2 + 11f * u - (ls.Y + vector.Y) / 2f, new Vector2(MathF.Max(ls.X, vector.X) + 1f, ls.Y + vector.Y), delegate(ID2D1DeviceContext ctx)
				{
					Sk.Text(ctx, label, 9f * u, Weight.Regular, Vector2.Zero, W(0.5f));
					Sk.Text(ctx, value, 11f * u, Weight.Semibold, new Vector2(0f, ls.Y), W(1f), FontDesign.Default, tabular: true);
				});
				l.Children.InsertAtTop(containerVisual);
			}
			num2 += 32f * u;
		}
		float num7 = num2 + 8f * u;
		float num8 = 8f * u;
		float num9 = 12.5f * u;
		float num10 = 8f * u;
		volumeX0 = pageX + num8 + num10;
		volumeW = num - num8 - num9 - 2f * num10;
		volumeU = 1.05f * u;
		float opacity = (state.HasVolume ? 1f : 0.35f);
		SpriteVisual spriteVisual3 = paint.Glyph("speaker.fill", 8f * u, Painter.White(0.7));
		spriteVisual3.Opacity = opacity;
		Put(l, spriteVisual3, pageX + num8 / 2f - spriteVisual3.Size.X / 2f, num7 - spriteVisual3.Size.Y / 2f);
		SpriteVisual spriteVisual4 = paint.Glyph("speaker.wave.3.fill", 8f * u, Painter.White(0.7));
		spriteVisual4.Opacity = opacity;
		Put(l, spriteVisual4, volumeX0 + volumeW + num10 + num9 / 2f - spriteVisual4.Size.X / 2f, num7 - spriteVisual4.Size.Y / 2f);
		float num11 = 14f * volumeU;
		ContainerVisual containerVisual2 = c.CreateContainerVisual();
		containerVisual2.Size = new Vector2(volumeW, num11);
		containerVisual2.Opacity = opacity;
		volumeTrack = LiveCapsule(Painter.White(0.25), 3f * volumeU);
		volumeFill = LiveCapsule(Painter.White(0.9), 3f * volumeU);
		containerVisual2.Children.InsertAtTop(volumeTrack);
		containerVisual2.Children.InsertAtTop(volumeFill);
		Put(l, containerVisual2, volumeX0, num7 - num11 / 2f);
		volumeBar = containerVisual2;
		SetVolumeLine(state.HasVolume ? state.OutputVolume : 0.0);
		VolumeHits(pageX, volumeX0 + volumeW + num10 + num9, num7, 16f * u, num11);
	}

	private void ChargingHud(ContainerVisual l, LevelHud hud, float w, float h)
	{
		double level = Math.Clamp(hud.Level, 0.0, 1.0);
		Picture(l, 12f, h / 2f - 8f, new Vector2(28f, 16f), delegate(ID2D1DeviceContext ctx)
		{
			float y = 2.25f;
			Sketch.StrokeRound(ctx, Sketch.R(0f, y, 22f, 11.5f), 3.2f, W(0.5f), 1.1f);
			Sketch.FillRound(ctx, Sketch.R(2.2f, 4.25f, MathF.Max(2f, 17.6f * (float)level), 7.5f), 1.6f, M9Art.LevelGreen);
			Sketch.FillRound(ctx, Sketch.R(23f, 5.75f, 1.8f, 4.5f), 0.8f, W(0.5f));
			Sk.Glyph(ctx, "bolt.fill", 8.6f, new Vector2(11.4f, 8.4f), new Color4(0f, 0f, 0f, 0.5f));
			Sk.Glyph(ctx, "bolt.fill", 8f, new Vector2(11f, 8f), W(1f));
		});
		string pct = $"{(int)Math.Round(level * 100.0)}%";
		Vector2 size = Sk.Measure(pct, 11.5f, Weight.Semibold);
		Picture(l, w - 12f - size.X, h / 2f - size.Y / 2f, size, delegate(ID2D1DeviceContext ctx)
		{
			Sk.Text(ctx, pct, 11.5f, Weight.Semibold, Vector2.Zero, M9Art.LevelGreen, FontDesign.Default, tabular: true);
		});
	}

	private void BigIsland(ContainerVisual l, float w, float h, float nh)
	{
		float num = 14f;
		(BigTab, string, string)[] array = new(BigTab, string, string)[2]
		{
			(BigTab.Need, "M9.Big.Need", "music.note.house"),
			(BigTab.Ley, "M9.Big.Ley", "tray")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(BigTab, string, string) tuple = array[i];
			BigTab tab = tuple.Item1;
			string item = tuple.Item2;
			string sf = tuple.Item3;
			bool selected = state.BigTab == tab;
			string title = Strings.Get(item);
			Vector2 ts = Sk.Measure(title, 11.5f, Weight.Semibold);
			float tw = 24f + ts.X + 8f;
			Picture(l, num, nh / 2f - 11f, new Vector2(tw, 22f), delegate(ID2D1DeviceContext ctx)
			{
				if (selected)
				{
					Sketch.FillRound(ctx, Sketch.R(0f, 0f, tw, 22f), 11f, W(0.16f));
				}
				Color4 color = W(selected ? 1f : 0.5f);
				Sk.Glyph(ctx, sf, 10f, new Vector2(14f, 11f), color);
				Sk.Text(ctx, title, 11.5f, Weight.Semibold, new Vector2(24f, 11f - ts.Y / 2f), color);
			});
			hits.Add(new Hit("tab." + item, new Melora.Island.Rect(num, nh / 2f - 11f, tw, 22.0), delegate
			{
				Ask((tab == BigTab.Need) ? "big.need" : "big.ley");
			}));
			num += tw + 4f;
		}
		float num2 = 14f;
		if (state.BigStyle)
		{
			SpriteVisual v = paint.Capsule(new Vector2(22f, 22f), Painter.White(0.12), 11f);
			SpriteVisual v2 = StyleArrows("arrow.down.right.and.arrow.up.left");
			Put(l, v, 36f, nh / 2f - 11f, "right");
			Put(l, v2, 36f, nh / 2f - 11f, "right");
			hits.Add(new Hit("style", new Melora.Island.Rect(w - 14f - 22f, nh / 2f - 11f, 22.0, 22.0), delegate
			{
				OnToggleStyle?.Invoke();
			}));
			num2 += 28f;
		}
		TrayCount(l, w, nh, num2);
		float num3 = nh + 6f;
		float bw = w - 36f;
		float bh = h - num3 - 14f;
		if (state.BigTab == BigTab.Need)
		{
			NeedTab(l, 18f, num3, bw, bh);
		}
		else
		{
			LeyTab(l, 18f, num3, bw, bh);
		}
	}

	private void NeedTab(ContainerVisual l, float x0, float y0, float bw, float bh)
	{
		MusicBlock(l, x0 - 9f, y0 + 4f, 245f);
		float num = x0 + 236f + 14f;
		Picture(l, num, y0 + 4f, new Vector2(1f, bh - 8f), delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(W(0.1f));
			ctx.FillRectangle(Sketch.R(0f, 0f, 0.5f, bh - 8f), brush);
		});
		num += 14.5f;
		TwoSidedCircle(l, num, y0 + bh / 2f - 52f, 104f);
		num += 118f;
		Picture(l, num, y0 + 4f, new Vector2(1f, bh - 8f), delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(W(0.1f));
			ctx.FillRectangle(Sketch.R(0f, 0f, 0.5f, bh - 8f), brush);
		});
		num += 14.5f;
		float ww = x0 + bw - 28f - 14f - num;
		Widget(l, num, y0, ww, bh);
		float num2 = x0 + bw - 28f;
		BigWidget[] widgets = Enum.GetValues<BigWidget>();
		Picture(l, num2, y0, new Vector2(28f, widgets.Length * 29), delegate(ID2D1DeviceContext ctx)
		{
			for (int i = 0; i < widgets.Length; i++)
			{
				bool flag = widgets[i] == state.Widget;
				if (flag)
				{
					Sketch.FillRound(ctx, Sketch.R(0f, i * 29, 28f, 26f), 8f, W(0.14f));
				}
				Sk.Glyph(ctx, BigWidgets.Symbol(widgets[i]), 12f, new Vector2(14f, i * 29 + 13), flag ? M9Art.Accent : W(0.5f));
			}
		});
		for (int num3 = 0; num3 < widgets.Length; num3++)
		{
			BigWidget wgt = widgets[num3];
			hits.Add(new Hit("widget." + BigWidgets.Key(wgt), new Melora.Island.Rect(num2, y0 + (float)(num3 * 29), 28.0, 26.0), delegate
			{
				Ask("widget." + BigWidgets.Key(wgt));
			}));
		}
	}

	private void MusicBlock(ContainerVisual l, float x0, float y0, float width)
	{
		Track track = this.track;
		if ((object)track != null && track.Video)
		{
			VideoBlock(l, x0, y0, width, track);
			return;
		}
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(72f, 72f);
		spriteVisual.Brush = paint.Cover(artwork, new Vector2(72f, 72f), Painter.Gray(0.2));
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		compositionRoundedRectangleGeometry.Size = new Vector2(72f, 72f);
		compositionRoundedRectangleGeometry.CornerRadius = new Vector2(14f, 14f);
		spriteVisual.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
		spriteVisual.Opacity = ((track == null) ? 0.4f : ((float)((!state.CoverLifted) ? 1 : 0)));
		Put(l, spriteVisual, x0, y0);
		if (track != null)
		{
			hits.Add(new Hit("bigcover", new Melora.Island.Rect(x0, y0, 72.0, 72.0)));
		}
		float num = x0 + 72f + 12f;
		float num2 = width - 72f - 12f;
		Painter painter = paint;
		string text = track?.Title;
		SpriteVisual spriteVisual2 = painter.Text((text != null && text.Length > 0) ? text : Strings.Get("Player.NotPlaying"), 13.5f, Weight.Semibold, Painter.White(1.0), num2 - (float)((track != null) ? 26 : 0));
		SpriteVisual v = paint.Text(track?.Artist ?? Strings.Get("Mini.PlaySomething"), 11.5f, Weight.Regular, Painter.White(0.55), num2);
		Put(l, spriteVisual2, num, y0);
		Put(l, v, num, y0 + spriteVisual2.Size.Y + 2f);
		if (track != null)
		{
			ContainerVisual v2 = Wave(playerBars);
			TintWave(playerBars);
			Put(l, v2, x0 + width - 17f, y0 + 3f);
			Animate(playerBars, track.Playing);
		}
		float num3 = y0 + 72f - 12f;
		float num4 = num + 11f;
		bool flag = track != null;
		(string, string, float, Action)[] array = new(string, string, float, Action)[3]
		{
			("previous", ((object)track != null && track.Video) ? "gobackward.15" : "backward.fill", 13f, delegate
			{
				OnPrevious?.Invoke();
			}),
			("playpause", ((object)track != null && track.Playing) ? "pause.fill" : "play.fill", 18f, delegate
			{
				OnPlayPause?.Invoke();
			}),
			("next", ((object)track != null && track.Video) ? "goforward.15" : "forward.fill", 13f, delegate
			{
				OnNext?.Invoke();
			})
		};
		for (int num5 = 0; num5 < array.Length; num5++)
		{
			(string, string, float, Action) tuple = array[num5];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			float item3 = tuple.Item3;
			Action item4 = tuple.Item4;
			float num6 = MathF.Max(item3 + 10f, 24f) + 6f;
			SpriteVisual spriteVisual3 = HoverSquare(num6);
			Put(l, spriteVisual3, num4 - num6 / 2f, num3 - num6 / 2f);
			SpriteVisual spriteVisual4 = paint.Glyph(item2, item3, Painter.White(1.0), item3 + 12f);
			Put(l, spriteVisual4, num4 - spriteVisual4.Size.X / 2f, num3 - spriteVisual4.Size.Y / 2f);
			if (flag)
			{
				hits.Add(new Hit(item, new Melora.Island.Rect(num4 - 15f, num3 - 12f, 30.0, 24.0), item4, null, spriteVisual3));
			}
			num4 += 44f;
		}
		BigScrub(l, x0, y0 + 72f + 16f, width, track);
	}

	private void VideoBlock(ContainerVisual l, float x0, float y0, float width, Track t)
	{
		float x1 = x0;
		float width2 = width;
		x0 += 9f;
		width -= 9f;
		SpriteVisual spriteVisual = c.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(108f, 61f);
		spriteVisual.Brush = paint.Cover(artwork, new Vector2(108f, 61f), Painter.Gray(0.2));
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		compositionRoundedRectangleGeometry.Size = spriteVisual.Size;
		compositionRoundedRectangleGeometry.CornerRadius = new Vector2(10f, 10f);
		spriteVisual.Clip = c.CreateGeometricClip(compositionRoundedRectangleGeometry);
		spriteVisual.Opacity = ((!state.CoverLifted) ? 1 : 0);
		Put(l, spriteVisual, x0, y0);
		Picture(l, x0, y0, new Vector2(108f, 61f), delegate(ID2D1DeviceContext ctx)
		{
			Sketch.StrokeRound(ctx, Sketch.R(0.25f, 0.25f, 107.5f, 60.5f), 10f, W(0.08f), 0.5f);
		});
		float num = 61f;
		string site = t.Site;
		if (site != null && site.Length > 0)
		{
			bool flag = site == "YouTube";
			SpriteVisual spriteVisual2 = paint.Glyph(flag ? "play.rectangle.fill" : "play.circle.fill", 9f, flag ? Windows.UI.Color.FromArgb(byte.MaxValue, byte.MaxValue, 51, 51) : Painter.White(0.7));
			SpriteVisual spriteVisual3 = paint.Text(site, 9.5f, Weight.Medium, Painter.White(0.7), 108f - spriteVisual2.Size.X - 3f);
			float num2 = spriteVisual2.Size.X + 3f + spriteVisual3.Size.X;
			float num3 = x0 + (108f - num2) / 2f;
			float num4 = y0 + 61f + 5f;
			Put(l, spriteVisual2, num3, num4 + (spriteVisual3.Size.Y - spriteVisual2.Size.Y) / 2f);
			Put(l, spriteVisual3, num3 + spriteVisual2.Size.X + 3f, num4);
			num += 5f + spriteVisual3.Size.Y;
		}
		float x2 = x0 + 108f + 10f;
		float num5 = width - 108f - 10f;
		float titleW = num5 - 6f - 16f;
		float titleH;
		using (IDWriteTextFormat iDWriteTextFormat = Sk.Fonts.Format(12.5f, Weight.Semibold))
		{
			iDWriteTextFormat.WordWrapping = WordWrapping.Wrap;
			using IDWriteTextLayout iDWriteTextLayout = Sk.Fonts.Layout(t.Title, iDWriteTextFormat, titleW, 32.5f);
			titleH = MathF.Max(1f, MathF.Ceiling(MathF.Min(iDWriteTextLayout.Metrics.Height, 32.5f)));
		}
		string titleText = t.Title;
		Picture(l, x2, y0, new Vector2(titleW, titleH), delegate(ID2D1DeviceContext ctx)
		{
			using IDWriteTextFormat iDWriteTextFormat2 = Sk.Fonts.Format(12.5f, Weight.Semibold);
			iDWriteTextFormat2.WordWrapping = WordWrapping.Wrap;
			using IDWriteInlineObject trimmingSign = Sk.DWrite.CreateEllipsisTrimmingSign(iDWriteTextFormat2);
			iDWriteTextFormat2.SetTrimming(new Trimming
			{
				Granularity = TrimmingGranularity.Character
			}, trimmingSign);
			using IDWriteTextLayout textLayout = Sk.Fonts.Layout(titleText, iDWriteTextFormat2, titleW, titleH);
			using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(W(1f));
			ctx.DrawTextLayout(Vector2.Zero, textLayout, defaultForegroundBrush);
		});
		ContainerVisual v = Wave(playerBars);
		TintWave(playerBars);
		Put(l, v, x0 + width - 18f, y0 + 3f - 1.5f);
		Animate(playerBars, t.Playing);
		SpriteVisual spriteVisual4 = paint.Text(t.Artist, 11f, Weight.Regular, Painter.White(0.55), num5);
		Put(l, spriteVisual4, x2, y0 + titleH + 3f);
		float num6 = y0 + MathF.Max(num, titleH + 3f + spriteVisual4.Size.Y);
		bool controls = t.Controls;
		float num7 = num6 + 7f + 12f;
		float num8 = 130f;
		float num9 = x0 + width / 2f - num8 / 2f;
		(string, string, float, Action)[] array = new(string, string, float, Action)[3]
		{
			("previous", "gobackward.15", 15f, delegate
			{
				OnPrevious?.Invoke();
			}),
			("playpause", t.Playing ? "pause.fill" : "play.fill", 18f, delegate
			{
				OnPlayPause?.Invoke();
			}),
			("next", "goforward.15", 15f, delegate
			{
				OnNext?.Invoke();
			})
		};
		for (int num10 = 0; num10 < array.Length; num10++)
		{
			(string, string, float, Action) tuple = array[num10];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			float item3 = tuple.Item3;
			Action item4 = tuple.Item4;
			float num11 = item3 + 10f;
			float num12 = MathF.Max(num11, 24f) + 6f;
			SpriteVisual spriteVisual5 = HoverSquare(num12);
			Put(l, spriteVisual5, num9 + num11 / 2f - num12 / 2f, num7 - num12 / 2f);
			SpriteVisual spriteVisual6 = paint.Glyph(item2, item3, Painter.White(controls ? 1.0 : 0.35), num11);
			Put(l, spriteVisual6, num9 + num11 / 2f - spriteVisual6.Size.X / 2f, num7 - spriteVisual6.Size.Y / 2f);
			if (controls)
			{
				hits.Add(new Hit(item, new Melora.Island.Rect(num9, num7 - 12f, num11, 24.0), item4, null, spriteVisual5));
			}
			num9 += num11 + 26f;
		}
		if (t.Duration > 0.0)
		{
			BigScrub(l, x1, num7 + 12f + 5f, width2, t);
		}
	}

	private void BigScrub(ContainerVisual l, float x0, float py, float width, Track? t)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.RelativeSizeAdjustment = Vector2.One;
		l.Children.InsertAtTop(containerVisual);
		bigScrub = (containerVisual, x0, py, width, t, null);
		UpdateBigScrub();
		if (t != null && t.Duration > 0.0 && t.Controls)
		{
			var (num, val) = BigScrubLine(Math.Max(t.Duration, 1.0), width);
			hits.Add(new Hit("scrub", new Melora.Island.Rect(x0 + num, py + 6f - 7.3499994f, Math.Max(1f, val), 14.69999885559082)));
		}
	}

	private static (float LeftW, float LineW) BigScrubLine(double duration, float width)
	{
		float num = (float)Formats.TimeWidth(duration, 22.0) * 1.05f + 4.2f;
		float num2 = 10f + (float)Formats.TimeWidth(duration, 24.0) * 1.05f + 4.2f;
		return (LeftW: num, LineW: width - num - num2);
	}

	private void UpdateBigScrub(double? scrub = null)
	{
		(ContainerVisual, float, float, float, Track, SpriteVisual)? tuple = bigScrub;
		if (tuple.HasValue)
		{
			(ContainerVisual, float, float, float, Track, SpriteVisual) valueOrDefault = tuple.GetValueOrDefault();
			SpriteVisual item = valueOrDefault.Item6;
			if ((object)item != null)
			{
				valueOrDefault.Item1.Children.Remove(item);
				item.Dispose();
			}
			SpriteVisual item2 = DrawBigScrub(valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3, valueOrDefault.Item4, valueOrDefault.Item5, scrub);
			(ContainerVisual, float, float, float, Track, SpriteVisual) value = valueOrDefault;
			value.Item6 = item2;
			bigScrub = value;
			MoveBigLine(valueOrDefault.Item1, valueOrDefault.Item2, valueOrDefault.Item3, valueOrDefault.Item4, valueOrDefault.Item5, scrub);
		}
	}

	private void MoveBigLine(ContainerVisual into, float x0, float py, float width, Track? t, double? scrub)
	{
		double num = Math.Max(t?.Duration ?? 0.0, 1.0);
		double num2 = Math.Min(PositionAt(now()), num);
		double num3;
		if (scrub.HasValue)
		{
			double valueOrDefault = scrub.GetValueOrDefault();
			num3 = valueOrDefault * num;
		}
		else
		{
			num3 = num2;
		}
		double num4 = num3;
		(float, float) tuple = BigScrubLine(num, width);
		float item = tuple.Item1;
		float lineW = tuple.Item2;
		float num5 = ((t != null) ? 1f : 0.3f);
		float thick = ((!scrub.HasValue) ? 3.2f : 5f) * 1.05f;
		(ContainerVisual, ShapeVisual, ShapeVisual, CompositionRoundedRectangleGeometry, float)? tuple2 = bigLine;
		(ContainerVisual, ShapeVisual, ShapeVisual, CompositionRoundedRectangleGeometry, float) value;
		if (tuple2.HasValue)
		{
			value = tuple2.GetValueOrDefault();
			if ((object)value.Item1 == into && value.Item5 == thick)
			{
				goto IL_0261;
			}
		}
		tuple2 = bigLine;
		if (tuple2.HasValue)
		{
			(ContainerVisual, ShapeVisual, ShapeVisual, CompositionRoundedRectangleGeometry, float) valueOrDefault2 = tuple2.GetValueOrDefault();
			if ((object)valueOrDefault2.Item1 == into)
			{
				into.Children.Remove(valueOrDefault2.Item2);
				into.Children.Remove(valueOrDefault2.Item3);
			}
		}
		Windows.UI.Color color = artwork?.Tint ?? Artwork.NoTint;
		ShapeVisual item2 = ShapeCapsule(Windows.UI.Color.FromArgb((byte)Math.Round(63.75 * (double)num5), byte.MaxValue, byte.MaxValue, byte.MaxValue), lineW, thick).Visual;
		var (shapeVisual, item3) = ShapeCapsule(Windows.UI.Color.FromArgb((byte)Math.Round((float)(int)color.A * num5), color.R, color.G, color.B), lineW, thick);
		Put(into, item2, x0 + item - 1f, py + 6f - thick / 2f - 1f);
		Put(into, shapeVisual, x0 + item - 1f, py + 6f - thick / 2f - 1f);
		value = (into, item2, shapeVisual, item3, thick);
		bigLine = value;
		goto IL_0261;
		IL_0261:
		value.Item4.StopAnimation("Size");
		value.Item4.Size = new Vector2(Width(num4 / num), thick);
		if (!scrub.HasValue && (object)t != null && t.Playing && num > 1.0 && !Still)
		{
			Vector2KeyFrameAnimation vector2KeyFrameAnimation = c.CreateVector2KeyFrameAnimation();
			vector2KeyFrameAnimation.InsertKeyFrame(0f, new Vector2(Width(num4 / num), thick));
			vector2KeyFrameAnimation.InsertKeyFrame(1f, new Vector2(Width(1.0), thick), c.CreateLinearEasingFunction());
			vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(Math.Max(0.1, num - num4));
			value.Item4.StartAnimation("Size", vector2KeyFrameAnimation);
		}
		float Width(double fraction)
		{
			return MathF.Max(thick, lineW * (float)fraction);
		}
	}

	private (ShapeVisual Visual, CompositionRoundedRectangleGeometry Shape) ShapeCapsule(Windows.UI.Color color, float width, float thick)
	{
		CompositionRoundedRectangleGeometry compositionRoundedRectangleGeometry = c.CreateRoundedRectangleGeometry();
		compositionRoundedRectangleGeometry.Offset = new Vector2(1f, 1f);
		compositionRoundedRectangleGeometry.Size = new Vector2(width, thick);
		compositionRoundedRectangleGeometry.CornerRadius = new Vector2(thick / 2f, thick / 2f);
		CompositionSpriteShape compositionSpriteShape = c.CreateSpriteShape(compositionRoundedRectangleGeometry);
		compositionSpriteShape.FillBrush = c.CreateColorBrush(color);
		ShapeVisual shapeVisual = c.CreateShapeVisual();
		shapeVisual.Size = new Vector2(width + 2f, thick + 2f);
		shapeVisual.Shapes.Add(compositionSpriteShape);
		return (Visual: shapeVisual, Shape: compositionRoundedRectangleGeometry);
	}

	private SpriteVisual DrawBigScrub(ContainerVisual l, float x0, float py, float width, Track? t, double? scrub)
	{
		double duration = Math.Max(t?.Duration ?? 0.0, 1.0);
		double num = Math.Min(PositionAt(now()), duration);
		double num2;
		if (scrub.HasValue)
		{
			double valueOrDefault = scrub.GetValueOrDefault();
			num2 = valueOrDefault * duration;
		}
		else
		{
			num2 = num;
		}
		double at = num2;
		float num3 = ((t != null) ? 1f : 0.3f);
		Weight weight = Weight.Semibold;
		Color4 times = W(((!scrub.HasValue) ? 0.85f : 1f) * num3);
		return Picture(l, x0, py, new Vector2(width, 12f), delegate(ID2D1DeviceContext ctx)
		{
			string text = Formats.Time(at);
			string text2 = Formats.Time(duration);
			Vector2 vector = Sk.Measure(text, 8.4f, weight);
			Sk.Text(ctx, text, 8.4f, weight, new Vector2(0f, 6f - vector.Y / 2f), times, FontDesign.Default, tabular: true);
			Vector2 vector2 = Sk.Measure(text2, 8.4f, weight);
			Sk.Text(ctx, text2, 8.4f, weight, new Vector2(width - 10f - vector2.X, 6f - vector2.Y / 2f), times, FontDesign.Default, tabular: true);
		});
	}

	private static string WeatherNote(WeatherStatus? status)
	{
		return status switch
		{
			null => Strings.Get("M9.Weather.Off"), 
			WeatherStatus.NoLocation => Strings.Get("M9.Weather.NoLocation"), 
			WeatherStatus.Failed => Strings.Get("M9.Weather.Failed"), 
			_ => Strings.Get("M9.Weather.Finding"), 
		};
	}

	private void Widget(ContainerVisual l, float x0, float y0, float ww, float wh)
	{
		switch (state.Widget)
		{
		case BigWidget.Calendar:
			CalendarWidget(l, x0, y0, ww, wh);
			break;
		case BigWidget.Weather:
		{
			Forecast f = state.Weather;
			if ((object)f != null)
			{
				Picture(l, x0, y0, new Vector2(ww, wh), delegate(ID2D1DeviceContext ctx)
				{
					WeatherPanel(ctx, f, ww);
				});
				break;
			}
			Picture(l, x0, y0, new Vector2(ww, wh), delegate(ID2D1DeviceContext ctx)
			{
				Vector2 vector = Sk.Text(ctx, Strings.Get("M9.Weather.Title"), 17f, Weight.Bold, Vector2.Zero, W(1f));
				using IDWriteTextFormat iDWriteTextFormat = Sk.Fonts.Format(11.5f);
				iDWriteTextFormat.WordWrapping = WordWrapping.Wrap;
				using IDWriteTextLayout textLayout = Sk.Fonts.Layout(WeatherNote(state.WeatherState), iDWriteTextFormat, ww, wh);
				using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(W(0.6f));
				ctx.DrawTextLayout(new Vector2(0f, vector.Y + 6f), textLayout, defaultForegroundBrush);
			});
			break;
		}
		case BigWidget.Notes:
			NotesPage(l, x0, y0, ww, wh);
			break;
		case BigWidget.Timer:
			TimerPage(l, x0, y0 + (wh - 120f) / 2f, ww, 120f);
			break;
		case BigWidget.Tasks:
			TasksWidget(l, x0, y0, ww, wh);
			break;
		}
	}

	private void CalendarWidget(ContainerVisual l, float x0, float y0, float ww, float wh)
	{
		DateTime day = state.CalendarDay;
		DateTime todayDate = state.FixedToday ?? DateTime.Today;
		bool today = day.Date == todayDate;
		CultureInfo en = CultureInfo.GetCultureInfo("en-US");
		Picture(l, x0, y0, new Vector2(ww, wh), delegate(ID2D1DeviceContext ctx)
		{
			Vector2 vector = Sk.Text(ctx, day.ToString("MMM", en), 17f, Weight.Bold, Vector2.Zero, W(1f));
			if (!today)
			{
				string text = Strings.Get("M9.Calendar.Today");
				Vector2 vector2 = Sk.Measure(text, 10.5f, Weight.Semibold);
				Sk.Text(ctx, text, 10.5f, Weight.Semibold, new Vector2(ww - vector2.X, vector.Y * 0.78f - vector2.Y * 0.78f), M9Art.Accent);
			}
			float num3 = vector.Y + 8f;
			float num4 = ww / 2f;
			ctx.PushAxisAlignedClip(new RawRectF(0f, num3, ww, num3 + 34f), AntialiasMode.Aliased);
			for (int i = -4; i <= 4; i++)
			{
				DateTime dateTime = day.AddDays(i);
				float num5 = Math.Abs(i);
				float num6 = MathF.Max(0.78f, 1.18f - num5 * 0.16f);
				float num7 = MathF.Max(0f, 1f - num5 * 0.27f);
				float num8 = num4 + (float)(i * 31);
				string text2 = dateTime.ToString("ddd", en).Substring(0, 1);
				string text3 = dateTime.Day.ToString();
				Vector2 vector3 = Sk.Measure(text2, 9f * num6, Weight.Semibold);
				Vector2 vector4 = Sk.Measure(text3, 13f * num6, (i == 0) ? Weight.Bold : Weight.Medium);
				float num9 = vector3.Y + 1f + vector4.Y;
				float num10 = num3 + 17f - num9 / 2f;
				Sk.Text(ctx, text2, 9f * num6, Weight.Semibold, new Vector2(num8 - vector3.X / 2f, num10), W(0.4f * num7));
				Color4 color = ((dateTime.Date == todayDate && i != 0) ? M9Art.Accent : W(1f));
				Sk.Text(ctx, text3, 13f * num6, (i == 0) ? Weight.Bold : Weight.Medium, new Vector2(num8 - vector4.X / 2f, num10 + vector3.Y + 1f), new Color4(color.R, color.G, color.B, color.A * num7));
			}
			ctx.PopAxisAlignedClip();
			float num11 = num3 + 34f + 8f;
			switch (state.CalendarAccess)
			{
			case CalendarAccess.Unknown:
				Sk.Text(ctx, Strings.Get("M9.Calendar.Show"), 11.5f, Weight.Semibold, new Vector2(0f, num11), M9Art.Accent);
				break;
			case CalendarAccess.Denied:
			{
				using IDWriteTextFormat iDWriteTextFormat = Sk.Fonts.Format(10.5f);
				iDWriteTextFormat.WordWrapping = WordWrapping.Wrap;
				using IDWriteTextLayout textLayout = Sk.Fonts.Layout(Strings.Get("M9.Calendar.Denied"), iDWriteTextFormat, ww, wh - num11);
				using ID2D1SolidColorBrush defaultForegroundBrush = ctx.CreateSolidColorBrush(W(0.5f));
				ctx.DrawTextLayout(new Vector2(0f, num11), textLayout, defaultForegroundBrush);
				break;
			}
			default:
			{
				IReadOnlyList<CalendarEvent> calendarEvents = state.CalendarEvents;
				if (calendarEvents.Count == 0)
				{
					string text4 = Strings.Get(today ? "M9.Calendar.NothingToday" : "M9.Calendar.NothingPlanned");
					Vector2 vector5 = Sk.Measure(text4, 11.5f, Weight.Regular);
					float num12 = 20f + vector5.X;
					float num13 = num11 + (wh - num11) / 2f;
					Sk.Glyph(ctx, "calendar.badge.checkmark", 12f, new Vector2(ww / 2f - num12 / 2f + 7f, num13), W(0.45f));
					Sk.Text(ctx, text4, 11.5f, Weight.Regular, new Vector2(ww / 2f - num12 / 2f + 20f, num13 - vector5.Y / 2f), W(0.45f));
				}
				else
				{
					float num14 = num11;
					foreach (CalendarEvent item in calendarEvents.Take(3))
					{
						Sketch.FillRound(ctx, Sketch.R(0f, num14, 3f, 24f), 1.5f, Sketch.Hex(item.Color));
						Sk.Text(ctx, item.Title, 11.5f, Weight.Medium, new Vector2(9f, num14 - 1f), W(1f));
						string text5 = (item.AllDay ? Strings.Get("M9.Calendar.AllDay") : Forecast.Clock(item.Start, Hour24));
						Sk.Text(ctx, text5, 10f, Weight.Regular, new Vector2(9f, num14 + 12f), W(0.5f));
						num14 += 29f;
					}
					if (calendarEvents.Count > 3)
					{
						Sk.Text(ctx, Strings.Format("M9.Calendar.More", calendarEvents.Count - 3), 10f, Weight.Regular, new Vector2(0f, num14), W(0.45f));
					}
				}
				break;
			}
			}
		});
		if (!today)
		{
			hits.Add(new Hit("calendar.today", new Melora.Island.Rect(x0 + ww - 40f, y0, 40.0, 20.0), delegate
			{
				Ask("calendar.today");
			}));
		}
		float num = y0 + 20f + 8f;
		for (int num2 = -4; num2 <= 4; num2++)
		{
			int offset = num2;
			if (num2 != 0)
			{
				hits.Add(new Hit("calendar.day" + num2, new Melora.Island.Rect(x0 + ww / 2f + (float)(num2 * 31) - 15.5f, num, 31.0, 34.0), delegate
				{
					Ask("calendar.day." + offset);
				}));
			}
		}
		if (state.CalendarAccess != CalendarAccess.Granted)
		{
			hits.Add(new Hit("calendar.show", new Melora.Island.Rect(x0, num + 34f + 6f, ww, 20.0), delegate
			{
				Ask("calendar.show");
			}));
		}
	}

	private void Slide(Visual v, bool incoming)
	{
		if (state.PageSlide && !Still)
		{
			float num = (state.PageOnward ? 1 : (-1)) * (incoming ? 40 : (-40));
			Spring ease = Melora.Island.Island.Ease;
			double num2 = Math.Min(ease.SettleTime(1.0, 0.0), 0.8);
			int num3 = Math.Clamp((int)(num2 * 60.0), 2, 60);
			Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
			for (int i = 0; i <= num3; i++)
			{
				float num4 = (float)ease.At(num2 * (double)i / (double)num3, 1.0, 0.0).Offset;
				vector3KeyFrameAnimation.InsertKeyFrame((float)i / (float)num3, incoming ? new Vector3(num * num4, 0f, 0f) : new Vector3(num * (1f - num4), 0f, 0f), c.CreateLinearEasingFunction());
			}
			vector3KeyFrameAnimation.Duration = TimeSpan.FromSeconds(num2);
			v.StartAnimation("Offset", vector3KeyFrameAnimation);
		}
	}

	private ContainerVisual BuildNotice(Melora.Island.Size size)
	{
		ContainerVisual containerVisual = c.CreateContainerVisual();
		TrialNoticeKind trialNotice = state.TrialNotice;
		if (trialNotice == TrialNoticeKind.None)
		{
			return containerVisual;
		}
		bool flag = trialNotice == TrialNoticeKind.Over;
		float k = K;
		float num = (float)size.Width;
		float num2 = (float)size.Height;
		float num3 = 20f * k;
		float num4 = 14f * k;
		float num5 = 20f * k;
		float num6 = 22f * k;
		float num7 = num - 12f * k - num6;
		float num8 = num4 + num5 / 2f - num6 / 2f;
		SpriteVisual v = paint.Capsule(new Vector2(num6, num6), Painter.White(0.12));
		SpriteVisual spriteVisual = paint.Capsule(new Vector2(num6, num6), Painter.White(0.12));
		spriteVisual.Opacity = 0f;
		SpriteVisual v2 = paint.Glyph("xmark", 9.5f * k, Painter.White(0.75), num6);
		Put(containerVisual, v, num7, num8);
		Put(containerVisual, spriteVisual, num7, num8);
		Put(containerVisual, v2, num7, num8);
		hits.Add(new Hit("trial.close", new Melora.Island.Rect(num7 - 5f * k, num8 - 5f * k, num6 + 10f * k, num6 + 10f * k), delegate
		{
			Ask("trial.close");
		}, null, spriteVisual));
		SpriteVisual spriteVisual2 = paint.Text(Strings.Get(flag ? "Notice.Over.Title" : "Notice.LastDay.Title"), 13.5f * k, Weight.Bold, Painter.White(1.0), num7 - 8f * k - num3);
		Put(containerVisual, spriteVisual2, num3, num4 + (num5 - spriteVisual2.Size.Y) / 2f);
		SpriteVisual v3 = paint.Text(Strings.Get(flag ? "Notice.Over.Body" : "Notice.LastDay.Body"), 11.5f * k, Weight.Medium, Painter.White(0.6), num - 2f * num3);
		Put(containerVisual, v3, num3, num4 + num5 + 3f * k);
		float y = num2 - 14f * k - 28f * k;
		float num9 = Pill(containerVisual, "trial.buy", Strings.Get("Notice.Buy"), primary: true, num - num3, y);
		if (flag)
		{
			Pill(containerVisual, "trial.code", Strings.Get("Notice.EnterCode"), primary: false, num9 - 8f * k, y);
		}
		return containerVisual;
	}

	private float Pill(ContainerVisual l, string name, string label, bool primary, float right, float y)
	{
		float k = K;
		float num = 28f * k;
		SpriteVisual spriteVisual = paint.Text(label, 12f * k, Weight.Semibold, primary ? Painter.Gray(0.08) : Painter.White(1.0));
		float num2 = MathF.Ceiling(spriteVisual.Size.X + 28f * k);
		float num3 = right - num2;
		SpriteVisual v = paint.Capsule(new Vector2(num2, num), primary ? Painter.White(0.95) : Painter.White(0.16));
		SpriteVisual spriteVisual2 = paint.Capsule(new Vector2(num2, num), primary ? Painter.Gray(0.0, 0.1) : Painter.White(0.1));
		spriteVisual2.Opacity = 0f;
		Put(l, v, num3, y);
		Put(l, spriteVisual2, num3, y);
		Put(l, spriteVisual, num3 + (num2 - spriteVisual.Size.X) / 2f, y + (num - spriteVisual.Size.Y) / 2f);
		hits.Add(new Hit(name, new Melora.Island.Rect(num3 - 3f * k, y - 4f * k, num2 + 6f * k, num + 8f * k), delegate
		{
			Ask(name);
		}, null, spriteVisual2));
		return num3;
	}

	private void TasksWidget(ContainerVisual l, float x0, float y0, float ww, float wh)
	{
		IReadOnlyList<IslandTaskItem> tasks = state.Tasks;
		bool editing = state.NotesEditing && state.Widget == BigWidget.Tasks;
		Picture(l, x0, y0, new Vector2(ww, wh), delegate(ID2D1DeviceContext ctx)
		{
			Sketch.FillRound(ctx, Sketch.R(0f, 0f, ww, 26f), 8f, W(0.08f));
			Sk.Glyph(ctx, "plus.circle", 12f, new Vector2(15f, 13f), W(0.5f));
			string text = ((editing && TaskDraft.Length > 0) ? TaskDraft : Strings.Get("M9.Tasks.New"));
			Vector2 vector = Sk.Text(ctx, text, 12f, Weight.Regular, new Vector2(28f, 5.7999997f), W((editing && TaskDraft.Length > 0) ? 1f : 0.4f));
			if (editing)
			{
				using ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(M9Art.Accent);
				ctx.FillRectangle(Sketch.R(28f + ((TaskDraft.Length > 0) ? vector.X : 0f), 6f, 1.5f, 14f), brush);
			}
			if (tasks.Count == 0)
			{
				string text2 = Strings.Get("M9.Tasks.Nothing");
				Vector2 vector2 = Sk.Measure(text2, 11.5f, Weight.Regular);
				Sk.Text(ctx, text2, 11.5f, Weight.Regular, new Vector2(ww / 2f - vector2.X / 2f, 26f + (wh - 26f) / 2f - vector2.Y / 2f), W(0.4f));
			}
		});
		hits.Add(new Hit("task.new", new Melora.Island.Rect(x0, y0, ww, 26.0), delegate
		{
			Ask("task.new");
		}));
		taskRows.Clear();
		taskRowsBuild = hits;
		if (tasks.Count == 0)
		{
			return;
		}
		ContainerVisual containerVisual = c.CreateContainerVisual();
		containerVisual.Size = new Vector2(ww, MathF.Max(0f, MathF.Min(wh - 32f, 96f)));
		containerVisual.Clip = c.CreateInsetClip();
		Put(l, containerVisual, x0, y0 + 32f);
		int count = state.TickedTasks.Count;
		int num = 0;
		foreach (IslandTaskItem item in tasks.Take(4 + count))
		{
			bool done = item.Ticked.HasValue;
			string title = item.Title;
			SpriteVisual spriteVisual = Sk.Sprite(new Vector2(ww, 22f), delegate(ID2D1DeviceContext ctx)
			{
				Sk.Glyph(ctx, done ? "checkmark.circle.fill" : "circle", 13f, new Vector2(15f, 11f), done ? M9Art.Accent : W(0.5f));
				Vector2 vector = Sk.Text(ctx, title, 12f, Weight.Regular, new Vector2(29f, 3.7999997f), W(done ? 0.4f : 0.9f));
				if (done)
				{
					using (ID2D1SolidColorBrush brush = ctx.CreateSolidColorBrush(W(0.4f)))
					{
						ctx.FillRectangle(Sketch.R(29f, 11f, vector.X, 1f), brush);
					}
				}
			});
			float num2 = (float)num * 24f;
			spriteVisual.Offset = new Vector3(0f, num2, 0f);
			containerVisual.Children.InsertAtTop(spriteVisual);
			taskRows.Add(new TaskRowShown(item.Id, spriteVisual, num2));
			if (num < 4)
			{
				string id = item.Id;
				hits.Add(new Hit("task." + id, new Melora.Island.Rect(x0, y0 + 32f + num2, ww, 22.0), delegate
				{
					Ask("task.tick." + id);
				}));
			}
			num++;
		}
	}

	public bool TasksLeave(IReadOnlyCollection<string> ids, Action then)
	{
		if (Still || taskRowsBuild != hits || !taskRows.Any((TaskRowShown r) => !r.Going && ids.Contains(r.Id)))
		{
			return false;
		}
		CubicBezierEasingFunction easingFunction = c.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f));
		CompositionScopedBatch compositionScopedBatch = c.CreateScopedBatch(CompositionBatchTypes.Animation);
		int num = 0;
		foreach (TaskRowShown taskRow in taskRows)
		{
			if (!taskRow.Going)
			{
				if (ids.Contains(taskRow.Id))
				{
					taskRow.Going = true;
					num++;
					ScalarKeyFrameAnimation scalarKeyFrameAnimation = c.CreateScalarKeyFrameAnimation();
					scalarKeyFrameAnimation.InsertKeyFrame(1f, 0f, easingFunction);
					scalarKeyFrameAnimation.Duration = TaskLeave;
					taskRow.Row.StartAnimation("Opacity", scalarKeyFrameAnimation);
					Vector3KeyFrameAnimation vector3KeyFrameAnimation = c.CreateVector3KeyFrameAnimation();
					vector3KeyFrameAnimation.InsertKeyFrame(1f, new Vector3(0f - taskRow.Row.Size.X, taskRow.Y, 0f), easingFunction);
					vector3KeyFrameAnimation.Duration = TaskLeave;
					taskRow.Row.StartAnimation("Offset", vector3KeyFrameAnimation);
				}
				else if (num > 0)
				{
					taskRow.Y -= (float)num * 24f;
					Vector3KeyFrameAnimation vector3KeyFrameAnimation2 = c.CreateVector3KeyFrameAnimation();
					vector3KeyFrameAnimation2.InsertKeyFrame(1f, new Vector3(0f, taskRow.Y, 0f), easingFunction);
					vector3KeyFrameAnimation2.Duration = TaskLeave;
					taskRow.Row.StartAnimation("Offset", vector3KeyFrameAnimation2);
				}
			}
		}
		compositionScopedBatch.End();
		int serial = ++tasksLeave;
		compositionScopedBatch.Completed += delegate
		{
			Guard.Run("island: tasks gone", delegate
			{
				if (serial == tasksLeave)
				{
					then();
				}
			});
		};
		hits.RemoveAll((Hit h) => h.Name.StartsWith("task.", StringComparison.Ordinal) && h.Name != "task.new");
		return true;
	}
}
