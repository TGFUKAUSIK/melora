using System;
using System.CodeDom.Compiler;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Melora.Keys;

namespace Melora.Platform;

public sealed partial class Hotkey : NativeWindow
{
	private const uint WM_HOTKEY = 786u;

	private const int Id = 1;

	private readonly HotkeyState state;

	private const uint NoStateChange = 4u;

	public Action? Pressed { get; set; }

	public Action? Changed { get; set; }

	public string Current => state.Current;

	public bool Taken => state.Taken;

	public string? Typing => state.Typing;

	public bool Registered => state.Registered;

	public Hotkey()
	{
		Create("Melora.Hotkey", 0u, 0u, 0, 0, 0, 0, "Melora hotkey");
		state = new HotkeyState(((uint modifiers, uint vk) key) => (!RegisterHotKey(base.Handle, 1, key.modifiers | 0x4000, key.vk)) ? (ok: false, error: Marshal.GetLastPInvokeError()) : (ok: true, error: 0), delegate
		{
			if (base.Handle != 0)
			{
				UnregisterHotKey(base.Handle, 1);
			}
		}, TypedBy);
	}

	public bool Set(string? text)
	{
		return state.Set(text);
	}

	public void Recheck()
	{
		state.Recheck();
	}

	public static string? TypedBy((uint modifiers, uint vk) key)
	{
		if (!ShortcutTyping.MayType(key.modifiers))
		{
			return null;
		}
		int keyboardLayoutList = GetKeyboardLayoutList(0, null);
		if (keyboardLayoutList <= 0)
		{
			return null;
		}
		nint[] array = new nint[keyboardLayoutList];
		keyboardLayoutList = GetKeyboardLayoutList(keyboardLayoutList, array);
		return ShortcutTyping.FirstTyped(key.modifiers, array.Take(Math.Max(keyboardLayoutList, 0)), (nint hkl) => TypedOn(hkl, key));
	}

	private unsafe static string? TypedOn(nint hkl, (uint modifiers, uint vk) key)
	{
		byte* ptr = stackalloc byte[256];
		ShortcutTyping.KeyState(key.modifiers, key.vk, new Span<byte>(ptr, 256));
		uint scan = MapVirtualKeyExW(key.vk, 0u, hkl);
		char* ptr2 = stackalloc char[8];
		int num = ToUnicodeEx(key.vk, scan, ptr, ptr2, 8, 4u, hkl);
		if (num < 0)
		{
			char* buffer = stackalloc char[8];
			ToUnicodeEx(key.vk, scan, ptr, buffer, 8, 4u, hkl);
		}
		return ShortcutTyping.Typed(num, new ReadOnlySpan<char>(ptr2, 8));
	}

	public static (uint modifiers, uint vk)? Parse(string text)
	{
		return ShortcutKeys.Parse(text);
	}

	protected override nint? OnMessage(uint msg, nint wParam, nint lParam)
	{
		if (msg != 786 || wParam != 1)
		{
			return null;
		}
		string typing = state.Typing;
		if (state.Press())
		{
			Pressed?.Invoke();
		}
		else if (state.Typing != typing)
		{
			Changed?.Invoke();
		}
		return 0;
	}

	public override void Dispose()
	{
		state.Release();
		base.Dispose();
	}

	[DllImport("user32.dll", EntryPoint = "RegisterHotKey", ExactSpelling = true)]
	private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint vk);


	[DllImport("user32.dll", EntryPoint = "UnregisterHotKey", ExactSpelling = true)]
	private static extern bool UnregisterHotKey(nint hwnd, int id);


	[SkipLocalsInit]
	private static unsafe int GetKeyboardLayoutList(int count, [Out] nint[]? layouts)
	{
		int result;
		fixed (nint* ptr = &ArrayMarshaller<nint, nint>.ManagedToUnmanagedIn.GetPinnableReference(layouts))
		{
			void* _layouts_native = ptr;
			result = __PInvoke(count, (nint*)_layouts_native);
		}
		return result;
		[DllImport("user32.dll", EntryPoint = "GetKeyboardLayoutList", ExactSpelling = true)]
		static extern unsafe int __PInvoke(int __count_native, nint* __layouts_native);
	}

	[DllImport("user32.dll", ExactSpelling = true)]
	private static extern uint MapVirtualKeyExW(uint code, uint mapType, nint hkl);

	[DllImport("user32.dll", ExactSpelling = true)]
	private unsafe static extern int ToUnicodeEx(uint vk, uint scan, byte* keyState, char* buffer, int size, uint flags, nint hkl);
}
