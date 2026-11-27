using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Media;
using Melora.Rendering;
using Melora.Rendering.Desktop;
using Melora.Settings;
using Vortice.Direct2D1;
using Vortice.Mathematics;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal static class PlayerRenders
{
	private sealed record Pose(string Name, double Opacity, DesktopPlayerPlace Place = DesktopPlayerPlace.UnderClock, double Size = 1.0, bool Clock = true, ClockPosition ClockAt = ClockPosition.Center, double ClockSize = 1.0, bool Playing = true, bool Whole = true, bool Close = true, ClockPlace? Own = null, ClockPlace? ClockPlace = null);

	public const string Flag = "--render-desktop-player";

	private const int W = 1920;

	private const int H = 1080;

	private const int Taskbar = 48;

	public static async Task Run(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		using LockPainter painter = new LockPainter(g, fonts);
		Artwork cover = DemoCover.Make(g, fonts);
		DateTime when = new DateTime(2026, 7, 31, 22, 10, 0);
		Pose[] obj = new Pose[13]
		{
			new Pose("opacity0", 0.0),
			new Pose("opacity50", 0.5, DesktopPlayerPlace.UnderClock, 1.0, Clock: true, ClockPosition.Center, 1.0, Playing: true, Whole: false),
			new Pose("opacity100", 1.0),
			new Pose("size60", 0.0, DesktopPlayerPlace.UnderClock, 0.6, Clock: true, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false),
			new Pose("size160", 0.0, DesktopPlayerPlace.UnderClock, 1.6, Clock: true, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false),
			new Pose("size160-clock160", 1.0, DesktopPlayerPlace.UnderClock, 1.6, Clock: true, ClockPosition.Center, 1.6, Playing: true, Whole: true, Close: false),
			new Pose("above-clock-bottom", 0.0, DesktopPlayerPlace.UnderClock, 1.0, Clock: true, ClockPosition.Bottom, 1.0, Playing: true, Whole: true, Close: false),
			new Pose("top", 0.0, DesktopPlayerPlace.Top, 1.0, Clock: false, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false),
			new Pose("center", 1.0, DesktopPlayerPlace.Center, 1.0, Clock: false, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false),
			new Pose("bottom", 0.0, DesktopPlayerPlace.Bottom, 1.0, Clock: false, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false),
			new Pose("paused", 0.0, DesktopPlayerPlace.UnderClock, 1.0, Clock: true, ClockPosition.Center, 1.0, Playing: false, Whole: false),
			new Pose("free", 0.5, DesktopPlayerPlace.UnderClock, 1.0, Clock: true, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false, new ClockPlace(0.8, 0.78)),
			null
		};
		ClockPlace? clockPlace = new ClockPlace(0.27, 0.28);
		obj[12] = new Pose("under-moved-clock", 0.0, DesktopPlayerPlace.UnderClock, 1.0, Clock: true, ClockPosition.Center, 1.0, Playing: true, Whole: true, Close: false, null, clockPlace);
		Pose[] array = obj;
		SceneRect work = new SceneRect(0.0, 0.0, 1920.0, 1032.0);
		Artwork back = Forest(g);
		Pose[] array2 = array;
		foreach (Pose pose in array2)
		{
			Track track = Track.Demo with
			{
				Playing = pose.Playing
			};
			ClockFrame frame = null;
			if (pose.Clock)
			{
				ClockState s = new ClockState
				{
					Look = ClockLook.Default with
					{
						Size = pose.ClockSize
					},
					Width = 1920.0,
					Height = 1080.0,
					Work = work,
					Now = when,
					Region = CultureInfo.GetCultureInfo("en-GB"),
					Art = cover,
					Place = (pose.ClockPlace ?? ClockPositions.Place(pose.ClockAt))
				};
				frame = ClockPieces.For(s, painter);
			}
			ClockBlock? obj2;
			if ((object)frame != null)
			{
				ClockFrame clockFrame = frame;
				obj2 = new ClockBlock(clockFrame.Left, clockFrame.Top, clockFrame.Right, clockFrame.Bottom, clockFrame.Cap);
			}
			else
			{
				obj2 = null;
			}
			ClockBlock? clock = obj2;
			clockPlace = pose.Own;
			double left;
			double top;
			double unit;
			if (!clockPlace.HasValue)
			{
				(left, top, unit) = DesktopPlayerLayout.Place(1920.0, 1080.0, work, pose.Place, clock, pose.Size);
			}
			else
			{
				ClockPlace valueOrDefault = clockPlace.GetValueOrDefault();
				(left, top, unit) = DesktopPlayerLayout.Place(1920.0, 1080.0, work, underClock: false, valueOrDefault, clock, pose.Size);
			}
			(bool, float)[] array3 = new(bool, float)[2]
			{
				(false, 0.5f),
				(true, 1f)
			};
			for (int j = 0; j < array3.Length; j++)
			{
				(bool, float) tuple3 = array3[j];
				bool item = tuple3.Item1;
				float item2 = tuple3.Item2;
				if (item ? (!pose.Close) : (!pose.Whole))
				{
					continue;
				}
				Compositor compositor = g.Compositor;
				ContainerVisual containerVisual = compositor.CreateContainerVisual();
				containerVisual.Size = new Vector2(1920f, 1080f);
				SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
				spriteVisual.Size = containerVisual.Size;
				List<ClockPiece> pieces = frame?.Pieces;
				spriteVisual.Brush = painter.Brush(containerVisual.Size, item2, delegate(ID2D1DeviceContext ctx)
				{
					using ID2D1Bitmap1 bitmap = CoverBitmaps.Upload(ctx, back);
					LockPainter.DrawFill(ctx, bitmap, back.Width, back.Height, new RectangleF(0f, 0f, 1920f, 1080f));
					if (pieces != null)
					{
						ClockPieces.Still(ctx, pieces);
					}
				});
				containerVisual.Children.InsertAtTop(spriteVisual);
				using PlayerView view = new PlayerView(painter)
				{
					Still = true,
					Position = () => track.Position
				};
				view.SetTrack(track);
				view.SetArtwork(cover);
				view.Layout(unit, item2, pose.Opacity);
				view.Root.Scale = Vector3.One;
				view.Root.Offset = new Vector3((float)(left - (double)view.Inset), (float)(top - (double)view.Inset), 0f);
				containerVisual.Children.InsertAtTop(view.Root);
				ContainerVisual holder = compositor.CreateContainerVisual();
				Vector2 size2;
				if (item)
				{
					Vector2 size = view.Size;
					float num = (float)Math.Max(0.0, Math.Min(left - 80.0, (frame?.Left ?? left) - 40.0));
					float num2 = (float)Math.Min(1920.0, Math.Max(left + (double)size.X + 80.0, (frame?.Right ?? 0.0) + 40.0));
					float num3 = (float)Math.Max(0.0, Math.Min(top - 60.0, (frame?.Top ?? top) - 40.0));
					float num4 = (float)Math.Min(1080.0, Math.Max(top + (double)size.Y + 40.0, (frame?.Bottom ?? 0.0) + 40.0));
					size2 = new Vector2(num2 - num, num4 - num3);
					containerVisual.Offset = new Vector3(0f - num, 0f - num3, 0f);
				}
				else
				{
					size2 = new Vector2(1920f * item2, 1080f * item2);
					containerVisual.Scale = new Vector3(item2, item2, 1f);
				}
				holder.Size = size2;
				holder.Children.InsertAtTop(containerVisual);
				string path = Path.Combine(folder, "desktop-player-" + pose.Name + (item ? "-close" : "") + ".png");
				await VisualCapture.SavePngAsync(g, holder, (int)Math.Round(size2.X), (int)Math.Round(size2.Y), path);
				holder.Children.RemoveAll();
				Console.WriteLine("wrote " + path);
			}
		}
	}

	private static Color4 C(double r, double g, double b, double a = 1.0)
	{
		return new Color4((float)r, (float)g, (float)b, (float)a);
	}

	private static Artwork Forest(Graphics g)
	{
		byte[] pixels = SceneStill.Draw(g, 1920, 1080, 1.0, delegate(ID2D1DeviceContext ctx)
		{
			RectangleF value = new RectangleF(0f, 0f, 1920f, 1080f);
			using (ID2D1LinearGradientBrush brush = LockPainter.UnitGradient(ctx, value, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), (0f, C(0.55, 0.52, 0.66)), (0.45f, C(0.72, 0.68, 0.8)), (0.75f, C(0.6, 0.58, 0.68)), (1f, C(0.24, 0.27, 0.26))))
			{
				ctx.FillRectangle(value, brush);
			}
			Random random = new Random(52);
			for (int i = 0; i < 3; i++)
			{
				double num = (double)i / 2.0;
				using ID2D1SolidColorBrush brush2 = ctx.CreateSolidColorBrush(C(0.5 - 0.32 * num, 0.47 - 0.3 * num, 0.58 - 0.36 * num, 0.35 + 0.5 * num));
				for (int j = 0; j < 7 - i * 2; j++)
				{
					float x = random.NextSingle() * 1920f;
					float width = (float)(18 + i * 40) + random.NextSingle() * 30f;
					ctx.FillRectangle(new RectangleF(x, 0f, width, 1080f), brush2);
				}
			}
			using ID2D1SolidColorBrush brush3 = ctx.CreateSolidColorBrush(C(0.16, 0.22, 0.17, 0.85));
			for (int k = 0; k < 160; k++)
			{
				Vector2 point = new Vector2(random.NextSingle() * 1920f, 1080f * (0.82f + random.NextSingle() * 0.2f));
				float num2 = 20f + random.NextSingle() * 40f;
				ctx.FillEllipse(new Ellipse(in point, num2, num2 * 0.45f), brush3);
			}
		});
		return new Artwork
		{
			Key = "render:forest",
			Width = 1920,
			Height = 1080,
			Pixels = pixels
		};
	}
}
