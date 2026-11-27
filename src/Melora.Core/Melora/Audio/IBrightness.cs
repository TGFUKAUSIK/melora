using System;

namespace Melora.Audio;

public interface IBrightness : IDisposable
{
	bool Available { get; }

	double Level { get; }

	event Action<double, bool>? Changed;

	void Set(double level);
}
