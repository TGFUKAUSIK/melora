using System;
using System.Runtime.InteropServices;

namespace Melora.Platform.Audio;

[ComImport]
[Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioClient
{
	[PreserveSig]
	int Initialize(int shareMode, uint streamFlags, long bufferDuration, long periodicity, nint format, nint sessionGuid);

	[PreserveSig]
	int GetBufferSize(out uint frames);

	[PreserveSig]
	int GetStreamLatency(out long latency);

	[PreserveSig]
	int GetCurrentPadding(out uint padding);

	[PreserveSig]
	int IsFormatSupported(int shareMode, nint format, out nint closest);

	[PreserveSig]
	int GetMixFormat(out nint format);

	[PreserveSig]
	int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);

	[PreserveSig]
	int Start();

	[PreserveSig]
	int Stop();

	[PreserveSig]
	int Reset();

	[PreserveSig]
	int SetEventHandle(nint handle);

	[PreserveSig]
	int GetService(in Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
}
