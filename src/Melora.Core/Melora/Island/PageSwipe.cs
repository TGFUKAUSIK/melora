using System;

namespace Melora.Island;

public sealed class PageSwipe
{
	public const double Threshold = 120.0;

	public static readonly TimeSpan Rest = TimeSpan.FromMilliseconds(280L);

	private double sum;

	private bool turned;

	private DateTimeOffset last = DateTimeOffset.MinValue;

	public int Add(double delta, DateTimeOffset at)
	{
		if (at - last > Rest)
		{
			sum = 0.0;
			turned = false;
		}
		last = at;
		sum += delta;
		if (turned || Math.Abs(sum) < 120.0)
		{
			return 0;
		}
		turned = true;
		if (!(sum > 0.0))
		{
			return -1;
		}
		return 1;
	}
}
