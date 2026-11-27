using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Melora.Diagnostics;
using WinRT;
using Windows.Graphics.Effects;
using Windows.UI.Composition;

namespace Melora.Rendering;

public static class FrostEffect
{
	private struct Obj
	{
		public unsafe void** Effect;

		public unsafe void** Interop;

		public int Refs;

		public nint Source;
	}

	private static class Statics
	{
		public const int UInt32 = 11;

		public const int Single = 14;

		public static readonly nint Factory = Get();

		private unsafe static nint Get()
		{
			nint hstring;
			fixed (char* source = &"Windows.Foundation.PropertyValue".GetPinnableReference())
			{
				Marshal.ThrowExceptionForHR(WindowsCreateString(source, (uint)"Windows.Foundation.PropertyValue".Length, out hstring));
			}
			try
			{
				Guid iPropertyValueStatics = IPropertyValueStatics;
				Marshal.ThrowExceptionForHR(RoGetActivationFactory(hstring, &iPropertyValueStatics, out var factory));
				return factory;
			}
			finally
			{
				WindowsDeleteString(hstring);
			}
		}
	}

	public const string Name = "Frost";

	public const string Source = "backdrop";

	public const float Blur = 5f;

	private static readonly Guid IUnknown = new Guid("00000000-0000-0000-C000-000000000046");

	private static readonly Guid IInspectable = new Guid("AF86E2E0-B12D-4C6A-9C5A-D7AA65101E90");

	private static readonly Guid IAgileObject = new Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90");

	private static readonly Guid IGraphicsEffect = new Guid("CB51C0CE-8FE6-4636-B202-861FAA07D8F3");

	private static readonly Guid IGraphicsEffectSource = new Guid("2D8F9DDC-4339-4EB9-9216-F9DEB75658A2");

	private static readonly Guid IGraphicsEffectD2D1Interop = new Guid("2FC57384-A068-44D7-A331-30982FCF7177");

	private static readonly Guid IPropertyValueStatics = new Guid("629BDBC8-D932-4FF4-96B9-8D96C5C1E858");

	private static readonly Guid IPropertyValue = new Guid("4BD682DD-7554-40E9-9A9B-82654EDE7E62");

	private static readonly Guid GaussianBlur = new Guid("1FEB6D69-2FE6-4AC9-8C58-1D7F93E7A6A5");

	private const int S_OK = 0;

	private const int E_NOINTERFACE = -2147467262;

	private const int E_INVALIDARG = -2147024809;

	private const int E_POINTER = -2147467261;

	private unsafe static readonly void** effectVtbl = MakeEffectVtbl();

	private unsafe static readonly void** interopVtbl = MakeInteropVtbl();

	private static readonly ConditionalWeakTable<Compositor, CompositionEffectFactory?> factories = new ConditionalWeakTable<Compositor, CompositionEffectFactory>();

	private static readonly ConditionalWeakTable<Compositor, CompositionEffectFactory?> adjustables = new ConditionalWeakTable<Compositor, CompositionEffectFactory>();

	public const string Amount = "Frost.BlurAmount";

	public static CompositionEffectFactory? Factory(Compositor c)
	{
		return Made(c, factories, null, "glass: no frosted rim");
	}

	public static CompositionEffectFactory? Adjustable(Compositor c)
	{
		return Made(c, adjustables, new string[1] { "Frost.BlurAmount" }, "Melora lock: no blur over the live background");
	}

	private static CompositionEffectFactory? Made(Compositor c, ConditionalWeakTable<Compositor, CompositionEffectFactory?> table, string[]? animatable, string refused)
	{
		if (table.TryGetValue(c, out CompositionEffectFactory value))
		{
			return value;
		}
		try
		{
			nint num = Create(MarshalInterface<Windows.Graphics.Effects.IGraphicsEffectSource>.FromManaged(new CompositionEffectSourceParameter("backdrop")));
			try
			{
				IGraphicsEffect graphicsEffect = MarshalInterface<Windows.Graphics.Effects.IGraphicsEffect>.FromAbi(num);
				value = ((animatable == null) ? c.CreateEffectFactory(graphicsEffect) : c.CreateEffectFactory(graphicsEffect, animatable));
			}
			finally
			{
				Release(num);
			}
		}
		catch (Exception ex)
		{
			Log.Warn(refused + " (the compositor refused its effect): " + ex.Message);
			value = null;
		}
		table.AddOrUpdate(c, value);
		return value;
	}

	private unsafe static nint Create(nint source)
	{
		Obj* ptr = (Obj*)NativeMemory.AllocZeroed((nuint)sizeof(Obj));
		ptr->Effect = effectVtbl;
		ptr->Interop = interopVtbl;
		ptr->Refs = 1;
		ptr->Source = source;
		return (nint)(&ptr->Effect);
	}

