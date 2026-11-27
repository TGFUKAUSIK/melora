using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Ipc;
using Melora.Platform;
using Melora.Settings;
using Windows.System;

namespace Melora.App;

public sealed class UiHost : IDisposable
{
	private readonly UiPipe pipe;

	private readonly Func<UiMessage> state;

	private Process? process;

	private bool startedAhead;

	private UiMessage? waiting;

	private readonly UiPrestart prestart = new UiPrestart();

	private DateTime askedAt;

	private string how = "";

	private bool firstShow;

	private readonly DispatcherQueue queue;

	private bool helloSeen;

	private bool helloSinceLaunch;

	private bool going;

	private UiMessage? lastShow;

	private long lastShowAt;

	private bool launching;

	private long launchMs;

	private DateTime helloAt;

	private bool disposed;

	public event Action<UiMessage>? Request;

	public event Action? Disconnected;

	public event Action<string>? Showing;

	public UiHost(DispatcherQueue queue, Func<UiMessage> state)
	{
		UiHost uiHost = this;
		this.state = state;
		this.queue = queue;
		pipe = UiPipe.Serve(delegate(Action a)
		{
			queue.TryEnqueue(delegate
			{
				Guard.Run("ui: a request", a);
			});
		});
		pipe.Received += Received;
		pipe.Disconnected += delegate
		{
			uiHost.prestart.Ended(Environment.TickCount64);
			uiHost.waiting = null;
			uiHost.helloSeen = (uiHost.going = false);
			uiHost.lastShow = null;
			uiHost.Disconnected?.Invoke();
		};
	}

	private void Received(UiMessage m)
	{
		Guard.Run((m.Type == "command") ? ("ui: command " + m.Name) : ("ui: " + m.Type), delegate
		{
			Handle(m);
		});
	}

	private void Handle(UiMessage m)
	{
		object obj;
		string value;
		string value2;
		switch (m.Type)
		{
		case "hello":
		{
			this.Request?.Invoke(m);
			if (waiting == null && how == "started by the click" && askedAt != default(DateTime))
			{
				AllowForeground();
			}
			pipe.Send(state());
			helloSeen = (helloSinceLaunch = true);
			going = false;
			if (askedAt != default(DateTime))
			{
				helloAt = DateTime.Now;
			}
			UiMessage uiMessage2 = waiting;
			if (uiMessage2 != null)
			{
				waiting = null;
				AllowForeground();
				Sent(uiMessage2);
			}
			break;
		}
		case "going":
		{
			going = true;
			helloSeen = false;
			UiMessage uiMessage = lastShow;
			if (uiMessage != null && Environment.TickCount64 - lastShowAt < 2000)
			{
				lastShow = null;
				Log.Info("ui: " + uiMessage.Name + " reached a MeloraUi on its way out; starting another");
				Start(uiMessage);
			}
			break;
		}
		case "shown":
			lastShow = null;
			if (!(askedAt != default(DateTime)))
			{
				break;
			}
			if (how == "started by the click")
			{
				double? ms = m.Ms;
				if (ms.HasValue)
				{
					double valueOrDefault = ms.GetValueOrDefault();
					obj = $", process up {valueOrDefault:F0} ms";
					goto IL_01da;
				}
			}
			obj = "";
			goto IL_01da;
		default:
			{
				this.Request?.Invoke(m);
				break;
			}
			IL_01da:
			value = (string)obj;
			value2 = ((how != "running" && how != "started ahead of it" && helloAt >= askedAt) ? $", Windows started its process in {launchMs} ms, its hello {(helloAt - askedAt).TotalMilliseconds:F0} ms after the click" : "");
			Log.Info($"ui: {m.Name} on screen {(DateTime.Now - askedAt).TotalMilliseconds:F0} ms after the click (MeloraUi {how}{value}{value2})");
			askedAt = default(DateTime);
			break;
		}
	}

	public void Show(string name, int[]? anchor = null, string? text = null)
	{
		Guard.Run("ui: showing", delegate
		{
			this.Showing?.Invoke(name);
		});
		askedAt = DateTime.Now;
		prestart.Used();
		UiMessage show = new UiMessage
		{
			Type = "show",
			Name = name,
			Anchor = anchor,
			Text = text
		};
		if (pipe.Connected && helloSeen && !going)
		{
			how = ((firstShow && startedAhead) ? "started ahead of it" : "running");
			firstShow = false;
			AllowForeground();
			Sent(show);
			return;
		}
		if (!going)
		{
			if (!launching)
			{
				Process process = this.process;
				if ((process == null || process.HasExited) && !pipe.Connected)
				{
					goto IL_0111;
				}
			}
			if (startedAhead)
			{
				waiting = show;
				how = "started ahead of it, still starting";
				firstShow = false;
			}
			return;
		}
		goto IL_0111;
		IL_0111:
		Start(show);
	}

	private void Sent(UiMessage show)
	{
		pipe.Send(show);
		lastShow = show;
		lastShowAt = Environment.TickCount64;
	}

