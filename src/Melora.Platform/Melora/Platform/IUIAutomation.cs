using System.Runtime.InteropServices;

namespace Melora.Platform;

[ComImport]
[Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IUIAutomation
{
	void CompareElements();

	void CompareRuntimeIds();

	void GetRootElement();

	[PreserveSig]
	int ElementFromHandle(nint hwnd, out IUIAutomationElement? element);

	void ElementFromPoint();

	void GetFocusedElement();

	void GetRootElementBuildCache();

	void ElementFromHandleBuildCache();

	void ElementFromPointBuildCache();

	void GetFocusedElementBuildCache();

	void CreateTreeWalker();

	void get_ControlViewWalker();

	void get_ContentViewWalker();

	void get_RawViewWalker();

	void get_RawViewCondition();

	void get_ControlViewCondition();

	void get_ContentViewCondition();

	void CreateCacheRequest();

	void CreateTrueCondition();

	void CreateFalseCondition();

	[PreserveSig]
	int CreatePropertyCondition(int propertyId, [MarshalAs(UnmanagedType.Struct)] object value, out nint condition);
}
