using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPropertyStore
{
	[PreserveSig]
	int GetCount(out uint count);

	[PreserveSig]
	int GetAt(uint index, out PropertyKey key);

	[PreserveSig]
	int GetValue(in PropertyKey key, out PropVariant value);

	[PreserveSig]
	int SetValue(in PropertyKey key, in PropVariant value);

	[PreserveSig]
	int Commit();
}
