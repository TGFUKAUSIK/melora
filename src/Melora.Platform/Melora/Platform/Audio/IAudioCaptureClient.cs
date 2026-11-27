using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioCaptureClient
{
	[PreserveSig]
	int GetBuffer(out nint data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);

	[PreserveSig]
	int ReleaseBuffer(uint frames);

	[PreserveSig]
	int GetNextPacketSize(out uint frames);
}
