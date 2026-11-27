using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Melora.App.Lock;
using Melora.Desktop;
using Melora.Localization;
using Melora.Media;
using Melora.Rendering;
using Vortice.Direct2D1;
using Windows.UI.Composition;

namespace Melora.App.Desktop;

internal static class ArrangeRenders
{
	private sealed record Pose(string Name, ArrangeKind Kind, ClockRenders.Back Back, double X, double Y, double Scale = 1.0);

	public const string Flag = "--render-arrange";

	private const int W = 1920;

	private const int H = 1080;

	public static async Task Run(Graphics g, string folder)
	{
		using Fonts fonts = new Fonts(g.DWrite);
		using LockPainter painter = new LockPainter(g, fonts);
		Artwork cover = DemoCover.Make(g, fonts);
		DateTime when = new DateTime(2026, 7, 31, 22, 10, 0);
		Pose[] array = new Pose[5]
		{
			new Pose("clock-snapped", ArrangeKind.Clock, ClockRenders.Back.Lilac, 965.0, 264.0),
			new Pose("clock-free", ArrangeKind.Clock, ClockRenders.Back.City, 518.4000000000001, 669.6),
			new Pose("player-snapped", ArrangeKind.Player, ClockRenders.Back.Lilac, 956.0, 543.0),
			new Pose("player-low", ArrangeKind.Player, ClockRenders.Back.Hills, 1000.0, 1026.0),
			new Pose("clock-150", ArrangeKind.Clock, ClockRenders.Back.Sky, 1344.0, 432.0, 1.5)
		};
		SceneRect work = new SceneRect(0.0, 0.0, 1920.0, 1032.0);
		Pose[] array2 = array;
		foreach (Pose pose in array2)
		{
			byte[] pixels = ClockRenders.Wallpaper(g, pose.Back, pose.Scale);
			int pw = (int)Math.Round(1920.0 * pose.Scale);
			int ph = (int)Math.Round(1080.0 * pose.Scale);
			Compositor compositor = g.Compositor;
			ContainerVisual holder = compositor.CreateContainerVisual();
			holder.Size = new Vector2(pw, ph);
			SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
			spriteVisual.Size = holder.Size;
			Artwork art = new Artwork
			{
				Key = $"render:arrange-{pose.Back}-{pose.Scale}",
				Width = pw,
				Height = ph,
				Pixels = pixels
			};
			spriteVisual.Brush = painter.Brush(new Vector2(pw, ph), 1f, delegate(ID2D1DeviceContext ctx)
			{
				using ID2D1Bitmap1 bitmap = CoverBitmaps.Upload(ctx, art);
				LockPainter.DrawFill(ctx, bitmap, pw, ph, new RectangleF(0f, 0f, pw, ph));
			});
			holder.Children.InsertAtTop(spriteVisual);
			string text = ((pose.Kind == ArrangeKind.Clock) ? "Clock" : "Player");
			using ArrangeView view = new ArrangeView(painter, 1920.0, 1080.0, work, pose.Scale, Strings.Get("Arrange." + text + "Hint"), Strings.Get("Arrange.Keys"), Strings.Get("Arrange.Done"), Strings.Get("Arrange.Cancel"));
			PlayerView player = null;
			ClockFrame clockFrame = ClockPieces.For(new ClockState
			{
				Look = ClockLook.Default,
				Width = 1920.0,
				Height = 1080.0,
				Work = work,
				Now = when,
				Region = CultureInfo.GetCultureInfo("en-GB"),
				Art = cover,
				Place = ((pose.Kind == ArrangeKind.Player) ? ClockPositions.Place(ClockPosition.Top) : ClockPlace.Default)
			}, painter);
			if (pose.Kind == ArrangeKind.Clock)
			{
				view.ShowClock(clockFrame);
			}
			else
			{
				List<ClockPiece> pieces = clockFrame.Pieces;
				spriteVisual.Brush = painter.Brush(new Vector2(pw, ph), 1f, delegate(ID2D1DeviceContext ctx)
				{
					using ID2D1Bitmap1 bitmap = CoverBitmaps.Upload(ctx, art);
					LockPainter.DrawFill(ctx, bitmap, pw, ph, new RectangleF(0f, 0f, pw, ph));
					ctx.Transform = Matrix3x2.CreateScale((float)pose.Scale) * ctx.Transform;
					ClockPieces.Still(ctx, pieces);
				});
				(double Left, double Top, double Unit) obj = DesktopPlayerLayout.Place(clock: new ClockBlock(clockFrame.Left, clockFrame.Top, clockFrame.Right, clockFrame.Bottom, clockFrame.Cap), width: 1920.0, height: 1080.0, work: work, underClock: true, own: ClockPlace.Default, size: 1.0);
				double item = obj.Left;
				double item2 = obj.Top;
				double item3 = obj.Unit;
				Track track = Track.Demo;
				player = new PlayerView(painter)
				{
					Still = true,
					Position = () => track.Position
				};
				player.SetTrack(track);
				player.SetArtwork(cover);
				player.Layout(item3, (float)pose.Scale, 0.5);
				view.ShowPlayer(player, item, item2, item3);
			}
			view.MoveTo(ArrangeRules.Snap(1920.0, 1080.0, work, view.BlockWidth, view.BlockHeight, pose.X, pose.Y));
			holder.Children.InsertAtTop(view.Root);
			ContainerVisual frame = compositor.CreateContainerVisual();
			frame.Children.InsertAtTop(holder);
			holder.Scale = new Vector3(0.5f, 0.5f, 1f);
			int num = pw / 2;
			int num2 = ph / 2;
			frame.Size = new Vector2(num, num2);
			string path = Path.Combine(folder, "arrange-" + pose.Name + ".png");
			await VisualCapture.SavePngAsync(g, frame, num, num2, path);
			Console.WriteLine("wrote " + path);
			frame.Parent?.Children.Remove(frame);
			holder.Scale = Vector3.One;
			float num3 = (float)pose.Scale;
			float num4 = (float)Math.Max(0.0, (view.X - view.BlockWidth / 2.0 - 60.0) * (double)num3);
			float num5 = (float)Math.Max(0.0, (view.Y - view.BlockHeight / 2.0 - 60.0) * (double)num3);
			int num6 = (int)Math.Min((float)pw - num4, Math.Min(1200.0, (view.BlockWidth + 120.0) * (double)num3));
			int num7 = (int)Math.Min((float)ph - num5, Math.Min(700.0, (view.BlockHeight + 120.0) * (double)num3));
			holder.Offset = new Vector3(0f - num4, 0f - num5, 0f);
			frame.Size = new Vector2(num6, num7);
			path = Path.Combine(folder, "arrange-" + pose.Name + "-close.png");
			await VisualCapture.SavePngAsync(g, frame, num6, num7, path);
			Console.WriteLine("wrote " + path);
			frame.Children.RemoveAll();
			holder.Children.RemoveAll();
			player?.Dispose();
		}
	}
}