	private void Start(UiMessage show)
	{
		string text = FindUi();
		if (text == null)
		{
			Log.Error("ui: MeloraUi.exe not found");
			return;
		}
		how = "started by the click";
		startedAhead = (firstShow = false);
		waiting = null;
		string[] obj = new string[6]
		{
			"--pipe ",
			UiPipe.OwnName,
			" --show ",
			show.Name,
			null,
			null
		};
		int[] anchor = show.Anchor;
		obj[4] = ((anchor != null) ? (" --anchor " + string.Join(',', anchor)) : "");
		string text2 = show.Text;
		obj[5] = ((text2 != null) ? (" --text " + text2) : "");
		string args = string.Concat(obj);
		Launch(text, args, ahead: false);
		going = false;
	}

	private void Launch(string exe, string args, bool ahead)
	{
		launching = true;
		process = null;
		helloSinceLaunch = false;
		long began = Environment.TickCount64;
		Task.Run(delegate
		{
			Process p = null;
			Exception error = null;
			try
			{
				p = Process.Start(new ProcessStartInfo(exe, args)
				{
					UseShellExecute = false
				}) ?? throw new InvalidOperationException("no process");
			}
			catch (Exception ex)
			{
				error = ex;
			}
			long ms = Environment.TickCount64 - began;
			if (!queue.TryEnqueue(delegate
			{
				Guard.Run("ui: MeloraUi started", delegate
				{
					Launched(p, error, ms, ahead);
				});
			}))
			{
				p?.Dispose();
			}
		});
	}

	private void Launched(Process? p, Exception? error, long ms, bool ahead)
	{
		launching = false;
		launchMs = ms;
		if (disposed)
		{
			return;
		}
		if (p == null)
		{
			Log.Error("ui: MeloraUi.exe didn't start", error);
			if (ahead)
			{
				prestart.Failed(Environment.TickCount64);
			}
			if (ahead)
			{
				UiMessage uiMessage = waiting;
				if (uiMessage != null)
				{
					waiting = null;
					Start(uiMessage);
					return;
				}
			}
			waiting = null;
			return;
		}
		process = p;
		string value = ((ms >= 1000) ? " (slow: Windows checking a new exe? antivirus, Smart App Control)" : "");
		Log.Info(ahead ? $"ui: started ahead of a click (the pointer on the tray icon), its process in {ms} ms{value}" : $"ui: MeloraUi started by the click, its process in {ms} ms{value}");
		try
		{
			p.EnableRaisingEvents = true;
			p.Exited += delegate
			{
				queue.TryEnqueue(delegate
				{
					Guard.Run("ui: MeloraUi ended", delegate
					{
						Ended(p);
					});
				});
			};
		}
		catch (InvalidOperationException)
		{
		}
	}

	private void Ended(Process p)
	{
		if (p == process && !helloSinceLaunch)
		{
			int value = 0;
			try
			{
				value = p.ExitCode;
			}
			catch (InvalidOperationException)
			{
			}
			Log.Warn($"ui: MeloraUi {p.Id} ended before it said hello (exit 0x{value:X8})");
			process = null;
			if (startedAhead)
			{
				prestart.Failed(Environment.TickCount64);
			}
			UiMessage uiMessage = waiting;
			if (uiMessage != null)
			{
				waiting = null;
				Start(uiMessage);
			}
		}
	}

	public void Prestart(bool mini)
	{
		if (!Performance.Current.StartUiAhead || launching || pipe.Connected)
		{
			return;
		}
		Process process = this.process;
		if ((process == null || process.HasExited) && prestart.MayStart(Environment.TickCount64))
		{
			string text = FindUi();
			if (text != null)
			{
				prestart.Started();
				startedAhead = (firstShow = true);
				waiting = null;
				Launch(text, "--pipe " + UiPipe.OwnName + " " + (mini ? "--prestart mini" : "--prestart"), ahead: true);
			}
		}
	}

	private void AllowForeground()
	{
		Process process = this.process;
		if (!Native.AllowSetForegroundWindow((process != null && !process.HasExited) ? process.Id : (-1)))
		{
			Log.Info("ui: no foreground right to hand on to MeloraUi (no click or key of the person's just now)");
		}
	}

	public void Tell(UiMessage m)
	{
		if (pipe.Connected)
		{
			pipe.Send(m);
		}
	}

	public void Publish()
	{
		if (pipe.Connected)
		{
			pipe.Send(state());
		}
	}

	private static string? FindUi()
	{
		string text = Path.Combine(AppContext.BaseDirectory, "MeloraUi.exe");
		if (File.Exists(text))
		{
			return text;
		}
		InlineArray11<string> buffer = default(InlineArray11<string>);
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 0) = AppContext.BaseDirectory;
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 1) = "..";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 2) = "..";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 3) = "..";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 4) = "..";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 5) = "Melora.Ui";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 6) = "bin";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 7) = "Release";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 8) = "net10.0-windows10.0.26100.0";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 9) = "win-x64";
		global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray11<string>, string>(ref buffer, 10) = "MeloraUi.exe";
		string fullPath = Path.GetFullPath(Path.Combine(global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray11<string>, string>(in buffer, 11)));
		if (!File.Exists(fullPath))
		{
			return null;
		}
		return fullPath;
	}

	public void Dispose()
	{
		disposed = true;
		pipe.Send(new UiMessage
		{
			Type = "bye"
		});
		pipe.Dispose();
	}
}
