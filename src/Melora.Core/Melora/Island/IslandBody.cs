using System.Diagnostics;
using Melora.Animation;

namespace Melora.Island;

public sealed class IslandBody(SpringValue width, SpringValue height, SpringValue flare, SpringValue corner, double offset, double top, bool classic)
{
	public double Top { get; } = top;

	public bool Classic { get; } = classic;

	public (double Width, double Height, double Flare, double Corner) At(long timestamp)
	{
		double now = (double)timestamp / (double)Stopwatch.Frequency + offset;
		return (Width: width.Value(now), Height: height.Value(now), Flare: flare.Value(now), Corner: corner.Value(now));
	}
}
