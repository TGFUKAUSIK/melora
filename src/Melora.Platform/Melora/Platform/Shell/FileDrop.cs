using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Melora.Diagnostics;

namespace Melora.Platform.Shell;

public sealed class FileDrop : IDisposable
{
	private sealed class Target(FileDrop owner) : IDropTargetCom
	{
		private bool taken;

		public int DragEnter(IDataObject data, uint keys, long point, ref uint effect)
		{
			taken = false;
			try
			{
				taken = !owner.Ignoring && HasFiles(data) && (owner.Entered?.Invoke(Point(point)) ?? false);
			}
			catch (Exception e)
			{
				Log.Error("file drop: enter", e);
			}
			effect = (taken ? (1 & effect) : 0u);
			return 0;
		}

		public int DragOver(uint keys, long point, ref uint effect)
		{
			try
			{
				if (taken)
				{
					owner.Moved?.Invoke(Point(point));
				}
			}
			catch (Exception e)
			{
				Log.Error("file drop: over", e);
			}
			effect = (taken ? (1 & effect) : 0u);
			return 0;
		}

		public int DragLeave()
		{
			try
			{
				if (taken)
				{
					owner.Left?.Invoke();
				}
			}
			catch (Exception e)
			{
				Log.Error("file drop: leave", e);
			}
			taken = false;
			return 0;
		}

		public int Drop(IDataObject data, uint keys, long point, ref uint effect)
		{
			bool flag = taken;
			taken = false;
			effect = 0u;
			try
			{
				if (!flag)
				{
					return 0;
				}
				IReadOnlyList<string> readOnlyList = Paths(data);
				if (readOnlyList.Count == 0)
				{
					owner.Left?.Invoke();
					return 0;
				}
				effect = 1u;
				owner.Dropped?.Invoke(readOnlyList, Point(point));
			}
			catch (Exception e)
			{
				Log.Error("file drop: drop", e);
			}
			return 0;
		}
	}

	[ComImport]
	[Guid("00000122-0000-0000-C000-000000000046")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IDropTargetCom
	{
		[PreserveSig]
		int DragEnter([In][MarshalAs(UnmanagedType.Interface)] IDataObject data, uint keys, long point, ref uint effect);

		[PreserveSig]
		int DragOver(uint keys, long point, ref uint effect);

		[PreserveSig]
		int DragLeave();

		[PreserveSig]
		int Drop([In][MarshalAs(UnmanagedType.Interface)] IDataObject data, uint keys, long point, ref uint effect);
	}

	private readonly nint window;

	private readonly Target target;

	private bool registered;

	private bool oleStarted;

	private const uint DropEffectNone = 0u;

	private const uint DropEffectCopy = 1u;

	private const short CfHdrop = 15;

	public Func<(int X, int Y), bool>? Entered { get; set; }

	public Action<(int X, int Y)>? Moved { get; set; }

	public Action? Left { get; set; }

	public Action<IReadOnlyList<string>, (int X, int Y)>? Dropped { get; set; }

	public bool Ignoring { get; set; }

	public FileDrop(nint window)
	{
		this.window = window;
		target = new Target(this);
		int num = OleInitialize(0);
		if (num < 0)
		{
			Log.Warn($"file drop: OLE didn't start on this thread (0x{num:X8}): no drops");
			return;
		}
		oleStarted = true;
		num = RegisterDragDrop(window, target);
		if (num < 0)
		{
			Log.Warn($"file drop: the window didn't take drops (0x{num:X8})");
		}
		else
		{
			registered = true;
		}
	}

	public void Dispose()
	{
		if (registered)
		{
			RevokeDragDrop(window);
		}
		registered = false;
		if (oleStarted)
		{
			OleUninitialize();
		}
		oleStarted = false;
	}

	private static bool HasFiles(IDataObject data)
	{
		FORMATETC format = Format();
		try
		{
			return data.QueryGetData(ref format) == 0;
		}
		catch (COMException)
		{
			return false;
		}
	}

	private static FORMATETC Format()
	{
		return new FORMATETC
		{
			cfFormat = 15,
			dwAspect = DVASPECT.DVASPECT_CONTENT,
			lindex = -1,
			tymed = TYMED.TYMED_HGLOBAL
		};
	}

	public static IReadOnlyList<string> Paths(IDataObject data)
	{
		FORMATETC format = Format();
		List<string> list = new List<string>();
		STGMEDIUM medium = default(STGMEDIUM);
		try
		{
			data.GetData(ref format, out medium);
			nint unionmember = medium.unionmember;
			uint num = DragQueryFileW(unionmember, uint.MaxValue, null, 0u);
			for (uint num2 = 0u; num2 < num; num2++)
			{
				uint num3 = DragQueryFileW(unionmember, num2, null, 0u);
				if (num3 != 0)
				{
					char[] array = new char[num3 + 1];
					if (DragQueryFileW(unionmember, num2, array, num3 + 1) != 0)
					{
						list.Add(new string(array, 0, (int)num3));
					}
				}
			}
		}
		catch (COMException ex)
		{
			Log.Warn($"file drop: the files weren't read (0x{ex.HResult:X8})");
		}
		finally
		{
			if (medium.unionmember != 0 || medium.pUnkForRelease != null)
			{
				ReleaseStgMedium(ref medium);
			}
		}
		return list;
	}

	private static (int X, int Y) Point(long point)
	{
		return (X: (int)(point & 0xFFFFFFFFu), Y: (int)(point >> 32));
	}

	[DllImport("ole32.dll")]
	private static extern int OleInitialize(nint reserved);

	[DllImport("ole32.dll")]
	private static extern void OleUninitialize();

	[DllImport("ole32.dll")]
	private static extern int RegisterDragDrop(nint window, IDropTargetCom target);

	[DllImport("ole32.dll")]
	private static extern int RevokeDragDrop(nint window);

	[DllImport("ole32.dll")]
	private static extern void ReleaseStgMedium(ref STGMEDIUM medium);

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern uint DragQueryFileW(nint drop, uint index, [Out] char[]? file, uint length);
}