	private unsafe static void Release(nint unknown)
	{
		((delegate* unmanaged[Stdcall]<nint, uint>)(*(IntPtr*)((nint)(*(IntPtr*)unknown) + (nint)2 * (nint)sizeof(void*))))(unknown);
	}

	private unsafe static void AddRef(nint unknown)
	{
		((delegate* unmanaged[Stdcall]<nint, uint>)(*(IntPtr*)((nint)(*(IntPtr*)unknown) + sizeof(void*))))(unknown);
	}

	private unsafe static Obj* FromEffect(nint self)
	{
		return (Obj*)self;
	}

	private unsafe static Obj* FromInterop(nint self)
	{
		return (Obj*)(self - sizeof(nint));
	}

	private unsafe static void** MakeEffectVtbl()
	{
		void** ptr = (void**)NativeMemory.Alloc(8u, (nuint)sizeof(nint));
		*ptr = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)(&EffectQueryInterface);
		ptr[1] = (delegate* unmanaged[Stdcall]<nint, uint>)(&EffectAddRef);
		ptr[2] = (delegate* unmanaged[Stdcall]<nint, uint>)(&EffectRelease);
		ptr[3] = (delegate* unmanaged[Stdcall]<nint, uint*, Guid**, int>)(&GetIids);
		ptr[4] = (delegate* unmanaged[Stdcall]<nint, nint*, int>)(&GetRuntimeClassName);
		ptr[5] = (delegate* unmanaged[Stdcall]<nint, int*, int>)(&GetTrustLevel);
		ptr[6] = (delegate* unmanaged[Stdcall]<nint, nint*, int>)(&GetName);
		ptr[7] = (delegate* unmanaged[Stdcall]<nint, nint, int>)(&PutName);
		return ptr;
	}

	private unsafe static void** MakeInteropVtbl()
	{
		void** ptr = (void**)NativeMemory.Alloc(9u, (nuint)sizeof(nint));
		*ptr = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)(&InteropQueryInterface);
		ptr[1] = (delegate* unmanaged[Stdcall]<nint, uint>)(&InteropAddRef);
		ptr[2] = (delegate* unmanaged[Stdcall]<nint, uint>)(&InteropRelease);
		ptr[3] = (delegate* unmanaged[Stdcall]<nint, Guid*, int>)(&GetEffectId);
		ptr[4] = (delegate* unmanaged[Stdcall]<nint, char*, uint*, int*, int>)(&GetNamedPropertyMapping);
		ptr[5] = (delegate* unmanaged[Stdcall]<nint, uint*, int>)(&GetPropertyCount);
		ptr[6] = (delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)(&GetProperty);
		ptr[7] = (delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)(&GetSource);
		ptr[8] = (delegate* unmanaged[Stdcall]<nint, uint*, int>)(&GetSourceCount);
		return ptr;
	}

	private unsafe static int QueryInterface(Obj* o, Guid* iid, nint* result)
	{
		if (result == null)
		{
			return -2147467261;
		}
		Guid guid = *iid;
		if (guid == IUnknown || guid == IInspectable || guid == IGraphicsEffect || guid == IGraphicsEffectSource || guid == IAgileObject)
		{
			*result = (nint)(&o->Effect);
		}
		else
		{
			if (!(guid == IGraphicsEffectD2D1Interop))
			{
				*result = 0;
				return -2147467262;
			}
			*result = (nint)(&o->Interop);
		}
		Interlocked.Increment(ref o->Refs);
		return 0;
	}

	private unsafe static uint Release(Obj* o)
	{
		int num = Interlocked.Decrement(ref o->Refs);
		if (num == 0)
		{
			if (o->Source != 0)
			{
				Release(o->Source);
			}
			NativeMemory.Free(o);
		}
		return (uint)num;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int EffectQueryInterface(nint self, Guid* iid, nint* result)
	{
		return QueryInterface(FromEffect(self), iid, result);
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static uint EffectAddRef(nint self)
	{
		return (uint)Interlocked.Increment(ref FromEffect(self)->Refs);
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static uint EffectRelease(nint self)
	{
		return Release(FromEffect(self));
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int InteropQueryInterface(nint self, Guid* iid, nint* result)
	{
		return QueryInterface(FromInterop(self), iid, result);
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static uint InteropAddRef(nint self)
	{
		return (uint)Interlocked.Increment(ref FromInterop(self)->Refs);
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static uint InteropRelease(nint self)
	{
		return Release(FromInterop(self));
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetIids(nint self, uint* count, Guid** iids)
	{
		if (count == null || iids == null)
		{
			return -2147467261;
		}
		*count = 0u;
		*iids = null;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetRuntimeClassName(nint self, nint* name)
	{
		if (name == null)
		{
			return -2147467261;
		}
		*name = 0;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetTrustLevel(nint self, int* level)
	{
		if (level == null)
		{
			return -2147467261;
		}
		*level = 0;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetName(nint self, nint* name)
	{
		if (name == null)
		{
			return -2147467261;
		}
		fixed (char* source = &"Frost".GetPinnableReference())
		{
			return WindowsCreateString(source, (uint)"Frost".Length, out *name);
		}
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private static int PutName(nint self, nint name)
	{
		return -2147024809;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetEffectId(nint self, Guid* id)
	{
		if (id == null)
		{
			return -2147467261;
		}
		*id = GaussianBlur;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetNamedPropertyMapping(nint self, char* name, uint* index, int* mapping)
	{
		if (name == null || index == null || mapping == null)
		{
			return -2147467261;
		}
		if (!string.Equals(new string(name), "BlurAmount", StringComparison.OrdinalIgnoreCase))
		{
			return -2147024809;
		}
		*index = 0u;
		*mapping = 1;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetPropertyCount(nint self, uint* count)
	{
		if (count == null)
		{
			return -2147467261;
		}
		*count = 3u;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetProperty(nint self, uint index, nint* value)
	{
		if (value == null)
		{
			return -2147467261;
		}
		*value = 0;
		try
		{
			*value = index switch
			{
				0u => Box(14, 5f), 
				1u => Box(11, 1u), 
				2u => Box(11, 1u), 
				_ => 0, 
			};
			return (*value == 0) ? (-2147024809) : 0;
		}
		catch (Exception ex)
		{
			return (ex.HResult != 0) ? ex.HResult : (-2147024809);
		}
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetSource(nint self, uint index, nint* source)
	{
		if (source == null)
		{
			return -2147467261;
		}
		Obj* ptr = FromInterop(self);
		if (index != 0 || ptr->Source == 0)
		{
			*source = 0;
			return -2147024809;
		}
		AddRef(ptr->Source);
		*source = ptr->Source;
		return 0;
	}

	[UnmanagedCallersOnly(CallConvs = new Type[] { typeof(CallConvStdcall) })]
	private unsafe static int GetSourceCount(nint self, uint* count)
	{
		if (count == null)
		{
			return -2147467261;
		}
		*count = 1u;
		return 0;
	}

	private unsafe static nint Box(int slot, uint v)
	{
		nint inspectable = default(nint);
		Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)Statics.Factory) + (nint)slot * (nint)sizeof(void*))))(Statics.Factory, v, &inspectable));
		return AsPropertyValue(inspectable, 5);
	}

	private unsafe static nint Box(int slot, float v)
	{
		nint inspectable = default(nint);
		Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, float, nint*, int>)(*(IntPtr*)((nint)(*(IntPtr*)Statics.Factory) + (nint)slot * (nint)sizeof(void*))))(Statics.Factory, v, &inspectable));
		return AsPropertyValue(inspectable, 8);
	}

	private unsafe static nint AsPropertyValue(nint inspectable, int type)
	{
		try
		{
			Guid iid = IPropertyValue;
			Marshal.ThrowExceptionForHR(Marshal.QueryInterface(inspectable, in iid, out var ppv));
			int num = default(int);
			if (((delegate* unmanaged[Stdcall]<nint, int*, int>)(*(IntPtr*)((nint)(*(IntPtr*)ppv) + (nint)6 * (nint)sizeof(void*))))(ppv, &num) < 0 || num != type)
			{
				Release(ppv);
				throw new InvalidOperationException($"PropertyValue slot gave type {num}, not {type}");
			}
			return ppv;
		}
		finally
		{
			Release(inspectable);
		}
	}

	[SkipLocalsInit]
	private unsafe static int WindowsCreateString(char* source, uint length, out nint hstring)
	{
		hstring = 0;
		int result;
		fixed (nint* _hstring_native = &hstring)
		{
			result = __PInvoke(source, length, _hstring_native);
		}
		return result;
		[DllImport("combase.dll", EntryPoint = "WindowsCreateString", ExactSpelling = true)]
		static extern unsafe int __PInvoke(char* __source_native, uint __length_native, nint* __hstring_native);
	}

	[DllImport("combase.dll", ExactSpelling = true)]
	private static extern int WindowsDeleteString(nint hstring);

	[SkipLocalsInit]
	private unsafe static int RoGetActivationFactory(nint classId, Guid* iid, out nint factory)
	{
		factory = 0;
		int result;
		fixed (nint* _factory_native = &factory)
		{
			result = __PInvoke(classId, iid, _factory_native);
		}
		return result;
		[DllImport("combase.dll", EntryPoint = "RoGetActivationFactory", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __classId_native, Guid* __iid_native, nint* __factory_native);
	}
}
