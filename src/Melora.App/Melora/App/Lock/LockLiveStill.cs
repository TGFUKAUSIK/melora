using System;
using System.Runtime.InteropServices;
using Melora.Diagnostics;
using Melora.Live;
using Melora.Rendering;
using Melora.Rendering.Live;
using Melora.Settings;
using Vortice.DXGI;
using Vortice.Direct3D11;

namespace Melora.App.Lock;

internal static class LockLiveStill
{
	private const float Seconds = 14f;

	public static byte[]? Frame(LiveSceneKind kind, int width, int height, LivePalette palette)
	{
		try
		{
			using LiveGpu liveGpu = new LiveGpu();
			using ID3D11Texture2D iD3D11Texture2D = liveGpu.Device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.ShaderResource | BindFlags.RenderTarget));
			using ID3D11RenderTargetView target = liveGpu.Device.CreateRenderTargetView(iD3D11Texture2D);
			using ID3D11Texture2D iD3D11Texture2D2 = liveGpu.Device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));
			using LiveScene liveScene = LiveScenes.Make(kind, liveGpu);
			using LiveFilm liveFilm = new LiveFilm(liveGpu);
			liveScene.SetPalette(palette);
			LiveLevels levels = LiveLevels.Silent;
			for (int i = 0; i < 840; i++)
			{
				levels = SongAt((float)i / 60f, levels);
				liveScene.Step(levels, 1f / 60f);
			}
			var (drawWidth, drawHeight) = Performance.Best.LiveDrawSize(width, height, liveScene.Look.RenderScale);
			liveFilm.Frame(liveScene, target, width, height, drawWidth, drawHeight, Performance.Best.LiveSamples);
			liveGpu.Context.CopyResource(iD3D11Texture2D2, iD3D11Texture2D);
			MappedSubresource mappedSubresource = liveGpu.Context.Map(iD3D11Texture2D2, 0u);
			try
			{
				byte[] array = new byte[width * height * 4];
				for (int j = 0; j < height; j++)
				{
					Marshal.Copy(mappedSubresource.DataPointer + (nint)(j * mappedSubresource.RowPitch), array, j * width * 4, width * 4);
				}
				for (int k = 3; k < array.Length; k += 4)
				{
					array[k] = byte.MaxValue;
				}
				return array;
			}
			finally
			{
				liveGpu.Context.Unmap(iD3D11Texture2D2, 0u);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"Melora lock: a still of the live scene {LiveCatalog.Raw(kind)} couldn't be drawn ({ex.Message})");
			return null;
		}
	}

	public static Artwork? Picture(LiveSceneKind kind, int width, int height, LivePalette palette)
	{
		byte[] array = Frame(kind, width, height, palette);
		if (array == null)
		{
			return null;
		}
		return new Artwork
		{
			Key = $"live-still:{LiveCatalog.Raw(kind)}:{width}x{height}",
			Width = width,
			Height = height,
			Pixels = array
		};
	}

	private static LiveLevels SongAt(float t, LiveLevels levels)
	{
		float num = t % 0.5f;
		bool num2 = t > 1f;
		float bass = (num2 ? MathF.Max(0.15f, 1.1f * MathF.Exp((0f - num) * 9f)) : 0f);
		float mid = (num2 ? (((t > 10f) ? 0.85f : 0.45f) + 0.1f * MathF.Sin(t * 3f)) : 0f);
		float treble = (num2 ? (0.5f + 0.4f * MathF.Sin(t * 11f)) : 0f);
		int num3 = levels.Beats;
		float beatStrength = levels.BeatStrength;
		if (num2 && num < 1f / 60f)
		{
			num3++;
			beatStrength = 0.8f;
		}
		return new LiveLevels(bass, mid, treble, num3, beatStrength);
	}
}
