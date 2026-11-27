using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[StructLayout(LayoutKind.Explicit, Size = 24)]
internal struct PropVariant
{
	[FieldOffset(0)]
	public ushort vt;

	[FieldOffset(8)]
	public nint pointer;

	[FieldOffset(8)]
	public uint uintValue;
}
