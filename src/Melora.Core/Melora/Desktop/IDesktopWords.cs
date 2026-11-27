using System;
using System.Threading.Tasks;
using Melora.Media;

namespace Melora.Desktop;

public interface IDesktopWords : IDisposable
{
	object Root { get; }

	void Resize(double width, double height);

	void SetTrack(Track? track, Func<DateTimeOffset, double> positionAt);

	void SetArtwork(object? artwork);

	void SetShown(bool shown);

	Task<byte[]?> RenderAsync(int pixelWidth, int pixelHeight, double scale);
}
