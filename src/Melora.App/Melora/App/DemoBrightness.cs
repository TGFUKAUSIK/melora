using System;
using Melora.Audio;

namespace Melora.App;

internal sealed class DemoBrightness : IBrightness, IDisposable
{
	public bool Available => true;

	public double Level { get; private set; } = 0.6;

	public event Action<double, bool>? Changed
	{
		add
		{
		}
		remove
		{
		}
	}

	public void Set(double level)
	{
		Level = Math.Clamp(level, 0.0, 1.0);
	}

	public void Dispose()
	{
	}
}
