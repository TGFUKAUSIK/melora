using System.Runtime.InteropServices;

namespace Melora.Platform;

[ComImport]
[Guid("59213f4f-7346-49e5-b120-80555987a148")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IUIAutomationRangeValuePattern
{
	[PreserveSig]
	int SetValue(double value);

	[PreserveSig]
	int get_CurrentValue(out double value);

	[PreserveSig]
	int get_CurrentIsReadOnly(out int readOnly);

	[PreserveSig]
	int get_CurrentMaximum(out double maximum);

	[PreserveSig]
	int get_CurrentMinimum(out double minimum);
}
