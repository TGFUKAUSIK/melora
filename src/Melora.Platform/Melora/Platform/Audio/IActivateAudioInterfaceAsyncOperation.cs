using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IActivateAudioInterfaceAsyncOperation
{
	[PreserveSig]
	int GetActivateResult(out int result, [MarshalAs(UnmanagedType.IUnknown)] out object activated);
}
