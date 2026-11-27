using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("41D949AB-9862-444A-80F6-C261334DA5EB")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IActivateAudioInterfaceCompletionHandler
{
	[PreserveSig]
	int ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation);
}
