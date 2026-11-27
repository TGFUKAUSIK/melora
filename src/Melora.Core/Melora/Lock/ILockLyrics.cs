using System;
using System.Collections.Generic;

namespace Melora.Lock;

public interface ILockLyrics
{
	LockLyricsStatus Status { get; }

	IReadOnlyList<LockLyricLine> Lines { get; }

	bool WordStyle { get; }

	bool WhiteBackdrop { get; }

	bool OpenOnLock { get; }

	bool KeepScreenOn { get; }

	event Action? Changed;
}
