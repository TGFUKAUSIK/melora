using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Melora.Platform;

public static class Credentials
{
	private struct CREDENTIAL
	{
		public uint Flags;

		public uint Type;

		public unsafe char* TargetName;

		public unsafe char* Comment;

		public long LastWritten;

		public uint CredentialBlobSize;

		public unsafe byte* CredentialBlob;

		public uint Persist;

		public uint AttributeCount;

		public nint Attributes;

		public unsafe char* TargetAlias;

		public unsafe char* UserName;
	}

	private const int CRED_TYPE_GENERIC = 1;

	private const int CRED_PERSIST_LOCAL_MACHINE = 2;

	private const int ERROR_NOT_FOUND = 1168;

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool CredRead(string target, uint type, uint flags, out CREDENTIAL* credential)
	{
		credential = default(CREDENTIAL*);
		int num;
		int lastSystemError;
		fixed (CREDENTIAL** _credential_native = &credential)
		{
			fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(target))
			{
				void* _target_native = ptr;
				Marshal.SetLastSystemError(0);
				num = __PInvoke((ushort*)_target_native, type, flags, _credential_native);
				lastSystemError = Marshal.GetLastSystemError();
			}
		}
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("advapi32.dll", EntryPoint = "CredReadW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(ushort* __target_native, uint __type_native, uint __flags_native, CREDENTIAL** __credential_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool CredWrite(CREDENTIAL* credential, uint flags)
	{
		Marshal.SetLastSystemError(0);
		int num = __PInvoke(credential, flags);
		int lastSystemError = Marshal.GetLastSystemError();
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("advapi32.dll", EntryPoint = "CredWriteW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(CREDENTIAL* __credential_native, uint __flags_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool CredDelete(string target, uint type, uint flags)
	{
		int num;
		int lastSystemError;
		fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(target))
		{
			void* _target_native = ptr;
			Marshal.SetLastSystemError(0);
			num = __PInvoke((ushort*)_target_native, type, flags);
			lastSystemError = Marshal.GetLastSystemError();
		}
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("advapi32.dll", EntryPoint = "CredDeleteW", ExactSpelling = true)]
		static extern unsafe int __PInvoke(ushort* __target_native, uint __type_native, uint __flags_native);
	}

	[DllImport("advapi32.dll", ExactSpelling = true)]
	private unsafe static extern void CredFree(void* buffer);

	private static string Target(string account)
	{
		return "Melora/license/" + account;
	}

	public unsafe static byte[]? Load(string account)
	{
		if (!CredRead(Target(account), 1u, 0u, out var credential))
		{
			int lastPInvokeError = Marshal.GetLastPInvokeError();
			if (lastPInvokeError != 1168)
			{
				throw new Win32Exception(lastPInvokeError);
			}
			return null;
		}
		try
		{
			return new ReadOnlySpan<byte>(credential->CredentialBlob, (int)credential->CredentialBlobSize).ToArray();
		}
		finally
		{
			CredFree(credential);
		}
	}

	public unsafe static void Save(string account, byte[] data)
	{
		fixed (char* targetName = Target(account))
		{
			fixed (char* userName = "Melora")
			{
				fixed (byte* array = data)
				{
					byte* credentialBlob = (byte*)((data != null && data.Length != 0) ? Unsafe.AsPointer(ref data[0]) : null);
					CREDENTIAL cREDENTIAL = new CREDENTIAL
					{
						Type = 1u,
						TargetName = targetName,
						UserName = userName,
						CredentialBlob = credentialBlob,
						CredentialBlobSize = (uint)data.Length,
						Persist = 2u
					};
					if (!CredWrite(&cREDENTIAL, 0u))
					{
						throw new Win32Exception(Marshal.GetLastPInvokeError());
					}
				}
			}
		}
	}

	public static void Remove(string account)
	{
		if (!CredDelete(Target(account), 1u, 0u))
		{
			int lastPInvokeError = Marshal.GetLastPInvokeError();
			if (lastPInvokeError != 1168)
			{
				throw new Win32Exception(lastPInvokeError);
			}
		}
	}
}
