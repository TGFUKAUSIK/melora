using System;

namespace Melora.Mirror;

[Flags]
public enum MirrorDo
{
	None = 0,
	Start = 1,
	Stop = 2,
	Redraw = 4
}
