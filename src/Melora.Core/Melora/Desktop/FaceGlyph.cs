using System.Collections.Generic;

namespace Melora.Desktop;

public sealed record FaceGlyph(char Letter, double Width, IReadOnlyList<FaceStroke> Strokes, IReadOnlyList<FacePoint[]> Outline);
