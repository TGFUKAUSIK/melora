using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("657804FA-D6AD-4496-8A60-352752AF4F89")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioEndpointVolumeCallback
{
	[PreserveSig]
	int OnNotify(nint notifyData);
}
