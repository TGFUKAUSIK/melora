using Melora.Mirror;

namespace Melora.Platform.Camera;

public sealed record CameraOpening(MirrorCamera? Camera, MirrorTrouble Trouble, string Why);
