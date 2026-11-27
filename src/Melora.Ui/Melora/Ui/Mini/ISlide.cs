using System;

namespace Melora.Ui.Mini;

public interface ISlide
{
	double Value { get; }

	bool Dragging { get; }

	event Action<double>? Changed;

	void Set(double v);
}
