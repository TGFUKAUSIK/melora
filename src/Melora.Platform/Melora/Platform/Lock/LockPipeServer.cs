using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using Melora.Diagnostics;
using Melora.Lock;

namespace Melora.Platform.Lock;

public sealed class LockPipeServer : IDisposable
{
	public const string ProviderClsid = "{5B7B1E3A-4C2D-4E8F-9A61-2D3C4B5A6E7F}";

	private const string ProviderKey = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Authentication\\Credential Providers\\{5B7B1E3A-4C2D-4E8F-9A61-2D3C4B5A6E7F}";

	private readonly CancellationTokenSource stop = new CancellationTokenSource();

	private readonly List<NamedPipeServerStream> clients = new List<NamedPipeServerStream>();

	private readonly string name;

	private string songLine = LockPipe.Song(playing: false, "", "");

	private string coverLine = LockPipe.Cover(0, 0, null);

	private static readonly ConditionalWeakTable<NamedPipeServerStream, SemaphoreSlim> gates = new ConditionalWeakTable<NamedPipeServerStream, SemaphoreSlim>();

	public Action<string>? Command { get; set; }

	public static bool Installed()
	{
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Authentication\\Credential Providers\\{5B7B1E3A-4C2D-4E8F-9A61-2D3C4B5A6E7F}");
			return registryKey != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public LockPipeServer()
	{
		using WindowsIdentity windowsIdentity = WindowsIdentity.GetCurrent();
		name = LockPipe.PipeName(windowsIdentity.User.Value);
		NamedPipeServerStream ready = null;
		try
		{
			ready = Make(firstInstance: true);
		}
		catch (Exception ex) when (((ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			Log.Warn("lock tile pipe: the name was already taken (" + ex.Message + ") — the tile won't talk to another account's");
		}
		Accept(ready);
		Accept(null);
		Log.Info("lock tile pipe: \\\\.\\pipe\\" + name);
	}

	private NamedPipeServerStream Make(bool firstInstance = false)
	{
		PipeSecurity pipeSecurity = new PipeSecurity();
		using WindowsIdentity windowsIdentity = WindowsIdentity.GetCurrent();
		pipeSecurity.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
		pipeSecurity.AddAccessRule(new PipeAccessRule(windowsIdentity.User, PipeAccessRights.FullControl, AccessControlType.Allow));
		pipeSecurity.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
		PipeOptions options = (PipeOptions)(0x40000000 | (firstInstance ? 524288 : 0));
		return NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 4, PipeTransmissionMode.Byte, options, 0, 0, pipeSecurity);
	}

	private async Task Accept(NamedPipeServerStream? ready)
	{
		while (!stop.IsCancellationRequested)
		{
			NamedPipeServerStream pipe;
			try
			{
				pipe = ready ?? Make();
			}
			catch (Exception e)
			{
				Log.Error("lock tile pipe", e);
				break;
			}
			ready = null;
			try
			{
				await pipe.WaitForConnectionAsync(stop.Token);
			}
			catch (OperationCanceledException)
			{
				pipe.Dispose();
				break;
			}
			catch (IOException)
			{
				pipe.Dispose();
				continue;
			}
			lock (clients)
			{
				clients.Add(pipe);
			}
			await Write(pipe, songLine);
			await Write(pipe, coverLine);
			Read(pipe);
		}
	}

	private async Task Read(NamedPipeServerStream pipe)
	{
		try
		{
			using StreamReader reader = new StreamReader(pipe, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, 1024, leaveOpen: true);
			string text = default(string);
			while (true)
			{
				bool flag = !stop.IsCancellationRequested;
				if (flag)
				{
					text = await reader.ReadLineAsync(stop.Token);
					flag = text != null;
				}
				if (flag)
				{
					string text2 = LockPipe.Command(text);
					if (text2 != null)
					{
						Command?.Invoke(text2);
					}
					continue;
				}
				break;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is OperationCanceledException || ex is ObjectDisposedException) ? 1 : 0) != 0)
		{
		}
		lock (clients)
		{
			clients.Remove(pipe);
		}
		pipe.Dispose();
	}

	private static async Task Write(NamedPipeServerStream pipe, string line)
	{
		SemaphoreSlim gate = gates.GetValue(pipe, (NamedPipeServerStream _) => new SemaphoreSlim(1, 1));
		await gate.WaitAsync();
		try
		{
			byte[] array = LockPipe.Utf8Line(line);
			await pipe.WriteAsync(array);
			await pipe.FlushAsync();
		}
		catch (Exception ex) when (((ex is IOException || ex is ObjectDisposedException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
		}
		finally
		{
			gate.Release();
		}
	}

	public void Song(bool playing, string? title, string? artist)
	{
		string text = LockPipe.Song(playing, title, artist);
		if (!(text == songLine))
		{
			songLine = text;
			Broadcast(text);
		}
	}

	public void Cover(int side, byte[]? bgra)
	{
		coverLine = LockPipe.Cover(side, side, bgra);
		Broadcast(coverLine);
	}

	private void Broadcast(string line)
	{
		List<NamedPipeServerStream> list;
		lock (clients)
		{
			list = clients.ToList();
		}
		foreach (NamedPipeServerStream item in list)
		{
			Write(item, line);
		}
	}

	public void Dispose()
	{
		stop.Cancel();
		lock (clients)
		{
			foreach (NamedPipeServerStream client in clients)
			{
				client.Dispose();
			}
			clients.Clear();
		}
	}
}
