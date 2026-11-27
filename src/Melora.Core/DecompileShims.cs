using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

[InlineArray(2)] public struct InlineArray2<T> { private T e0; }
[InlineArray(3)] public struct InlineArray3<T> { private T e0; }
[InlineArray(4)] public struct InlineArray4<T> { private T e0; }
[InlineArray(5)] public struct InlineArray5<T> { private T e0; }
[InlineArray(6)] public struct InlineArray6<T> { private T e0; }
[InlineArray(7)] public struct InlineArray7<T> { private T e0; }
[InlineArray(8)] public struct InlineArray8<T> { private T e0; }
[InlineArray(9)] public struct InlineArray9<T> { private T e0; }
[InlineArray(10)] public struct InlineArray10<T> { private T e0; }
[InlineArray(11)] public struct InlineArray11<T> { private T e0; }
[InlineArray(12)] public struct InlineArray12<T> { private T e0; }
[InlineArray(13)] public struct InlineArray13<T> { private T e0; }
[InlineArray(14)] public struct InlineArray14<T> { private T e0; }
[InlineArray(15)] public struct InlineArray15<T> { private T e0; }
[InlineArray(16)] public struct InlineArray16<T> { private T e0; }

public static class _003CPrivateImplementationDetails_003E
{
	public static ref T InlineArrayElementRef<TBuffer, T>(ref TBuffer buffer, int index) where TBuffer : struct
	{
		return ref Unsafe.Add(ref MemoryMarshal.CreateSpan(ref Unsafe.As<TBuffer, T>(ref buffer), 1)[0], index);
	}

	public static ReadOnlySpan<T> InlineArrayAsReadOnlySpan<TBuffer, T>(in TBuffer buffer, int length) where TBuffer : struct
	{
		return System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref Unsafe.As<TBuffer, T>(ref System.Runtime.CompilerServices.Unsafe.AsRef(in buffer)), length);
	}

	public static Span<T> InlineArrayAsSpan<TBuffer, T>(ref TBuffer buffer, int length) where TBuffer : struct
	{
		return System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref Unsafe.As<TBuffer, T>(ref buffer), length);
	}
}
