using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("641DD20B-4D41-49CC-ABA3-174B9477BB08")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionNotification
{
	[PreserveSig]
	int OnSessionCreated([MarshalAs(UnmanagedType.IUnknown)] object newSession);
}
