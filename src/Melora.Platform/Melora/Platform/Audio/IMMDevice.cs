using System;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDevice
{
	[PreserveSig]
	int Activate(in Guid iid, uint clsCtx, nint activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object instance);

	[PreserveSig]
	int OpenPropertyStore(uint access, out IPropertyStore properties);

	[PreserveSig]
	int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);

	[PreserveSig]
	int GetState(out uint state);
}
