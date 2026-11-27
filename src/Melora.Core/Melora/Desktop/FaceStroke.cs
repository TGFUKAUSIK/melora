using System.Collections.Generic;

namespace Melora.Desktop;

public sealed record FaceStroke(FacePoint From, IReadOnlyList<FaceStep> Steps, bool Closed = false, FaceCut? Start = null, FaceCut? End = null);
