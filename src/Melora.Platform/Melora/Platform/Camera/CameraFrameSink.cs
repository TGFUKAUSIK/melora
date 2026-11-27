namespace Melora.Platform.Camera;

public delegate void CameraFrameSink(nint pixels, int width, int height, int stride);
