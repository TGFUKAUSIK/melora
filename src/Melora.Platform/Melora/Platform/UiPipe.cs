using System;
using System.CodeDom.Compiler;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using Melora.Diagnostics;
using Melora.Ipc;

namespace Melora.Platform;

public sealed partial class UiPipe : IDisposable
{
	private sealed partial class Writer
	{
		private readonly Outbox outbox = new Outbox();

		private readonly SemaphoreSlim ready = new SemaphoreSlim(0, 1);

		private readonly ManualResetEventSlim idle = new ManualResetEventSlim(initialState: true);

		private readonly CancellationTokenSource stop = new CancellationTokenSource();

		private bool full;

		public Writer(Stream stream)
		{
			Writer writer = this;
			Task.Run(() => writer.Pump(stream));
		}

		public void Add(Outbox.Line line)
		{
			lock (outbox)
			{
				if (stop.IsCancellationRequested)
				{
					return;
				}
				idle.Reset();
				if (!outbox.Add(line) && !full)
				{
					full = true;
					Log.Warn($"ui pipe: the other end has stopped reading ({outbox.Count} lines wait); what comes now is dropped");
				}
			}
			try
			{
				ready.Release();
			}
			catch (SemaphoreFullException)
			{
			}
		}

		public void Flush(TimeSpan wait)
		{
			idle.Wait(wait);
		}

		public void Stop()
		{
			lock (outbox)
			{
				stop.Cancel();
				outbox.Clear();
				idle.Set();
			}
		}

		private async Task Pump(Stream stream)
		{
			UTF8Encoding utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
			try
			{
				while (true)
				{
					await ready.WaitAsync(stop.Token).ConfigureAwait(continueOnCapturedContext: false);
					while (true)
					{
						Outbox.Line line;
						lock (outbox)
						{
							if (!outbox.TryTake(out line))
							{
								int num = outbox.TakeDropped();
								if (num > 0)
								{
									Log.Info($"ui pipe: caught up ({num} older lines replaced or dropped)");
								}
								full = false;
								idle.Set();
								break;
							}
						}
						await stream.WriteAsync(utf8.GetBytes(line.Text + "\n"), stop.Token).ConfigureAwait(continueOnCapturedContext: false);
						await stream.FlushAsync(stop.Token).ConfigureAwait(continueOnCapturedContext: false);
					}
				}
			}
			catch (Exception ex) when (((ex is IOException || ex is OperationCanceledException || ex is ObjectDisposedException || ex is InvalidOperationException) ? 1 : 0) != 0)
			{
			}
			catch (Exception e)
			{
				Log.Error("ui pipe: writer", e);
			}
			Stop();
		}
	}

	private readonly Action<Action> post;

	private PipeStream? pipe;

	private Writer? writer;

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private const uint PROCESS_QUERY_LIMITED_INFORMATION = 4096u;

	private const uint TOKEN_QUERY = 8u;

	private static string Name => "Melora.UI." + (WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName);

	public bool Connected => pipe?.IsConnected ?? false;

	public static string OwnName => $"{Name}.{Environment.ProcessId}";

	public event Action<UiMessage>? Received;

	public event Action? Disconnected;

	private UiPipe(Action<Action> post)
	{
		this.post = post;
	}

	public static UiPipe Serve(Action<Action> post, string? name = null)
	{
		UiPipe uiPipe = new UiPipe(post);
		uiPipe.ServeLoop(name ?? OwnName);
		return uiPipe;
	}

