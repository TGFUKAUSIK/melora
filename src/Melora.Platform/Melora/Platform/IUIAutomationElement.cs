using System.Runtime.InteropServices;

namespace Melora.Platform;

[ComImport]
[Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IUIAutomationElement
{
	void SetFocus();

	void GetRuntimeId();

	[PreserveSig]
	int FindFirst(int scope, nint condition, out IUIAutomationElement? found);

	void FindAll();

	void FindFirstBuildCache();

	void FindAllBuildCache();

	void BuildUpdatedCache();

	void GetCurrentPropertyValue();

	void GetCurrentPropertyValueEx();

	void GetCachedPropertyValue();

	void GetCachedPropertyValueEx();

	void GetCurrentPatternAs();

	void GetCachedPatternAs();

	[PreserveSig]
	int GetCurrentPattern(int patternId, out nint pattern);
}
