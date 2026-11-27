using System;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Vortice.Direct2D1;
using Windows.UI.Composition;

namespace Melora.Rendering.M9;

public static class AirPodsSheet
{
	private static CompositionSurfaceBrush? sheet;

	private static Compositor? sheetFor;

	public static Artwork? Art { get; private set; }

	public static string Path => System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "M9", "airpods-spin.png");

	public static async Task LoadAsync()
	{
		if (Art != null)
		{
			return;
		}
		try
		{
			Art = await Artwork.DecodeAsync(await File.ReadAllBytesAsync(Path), "airpods-spin");
		}
		catch (IOException ex)
		{
			Log.Info("headphones: no airpods-spin.png (" + ex.Message + ")");
		}
	}

	public static SpriteVisual? Picture(Graphics g, Vector2 box, bool turning)
	{
		Artwork art = Art;
		if (art == null)
		{
			return null;
		}
		Compositor compositor = g.Compositor;
		if (sheet == null || sheetFor != compositor)
		{
			CompositionDrawingSurface surface = g.Surface(new Vector2(art.Width, art.Height), delegate(ID2D1DeviceContext ctx)
			{
				using ID2D1Bitmap1 iD2D1Bitmap = M9Art.Bitmap(ctx, art);
				if (iD2D1Bitmap != null)
				{
					ctx.DrawBitmap(iD2D1Bitmap, 1f, BitmapInterpolationMode.Linear);
				}
			}, "AirPodsSheet");
			sheet = compositor.CreateSurfaceBrush(surface);
			sheetFor = compositor;
		}
		CompositionSurfaceBrush brush = compositor.CreateSurfaceBrush(sheet.Surface);
		brush.Stretch = CompositionStretch.None;
		brush.HorizontalAlignmentRatio = 0f;
		brush.VerticalAlignmentRatio = 0f;
		brush.BitmapInterpolationMode = CompositionBitmapInterpolationMode.Linear;
		float k = MathF.Min(box.X / 84f, box.Y / 64f);
		brush.Scale = new Vector2(k, k);
		int num = Math.Min(180, art.Width / 84 * (art.Height / 64));
		brush.Offset = At((!turning) ? 36 : 0);
		SpriteVisual spriteVisual = compositor.CreateSpriteVisual();
		spriteVisual.Size = new Vector2(84f * k, 64f * k);
		spriteVisual.Brush = brush;
		spriteVisual.Clip = compositor.CreateInsetClip();
		if (turning && num > 1)
		{
			Vector2KeyFrameAnimation vector2KeyFrameAnimation = compositor.CreateVector2KeyFrameAnimation();
			StepEasingFunction easingFunction = compositor.CreateStepEasingFunction();
			for (int num2 = 0; num2 < num; num2++)
			{
				double num3 = (double)num2 / (double)num;
				double num4 = ((num3 < 0.5) ? Math.Sqrt(num3 / 2.0) : (1.0 - Math.Sqrt((1.0 - num3) / 2.0)));
				vector2KeyFrameAnimation.InsertKeyFrame((float)num4, At(num2), easingFunction);
			}
			vector2KeyFrameAnimation.Duration = TimeSpan.FromSeconds(1.3);
			Vector2KeyFrameAnimation on = compositor.CreateVector2KeyFrameAnimation();
			for (int num5 = 0; num5 < num; num5++)
			{
				on.InsertKeyFrame((float)num5 / (float)num, At(num5), easingFunction);
			}
			on.InsertKeyFrame(1f, At(0), easingFunction);
			on.Duration = TimeSpan.FromSeconds((double)num / 30.0);
			on.IterationBehavior = AnimationIterationBehavior.Forever;
			CompositionScopedBatch compositionScopedBatch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
			brush.StartAnimation("Offset", vector2KeyFrameAnimation);
			compositionScopedBatch.End();
			compositionScopedBatch.Completed += delegate
			{
				brush.StartAnimation("Offset", on);
			};
		}
		return spriteVisual;
		Vector2 At(int frame)
		{
			return -new Vector2(frame % 12 * 84, frame / 12 * 64) * k;
		}
	}
}
