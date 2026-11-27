using System.Collections.Generic;

namespace Melora.Lock;

public interface ILockBeatGlow
{
	void MeloraLock(IReadOnlyList<nint> windows);
}
