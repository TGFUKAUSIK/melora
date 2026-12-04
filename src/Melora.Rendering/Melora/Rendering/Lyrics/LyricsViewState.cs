using System;
using Vortice.Direct3D11;

namespace Melora.Rendering.Lyrics;

public sealed class LyricsViewState : IDisposable
{
	internal ID3D11Texture2D? Layer;

	internal ID3D11RenderTargetView? LayerTarget;

	internal ID3D11ShaderResourceView? LayerView;

	internal int Width;

	internal int Height;

	internal LyricsEngine.CoverTexture? Cover;

	internal LyricsEngine.CoverTexture? Previous;

	internal bool Started;

	internal readonly LyricsLastFrame Last = new LyricsLastFrame();

	public float Fade { get; set; } = 1f;

	public bool SkipSame { get; set; }

	/// <summary>
	/// Set by the stage when the desktop layer is between words: the backdrop can then be
	/// compared like any other drawing instead of being re-rendered just because it could move.
	/// </summary>
	internal bool Still { get; set; }

	public bool Skipped { get; private set; }

	internal void Skip(bool skipped)
	{
		Skipped = skipped;
	}

	public void Settle()
	{
		Previous = null;
		Fade = 1f;
	}

	public void Dispose()
	{
		Last.Forget();
		LayerView?.Dispose();
		LayerTarget?.Dispose();
		Layer?.Dispose();
		Layer = null;
		LayerTarget = null;
		LayerView = null;
	}
}