	private async Task ServeLoop(string name)
	{
		int failures = 0;
		while (!stop.IsCancellationRequested)
		{
			NamedPipeServerStream server;
			try
			{
				PipeSecurity pipeSecurity = new PipeSecurity();
				pipeSecurity.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
				server = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.FirstPipeInstance, 0, 0, pipeSecurity);
				failures = 0;
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				int num = failures + 1;
				failures = num;
				int num2 = num;
				if ((num2 == 1 || num2 == 10) ? true : false)
				{
					Log.Warn($"ui pipe: can't open {name} ({ex.Message}); trying again");
				}
				try
				{
					await Task.Delay(TimeSpan.FromSeconds(Math.Min(30, failures)), stop.Token);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				continue;
			}
			try
			{
				try
				{
					await server.WaitForConnectionAsync(stop.Token);
					await Run(server);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch (Exception ex4)
				{
					Log.Warn("ui pipe: " + ex4.Message);
				}
			}
			finally
			{
				await server.DisposeAsync();
			}
		}
	}

	public static async Task<UiPipe> ConnectAsync(Action<Action> post, string name, int timeoutMs = 5000, Action<UiPipe>? hook = null)
	{
		UiPipe p = new UiPipe(post);
		NamedPipeClientStream client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
		try
		{
			await client.ConnectAsync(timeoutMs);
			using WindowsIdentity windowsIdentity = WindowsIdentity.GetCurrent();
			SecurityIdentifier securityIdentifier = ServedBy(client);
			if (securityIdentifier == null || securityIdentifier != windowsIdentity.User)
			{
				throw new UnauthorizedAccessException($"the pipe {name} is served by {securityIdentifier?.Value ?? "a process that can't be asked"}, not this user");
			}
		}
		catch
		{
			await client.DisposeAsync();
			throw;
		}
		hook?.Invoke(p);
		p.Run(client);
		return p;
	}

	private static SecurityIdentifier? ServedBy(NamedPipeClientStream client)
	{
		if (!GetNamedPipeServerProcessId(client.SafePipeHandle, out var id))
		{
			return null;
		}
		using SafeProcessHandle safeProcessHandle = OpenProcess(4096u, inherit: false, id);
		if (safeProcessHandle.IsInvalid || !OpenProcessToken(safeProcessHandle, 8u, out SafeAccessTokenHandle token))
		{
			return null;
		}
		using (token)
		{
			try
			{
				using WindowsIdentity windowsIdentity = new WindowsIdentity(token.DangerousGetHandle());
				return windowsIdentity.User;
			}
			catch (Exception ex) when (((ex is ArgumentException || ex is SecurityException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				return null;
			}
		}
	}

	[SkipLocalsInit]
	private static SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint id)
	{
		bool flag = false;
		int num = 0;
		SafeProcessHandle result = null;
		nint num2 = 0;
		SafeHandleMarshaller<SafeProcessHandle>.ManagedToUnmanagedOut managedToUnmanagedOut = new SafeHandleMarshaller<SafeProcessHandle>.ManagedToUnmanagedOut();
		int lastSystemError;
		try
		{
			num = (inherit ? 1 : 0);
			Marshal.SetLastSystemError(0);
			num2 = __PInvoke(access, num, id);
			lastSystemError = Marshal.GetLastSystemError();
			flag = true;
			managedToUnmanagedOut.FromUnmanaged(num2);
			result = managedToUnmanagedOut.ToManaged();
		}
		finally
		{
			if (flag)
			{
				managedToUnmanagedOut.Free();
			}
		}
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("kernel32.dll", EntryPoint = "OpenProcess", ExactSpelling = true)]
		static extern nint __PInvoke(uint __access_native, int __inherit_native, uint __id_native);
	}

	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static unsafe bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token)
	{
		bool flag = false;
		token = null;
		nint value = 0;
		bool result = false;
		SafeHandleMarshaller<SafeAccessTokenHandle>.ManagedToUnmanagedOut managedToUnmanagedOut = new SafeHandleMarshaller<SafeAccessTokenHandle>.ManagedToUnmanagedOut();
		SafeHandleMarshaller<SafeProcessHandle>.ManagedToUnmanagedIn managedToUnmanagedIn = default(SafeHandleMarshaller<SafeProcessHandle>.ManagedToUnmanagedIn);
		int lastSystemError;
		try
		{
			managedToUnmanagedIn.FromManaged(process);
			nint _process_native = managedToUnmanagedIn.ToUnmanaged();
			Marshal.SetLastSystemError(0);
			int num = __PInvoke(_process_native, access, &value);
			lastSystemError = Marshal.GetLastSystemError();
			flag = true;
			managedToUnmanagedOut.FromUnmanaged(value);
			result = num != 0;
			token = managedToUnmanagedOut.ToManaged();
		}
		finally
		{
			if (flag)
			{
				managedToUnmanagedOut.Free();
			}
			managedToUnmanagedIn.Free();
		}
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("advapi32.dll", EntryPoint = "OpenProcessToken", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __process_native, uint __access_native, nint* __token_native);
	}

	private async Task Run(PipeStream stream)
	{
		pipe = stream;
		Writer w = (writer = new Writer(stream));
		using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
		try
		{
			string text = default(string);
			while (true)
			{
				bool flag = !stop.IsCancellationRequested;
				if (flag)
				{
					text = await reader.ReadLineAsync(stop.Token);
					flag = text != null;
				}
				if (!flag)
				{
					break;
				}
				UiMessage m = UiMessage.FromLine(text);
				if (m != null)
				{
					post(delegate
					{
						Deliver(m);
					});
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is OperationCanceledException || ex is ObjectDisposedException) ? 1 : 0) != 0)
		{
		}
		writer = null;
		w.Stop();
		pipe = null;
		post(delegate
		{
			try
			{
				this.Disconnected?.Invoke();
			}
			catch (Exception e)
			{
				Log.Error("ui pipe: disconnected", e);
			}
		});
	}

	private void Deliver(UiMessage m)
	{
		try
		{
			this.Received?.Invoke(m);
		}
		catch (Exception ex)
		{
			Log.Error("ui pipe: " + m.Type + " " + m.Name, ex);
			string stackTrace = ex.StackTrace;
			if (stackTrace != null)
			{
				Log.Info(string.Join(" | ", from l in stackTrace.Split('\n').Take(6)
					select l.Trim()));
			}
		}
	}

	public int? ServerProcessId()
	{
		if (!(pipe is NamedPipeClientStream namedPipeClientStream))
		{
			return null;
		}
		try
		{
			uint id;
			return GetNamedPipeServerProcessId(namedPipeClientStream.SafePipeHandle, out id) ? new int?((int)id) : ((int?)null);
		}
		catch (ObjectDisposedException)
		{
			return null;
		}
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint id);

	public void Send(UiMessage m)
	{
		Writer writer = this.writer;
		if (writer == null)
		{
			return;
		}
		string type = m.Type;
		string text;
		if (!(type == "state"))
		{
			if (!(type == "peaks"))
			{
				goto IL_0046;
			}
			text = "peaks";
		}
		else
		{
			if (m.Artwork != null)
			{
				goto IL_0046;
			}
			text = "state";
		}
		goto IL_0048;
		IL_0048:
		string replaceable = text;
		writer.Add(new Outbox.Line(m.ToLine(), replaceable));
		return;
		IL_0046:
		text = null;
		goto IL_0048;
	}

	public void Flush(TimeSpan wait)
	{
		writer?.Flush(wait);
	}

	public void Dispose()
	{
		Flush(TimeSpan.FromMilliseconds(250L));
		stop.Cancel();
		writer?.Stop();
		pipe?.Dispose();
	}
}
