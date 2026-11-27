using System.Collections.Generic;

namespace Melora.Desktop;

public sealed record DeskFit(double Scale, double Width, double Height, IReadOnlyList<SceneRect> Places);
