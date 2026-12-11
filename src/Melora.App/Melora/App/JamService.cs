using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Jam;
using Melora.Localization;
using Melora.Settings;
using Windows.System;

namespace Melora.App;

/// <summary>
/// Jam-lite: shared listening between Melora hosts on Windows. One host opens a
/// room (short code, fixed port); joiners connect and mirror the leader's play
/// state. Audio never travels - everyone plays the same track from their own
/// player, matched by title/artist; the leader's state (track, position,
/// playing) is broadcast and followers correct drift beyond 2 seconds.
/// The shared-YouTube room reuses the same transport with the leader as the
/// authority (like the reference web app's server): it holds the queue, the
/// current video and a position anchor; any member may send play/pause/seek/
/// skip/add/remove requests, the leader applies them in order and broadcasts
/// the new sync state to everyone. Each client plays YouTube in its own
/// embedded player and hard-seeks beyond ~2 s of drift, soft-correcting its
/// playback rate below that.
///
/// Transport is a minimal WebSocket (RFC 6455) over a raw TcpListener so there
/// are no package dependencies and no HttpListener URL reservations. All state
/// mutation is marshalled onto the host's DispatcherQueue; network threads only
/// read frames and enqueue handlers. Status is published through settings'
/// Other bag (the same channel the taskbar fuse flags use).
/// </summary>
internal sealed class JamService : IDisposable
{
	public sealed record Local(string Title, string Artist, string Album, double Duration, double Position, bool Playing);

	public const int Port = 53317;

	private sealed class Peer
	{
		public required TcpClient Client;
		public required NetworkStream Stream;
		public SemaphoreSlim SendLock = new SemaphoreSlim(1, 1);
		public string Name = "";
		public JamMessage? LastState;
		public JamMessage? LastYt;
	}

	private readonly DispatcherQueue queue;
	private readonly Func<Local> local;
	private readonly Action togglePlayPause;
	private readonly Action<double> seek;
	private readonly Func<MeloraSettings> settings;
	private readonly Action publish;
	private readonly DispatcherQueueTimer poll;
	private readonly CancellationTokenSource cts = new CancellationTokenSource();

	private TcpListener? listener;
	private readonly List<Peer> peers = new List<Peer>();
	private TcpClient? client;
	private NetworkStream? clientStream;
	private readonly SemaphoreSlim clientSendLock = new SemaphoreSlim(1, 1);

	private bool hosting;
	private volatile bool joining;
	private volatile bool noReconnect;
	private string? roomCode;
	private string? joinAddress;
	private string? joinCode;
	private long reconnectAtTick;

	private UdpClient? beacon;

	private long lastBeaconTick;

	private JamMessage? lastRemote;
	private string lastStatus = "";
	private string lastSentKey = "";
	private bool lastSentPlaying;
	private long lastSentTick;
	private long lastSeekTick;
	private int seq;

	private readonly List<JamTrack> queueItems = new List<JamTrack>();
	private int queueIndex = -1;
	private readonly HashSet<Peer> votes = new HashSet<Peer>();
	private string leaderName = "";

	// Shared YouTube room (the leader is the authority, like the reference web
	// app's server): queue + current video + an anchor (position at anchorMs)
	// everyone extrapolates from. Any member may send controls; the leader
	// applies them in order and broadcasts the new sync state to all.
	private bool ytMode;
	private readonly List<JamYtItem> ytQueue = new List<JamYtItem>();
	private int ytIndex = -1;
	private bool ytPlaying;
	private double ytAnchorPos;
	private long ytAnchorMs;
	private int ytVersion;
	private long lastYtBroadcastTick;
	private JamMessage? lastYtSync;
	private JamMessage? ownYtReport;

	public JamService(DispatcherQueue queue, Func<Local> local, Action togglePlayPause, Action<double> seek, Func<MeloraSettings> settings, Action publish)
	{
		this.queue = queue;
		this.local = local;
		this.togglePlayPause = togglePlayPause;
		this.seek = seek;
		this.settings = settings;
		this.publish = publish;
		poll = queue.CreateTimer();
		poll.Interval = TimeSpan.FromSeconds(1);
		poll.IsRepeating = true;
		poll.Tick += delegate { Guard.Run("jam poll", Poll); };
		poll.Start();
		ClearPublished();
	}

	public void Host()
	{
		if (hosting || joining)
		{
			return;
		}
		try
		{
			roomCode = NewCode();
			listener = new TcpListener(IPAddress.Any, Port);
			listener.Start();
			beacon = new UdpClient();
			beacon.EnableBroadcast = true;
			lastBeaconTick = 0;
			hosting = true;
			Task.Run(AcceptLoop);
			SetStatus(Strings.Format("Jam.Hosting", roomCode));
			PublishJam();
			Log.Info($"jam: room {roomCode} open on port {Port}");
		}
		catch (Exception e)
		{
			Log.Warn("jam: couldn't open the room: " + e.Message);
			SetStatus(Strings.Get("Jam.ConnectFailed"));
			PublishJam();
		}
	}

	public void Join(string addressAndCode)
	{
		if (hosting)
		{
			Leave();
		}
		string trimmed = (addressAndCode ?? "").Trim();
		string[] parts = trimmed.Split('|');
		if (parts.Length == 2 && parts[0].Trim().Length > 0 && parts[1].Trim().Length > 0)
		{
			// Explicit "ip[:port]|code" (used by the loopback self-test).
			joinAddress = parts[0].Trim();
			joinCode = parts[1].Trim().ToUpperInvariant();
			joining = true;
			noReconnect = false;
			reconnectAtTick = 0;
			Task.Run(() => Connect(joinAddress, joinCode));
			SetStatus(Strings.Get("Jam.Connecting"));
			PublishJam();
			return;
		}
		if (trimmed.Length == 0)
		{
			SetStatus(Strings.Get("Jam.ConnectFailed"));
			PublishJam();
			return;
		}
		// Code only: find the host by its LAN discovery beacon (see Poll).
		joinAddress = null;
		joinCode = trimmed.ToUpperInvariant();
		joining = true;
		noReconnect = false;
		reconnectAtTick = 0;
		Task.Run(() => ConnectByDiscovery(joinCode));
		SetStatus(Strings.Get("Jam.Connecting"));
		PublishJam();
	}

	public void Leave()
	{
		noReconnect = true;
		hosting = false;
		joining = false;
		roomCode = null;
		joinAddress = null;
		joinCode = null;
		lastRemote = null;
		queueItems.Clear();
		queueIndex = -1;
		ytMode = false;
		ytQueue.Clear();
		ytIndex = -1;
		ytPlaying = false;
		ytAnchorPos = 0;
		ytAnchorMs = 0;
		lastYtSync = null;
		ownYtReport = null;
		try
		{
			listener?.Stop();
		}
		catch (Exception)
		{
		}
		listener = null;
		try { beacon?.Dispose(); } catch (Exception) { }
		beacon = null;
		foreach (Peer peer in peers)
		{
			try
			{
				SendAsync(peer, new JamMessage { T = "leave" }).GetAwaiter().GetResult();
			}
			catch (Exception)
			{
			}
			try { peer.Client.Close(); } catch (Exception) { }
		}
		peers.Clear();
		try { client?.Close(); } catch (Exception) { }
		client = null;
		clientStream = null;
		SetStatus(Strings.Get("Jam.Left"));
		PublishJam();
	}

	public void QueueAddCurrent()
	{
		if (!hosting)
		{
			return;
		}
		Local now = local();
		if (string.IsNullOrWhiteSpace(now.Title))
		{
			return;
		}
		queueItems.Add(new JamTrack { Title = now.Title, Artist = now.Artist, Album = now.Album, Duration = now.Duration });
		if (queueIndex < 0)
		{
			queueIndex = queueItems.Count - 1;
		}
		BroadcastQueue();
		PublishJam();
	}

	public void QueueNext()
	{
		if (!hosting || queueItems.Count == 0)
		{
			return;
		}
		queueIndex = Math.Min(queueIndex + 1, queueItems.Count - 1);
		votes.Clear();
		BroadcastQueue();
		PublishJam();
	}

	public void Vote()
	{
		if (joining)
		{
			_ = SendToClientAsync(new JamMessage { T = "vote" });
		}
	}

	public bool YtModeActive => ytMode;

	/// <summary>While the shared-YouTube player is open, the SMTC mirror pauses
	/// (two players must not drive each other) and followers ask the leader
	/// for the current room sync.</summary>
	public void SetYtMode(bool on)
	{
		ytMode = on;
		if (on)
		{
			if (hosting)
			{
				BroadcastYtSync();
			}
			else if (joining)
			{
				_ = SendToClientAsync(new JamMessage { T = "yt", Action = "hello" });
			}
		}
		PublishJam();
	}

	/// <summary>Control request from this person's player window: play, pause,
	/// seek, add, remove, next, prev, jump, ended. The leader applies it at
	/// once and broadcasts the resulting sync to everyone (sender included);
	/// a follower sends it up and gets the same broadcast back.</summary>
	public void YtControl(string action, string? videoId, string? title, double duration, int index, double position)
	{
		if (hosting)
		{
			ApplyYtControl(action, videoId, title, duration, index, position, Environment.MachineName);
			BroadcastYtSync();
			PublishJam();
		}
		else if (joining)
		{
			_ = SendToClientAsync(new JamMessage { T = "yt", Action = action, VideoId = videoId, Title = title, Dur = duration, Index = index, Position = position });
		}
	}

	/// <summary>Player heartbeat (about once a second): where this client's
	/// YouTube player is right now, plus title/duration metadata.</summary>
	public void YtReport(string? videoId, double position, bool playing, double duration, string? title)
	{
		JamMessage report = new JamMessage
		{
			T = "yt",
			Action = "report",
			VideoId = videoId,
			Position = position,
			Playing = playing,
			Dur = duration,
			Title = title,
			SentAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
		};
		ownYtReport = report;
		if (hosting)
		{
			HandleYtReport(null, report);
		}
		else if (joining)
		{
			_ = SendToClientAsync(report);
		}
	}

	private string? CurrentYtId()
	{
		return (ytIndex >= 0 && ytIndex < ytQueue.Count) ? ytQueue[ytIndex].VideoId : null;
	}

	private static bool IsYtId(string id)
	{
		if (id.Length != 11)
		{
			return false;
		}
		foreach (char c in id)
		{
			if (!(char.IsLetterOrDigit(c) || c == '-' || c == '_'))
			{
				return false;
			}
		}
		return true;
	}

	private bool UpdateYtMeta(string? videoId, string? title, double duration)
	{
		if (string.IsNullOrEmpty(videoId))
		{
			return false;
		}
		bool changed = false;
		foreach (JamYtItem item in ytQueue)
		{
			if (item.VideoId == videoId)
			{
				if (!string.IsNullOrWhiteSpace(title) && item.Title != title.Trim())
				{
					item.Title = title.Trim();
					changed = true;
				}
				if (duration > 0 && Math.Abs(item.Duration - duration) > 0.5)
				{
					item.Duration = duration;
					changed = true;
				}
			}
		}
		return changed;
	}

	private void ApplyYtControl(string? action, string? videoId, string? title, double duration, int index, double position, string addedBy)
	{
		long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		switch (action)
		{
		case "add":
		{
			string id = (videoId ?? "").Trim();
			if (!IsYtId(id))
			{
				return;
			}
			ytQueue.Add(new JamYtItem { VideoId = id, Title = string.IsNullOrWhiteSpace(title) ? id : title.Trim(), Duration = duration, AddedBy = addedBy });
			if (ytIndex < 0)
			{
				ytIndex = 0;
				ytPlaying = true;
				ytAnchorPos = 0;
				ytAnchorMs = nowMs;
			}
			break;
		}
		case "remove":
			if (index < 0 || index >= ytQueue.Count)
			{
				return;
			}
			ytQueue.RemoveAt(index);
			if (ytQueue.Count == 0)
			{
				ytIndex = -1;
				ytPlaying = false;
				ytAnchorPos = 0;
				ytAnchorMs = nowMs;
			}
			else if (index < ytIndex)
			{
				ytIndex--;
			}
			else if (index == ytIndex)
			{
				ytIndex = Math.Min(index, ytQueue.Count - 1);
				ytAnchorPos = 0;
				ytAnchorMs = nowMs;
			}
			break;
		case "next":
		case "ended":
			if (ytQueue.Count == 0)
			{
				return;
			}
			if (ytIndex + 1 < ytQueue.Count)
			{
				ytIndex++;
				ytAnchorPos = 0;
				ytAnchorMs = nowMs;
				ytPlaying = true;
			}
			else
			{
				ytPlaying = false;
				ytAnchorMs = nowMs;
			}
			break;
		case "prev":
			if (ytIndex <= 0)
			{
				return;
			}
			ytIndex--;
			ytAnchorPos = 0;
			ytAnchorMs = nowMs;
			ytPlaying = true;
			break;
		case "jump":
			if (index < 0 || index >= ytQueue.Count)
			{
				return;
			}
			ytIndex = index;
			ytAnchorPos = 0;
			ytAnchorMs = nowMs;
			ytPlaying = true;
			break;
		case "play":
			ytPlaying = true;
			ytAnchorPos = Math.Max(0.0, position);
			ytAnchorMs = nowMs;
			break;
		case "pause":
			ytPlaying = false;
			ytAnchorPos = Math.Max(0.0, position);
			ytAnchorMs = nowMs;
			break;
		case "seek":
			ytAnchorPos = Math.Max(0.0, position);
			ytAnchorMs = nowMs;
			break;
		case "meta":
			UpdateYtMeta(videoId, title, duration);
			break;
		default:
			return;
		}
		ytVersion++;
	}

	private void HandleYtReport(Peer? peer, JamMessage report)
	{
		bool metaChanged = UpdateYtMeta(report.VideoId, report.Title, report.Dur);
		if (peer == null)
		{
			// The leader's own player is the clock everyone extrapolates from:
			// if it has drifted from the anchor (buffering stall, afk tab),
			// re-anchor to it so the room follows the sound, not the model.
			string? currentId = CurrentYtId();
			bool reanchored = false;
			if (currentId != null && report.VideoId == currentId && report.Playing == ytPlaying)
			{
				long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
				double target = ytPlaying ? ytAnchorPos + Math.Max(0.0, (nowMs - ytAnchorMs) / 1000.0) : ytAnchorPos;
				if (Math.Abs(report.Position - target) > 1.5)
				{
					ytAnchorPos = Math.Max(0.0, report.Position);
					ytAnchorMs = nowMs;
					ytVersion++;
					reanchored = true;
				}
			}
			if (reanchored || metaChanged)
			{
				BroadcastYtSync();
			}
		}
		else if (metaChanged)
		{
			BroadcastYtSync();
		}
		PublishJam();
	}

	private JamMessage YtSyncMessage()
	{
		return new JamMessage
		{
			T = "yt",
			Action = "sync",
			VideoId = CurrentYtId(),
			Index = ytIndex,
			Position = ytAnchorPos,
			Playing = ytPlaying,
			SentAt = ytAnchorMs,
			YtVersion = ytVersion,
			YtItems = ytQueue.ToArray()
		};
	}

	private void BroadcastYtSync()
	{
		lastYtBroadcastTick = Environment.TickCount64;
		JamMessage msg = YtSyncMessage();
		List<Peer> snapshot;
		lock (peers)
		{
			snapshot = new List<Peer>(peers);
		}
		foreach (Peer peer in snapshot)
		{
			_ = SendAsync(peer, msg);
		}
	}

	private string YtViewJson()
	{
		try
		{
			return JsonSerializer.Serialize(new
			{
				version = ytVersion,
				videoId = CurrentYtId(),
				index = ytIndex,
				playing = ytPlaying,
				anchorPos = ytAnchorPos,
				anchorMs = ytAnchorMs,
				items = ytQueue.Select(item => new { videoId = item.VideoId, title = item.Title, duration = item.Duration, addedBy = item.AddedBy }).ToArray()
			});
		}
		catch (Exception)
		{
			return "{}";
		}
	}

	private void HandlePeerMessage(Peer peer, JamMessage msg)
	{
		if (msg.T == "state")
		{
			peer.LastState = msg;
			PublishJam();
		}
		else if (msg.T == "vote")
		{
			votes.Add(peer);
			List<Peer> snapshot;
			lock (peers)
			{
				snapshot = new List<Peer>(peers);
			}
			if (snapshot.Count > 0 && votes.Count >= snapshot.Count && queueItems.Count > 0 && queueIndex < queueItems.Count - 1)
			{
				QueueNext();
			}
			else
			{
				PublishJam();
			}
		}
		else if (msg.T == "yt")
		{
			if (msg.Action == "report")
			{
				peer.LastYt = msg;
				HandleYtReport(peer, msg);
			}
			else if (msg.Action == "hello")
			{
				_ = SendAsync(peer, YtSyncMessage());
			}
			else if (hosting)
			{
				ApplyYtControl(msg.Action, msg.VideoId, msg.Title, msg.Dur, msg.Index, msg.Position, peer.Name.Length > 0 ? peer.Name : "Someone");
				BroadcastYtSync();
				PublishJam();
			}
		}
	}

	private void Poll()
	{
		long nowTick = Environment.TickCount64;
		if (hosting)
		{
			if (beacon != null && roomCode != null && nowTick - lastBeaconTick >= 2000)
			{
				lastBeaconTick = nowTick;
				SendBeacon(roomCode);
			}
			if (!ytMode)
			{
				Local now = local();
				string key = JamSync.KeyOf(now.Title, now.Artist);
				bool changed = key != lastSentKey || now.Playing != lastSentPlaying;
				bool heartbeat = now.Playing && nowTick - lastSentTick >= 2000;
				if (changed || heartbeat)
				{
					if (key != lastSentKey)
					{
						votes.Clear();
					}
					lastSentKey = key;
					lastSentPlaying = now.Playing;
					lastSentTick = nowTick;
					BroadcastState(now);
				}
			}
			else if (ytPlaying && nowTick - lastYtBroadcastTick >= 15000)
			{
				// Keep stragglers honest: re-send the room anchor now and then.
				BroadcastYtSync();
			}
			return;
		}
		if (!joining)
		{
			return;
		}
		if (clientStream == null)
		{
			if (joinAddress != null && nowTick >= reconnectAtTick)
			{
				reconnectAtTick = nowTick + 5000;
				Task.Run(() => Connect(joinAddress, joinCode ?? ""));
			}
			return;
		}
		if (ytMode)
		{
			// The YouTube player drives sync while it is open; the SMTC mirror
			// must not seek/toggle the person's music app behind it.
			return;
		}
		Local localNow = local();
		string localKey = JamSync.KeyOf(localNow.Title, localNow.Artist);
		bool localChanged = localKey != lastSentKey || localNow.Playing != lastSentPlaying;
		bool localHeartbeat = localNow.Playing && nowTick - lastSentTick >= 4000;
		if (localChanged || localHeartbeat)
		{
			lastSentKey = localKey;
			lastSentPlaying = localNow.Playing;
			lastSentTick = nowTick;
			Task.Run(() => SendClientState(localNow));
		}
		if (lastRemote != null)
		{
			ApplyRemote(localNow);
		}
	}

	private void ApplyRemote(Local localNow)
	{
		JamMessage remote = lastRemote!;
		long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		JamAction action = JamSync.Decide(JamSync.KeyOf(localNow.Title, localNow.Artist), localNow.Position, localNow.Playing, remote, nowMs, mirrorPlayPause: true);
		switch (action.Kind)
		{
		case JamActionKind.Play:
		case JamActionKind.Pause:
			togglePlayPause();
			SetStatus(Strings.Get("Jam.Syncing"));
			break;
		case JamActionKind.Seek:
			if (Environment.TickCount64 - lastSeekTick >= 3000)
			{
				lastSeekTick = Environment.TickCount64;
				seek(action.Seconds);
			}
			SetStatus(Strings.Get("Jam.Syncing"));
			break;
		case JamActionKind.Mismatch:
			if (remote.Track != null)
			{
				SetStatus(Strings.Format("Jam.WaitingTrack", remote.Track.Title, remote.Track.Artist));
			}
			break;
		default:
			SetStatus(Strings.Get("Jam.Syncing"));
			break;
		}
		PublishJam();
	}

	private JamMessage StateMessage(Local now)
	{
		return new JamMessage
		{
			T = "state",
			Track = new JamTrack { Title = now.Title, Artist = now.Artist, Album = now.Album, Duration = now.Duration },
			Position = now.Position,
			Playing = now.Playing,
			SentAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
			Seq = ++seq
		};
	}

	private void SendClientState(Local now)
	{
		JamMessage msg = StateMessage(now);
		_ = SendToClientAsync(msg);
	}

	private async Task AcceptLoop()
	{
		try
		{
			while (!cts.IsCancellationRequested)
			{
				TcpClient tcp = await listener!.AcceptTcpClientAsync(cts.Token);
				_ = Task.Run(() => HandlePeerAsync(tcp));
			}
		}
		catch (Exception)
		{
		}
	}

	private async Task HandlePeerAsync(TcpClient tcp)
	{
		Peer? peer = null;
		try
		{
			NetworkStream stream = tcp.GetStream();
			if (!await ServerHandshakeAsync(stream, cts.Token))
			{
				tcp.Close();
				return;
			}
			(string? text, bool ok) = await ReadTextFrameAsync(stream, cts.Token);
			JamMessage? hello = ok ? Parse(text) : null;
			if (hello == null || hello.T != "hello" || !string.Equals(hello.Code ?? "", roomCode ?? "", StringComparison.OrdinalIgnoreCase))
			{
				await SendFrameAsync(stream, new SemaphoreSlim(1, 1), Serialize(new JamMessage { T = "error", Message = Strings.Get("Jam.BadCode") }), mask: false, cts.Token);
				tcp.Close();
				return;
			}
			peer = new Peer { Client = tcp, Stream = stream, Name = hello.Name ?? "" };
			lock (peers)
			{
				peers.Add(peer);
			}
			await SendAsync(peer, new JamMessage { T = "welcome", Name = Environment.MachineName });
			Local now = local();
			await SendAsync(peer, StateMessage(now));
			await SendAsync(peer, QueueMessage());
			await SendAsync(peer, YtSyncMessage());
			Enqueue(delegate
			{
				SetStatus(Strings.Format("Jam.Hosting", roomCode ?? ""));
				PublishJam();
			});
			while (!cts.IsCancellationRequested)
			{
				(text, ok) = await ReadTextFrameAsync(stream, cts.Token);
				if (!ok)
				{
					break;
				}
				JamMessage? msg = Parse(text);
				if (msg == null)
				{
					continue;
				}
				if (msg.T == "leave")
				{
					break;
				}
				Peer capturedPeer = peer;
				JamMessage capturedMsg = msg;
				Enqueue(delegate { HandlePeerMessage(capturedPeer, capturedMsg); });
			}
		}
		catch (Exception)
		{
		}
		finally
		{
			if (peer != null)
			{
				lock (peers)
				{
					peers.Remove(peer);
				}
			}
			try { tcp.Close(); } catch (Exception) { }
		}
	}

	private void SendBeacon(string code)
	{
		try
		{
			UdpClient? sender = beacon;
			if (sender == null)
			{
				return;
			}
			byte[] payload = Encoding.UTF8.GetBytes($"MELORA-JAM1|{code}|{Environment.MachineName}|{Port}");
			_ = sender.SendAsync(payload, new IPEndPoint(IPAddress.Broadcast, 53318));
		}
		catch (Exception)
		{
		}
	}

	// Code-only join: listen for the host's LAN broadcast beacon matching the
	// typed code, then connect to the sender. Four seconds, then give up.
	private async Task ConnectByDiscovery(string code)
	{
		try
		{
			using UdpClient udp = new UdpClient();
			udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
			udp.Client.Bind(new IPEndPoint(IPAddress.Any, 53318));
			using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
			timeout.CancelAfter(TimeSpan.FromSeconds(4));
			while (joining && !cts.IsCancellationRequested)
			{
				UdpReceiveResult result = await udp.ReceiveAsync(timeout.Token);
				string[] parts = Encoding.UTF8.GetString(result.Buffer).Split('|');
				if (parts.Length >= 4 && parts[0] == "MELORA-JAM1" && string.Equals(parts[1].Trim(), code, StringComparison.OrdinalIgnoreCase))
				{
					string ip = ((IPEndPoint)result.RemoteEndPoint).Address.ToString();
					int port = int.TryParse(parts[3].Trim(), out int parsed) ? parsed : Port;
					joinAddress = ip + ":" + port;
					await Connect(joinAddress, code);
					return;
				}
			}
		}
		catch (Exception)
		{
		}
		if (joining && !noReconnect)
		{
			Enqueue(delegate
			{
				joining = false;
				SetStatus(Strings.Get("Jam.ConnectFailed"));
				PublishJam();
			});
		}
	}

	private async Task Connect(string address, string code)
	{
		try
		{
			string host = address;
			int port = Port;
			int colon = address.LastIndexOf(':');
			if (colon > 0 && int.TryParse(address.Substring(colon + 1), out int parsed) && parsed > 0 && parsed < 65536)
			{
				host = address.Substring(0, colon);
				port = parsed;
			}
			TcpClient tcp = new TcpClient();
			using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
			{
				await tcp.ConnectAsync(host, port, timeout.Token);
			}
			NetworkStream stream = tcp.GetStream();
			if (!await ClientHandshakeAsync(stream, cts.Token))
			{
				tcp.Close();
				throw new IOException("handshake failed");
			}
			client = tcp;
			clientStream = stream;
			await SendToClientAsync(new JamMessage { T = "hello", Code = code, Name = Environment.MachineName });
			while (!cts.IsCancellationRequested && joining)
			{
				(string? text, bool ok) = await ReadTextFrameAsync(stream, cts.Token);
				if (!ok)
				{
					break;
				}
				JamMessage? msg = Parse(text);
				if (msg == null)
				{
					continue;
				}
				if (msg.T == "error")
				{
					// Mark before the queued handler runs, so the disconnect path
					// below doesn't overwrite the error status with "connecting".
					noReconnect = true;
				}
				Enqueue(delegate { HandleClientMessage(msg); });
			}
		}
		catch (Exception e)
		{
			Log.Info("jam: connection ended: " + e.Message);
		}
		finally
		{
			try { client?.Close(); } catch (Exception) { }
			client = null;
			clientStream = null;
			if (joining && !noReconnect)
			{
				Enqueue(delegate
				{
					SetStatus(Strings.Get("Jam.Connecting"));
					PublishJam();
				});
			}
		}
	}

	private void HandleClientMessage(JamMessage msg)
	{
		switch (msg.T)
		{
		case "welcome":
			leaderName = msg.Name ?? "Host";
			SetStatus(Strings.Get("Jam.Joined"));
			break;
		case "state":
			lastRemote = msg;
			break;
		case "queue":
			if (msg.Items != null)
			{
				queueItems.Clear();
				queueItems.AddRange(msg.Items);
				queueIndex = msg.Index;
			}
			break;
		case "yt":
			if (msg.Action == "sync")
			{
				lastYtSync = msg;
				if (msg.YtItems != null)
				{
					ytQueue.Clear();
					ytQueue.AddRange(msg.YtItems);
				}
				ytIndex = msg.Index;
				ytPlaying = msg.Playing;
				ytAnchorPos = msg.Position;
				ytAnchorMs = msg.SentAt;
				ytVersion = msg.YtVersion;
			}
			break;
		case "error":
			SetStatus(msg.Message ?? Strings.Get("Jam.BadCode"));
			noReconnect = true;
			joining = false;
			try { client?.Close(); } catch (Exception) { }
			client = null;
			clientStream = null;
			break;
		case "leave":
			SetStatus(Strings.Get("Jam.Left"));
			break;
		}
		PublishJam();
	}

	private JamMessage QueueMessage()
	{
		return new JamMessage { T = "queue", Items = queueItems.ToArray(), Index = queueIndex };
	}

	private void BroadcastQueue()
	{
		JamMessage msg = QueueMessage();
		List<Peer> snapshot;
		lock (peers)
		{
			snapshot = new List<Peer>(peers);
		}
		foreach (Peer peer in snapshot)
		{
			_ = SendAsync(peer, msg);
		}
	}

	private void BroadcastState(Local now)
	{
		JamMessage msg = StateMessage(now);
		List<Peer> snapshot;
		lock (peers)
		{
			snapshot = new List<Peer>(peers);
		}
		foreach (Peer peer in snapshot)
		{
			_ = SendAsync(peer, msg);
		}
	}

	private async Task SendAsync(Peer peer, JamMessage msg)
	{
		try
		{
			await SendFrameAsync(peer.Stream, peer.SendLock, Serialize(msg), mask: false, cts.Token);
		}
		catch (Exception)
		{
		}
	}

	private async Task SendToClientAsync(JamMessage msg)
	{
		NetworkStream? stream = clientStream;
		if (stream == null)
		{
			return;
		}
		try
		{
			await SendFrameAsync(stream, clientSendLock, Serialize(msg), mask: true, cts.Token);
		}
		catch (Exception)
		{
		}
	}

	private void SetStatus(string text)
	{
		if (text == lastStatus)
		{
			return;
		}
		lastStatus = text;
	}

	private void PublishJam()
	{
		try
		{
			MeloraSettings current = settings();
			current.Other ??= new Dictionary<string, JsonElement>();
			current.Other["jamStatus"] = JsonSerializer.SerializeToElement(lastStatus);
			current.Other["jamRole"] = JsonSerializer.SerializeToElement(hosting ? "leader" : (joining ? "follower" : ""));
			StringBuilder sb = new StringBuilder();
			foreach (JamTrack item in queueItems)
			{
				if (sb.Length > 0)
				{
					sb.Append('\n');
				}
				sb.Append(item.Title).Append(" — ").Append(item.Artist);
			}
			current.Other["jamQueue"] = JsonSerializer.SerializeToElement(sb.ToString());
			current.Other["jamQueueIndex"] = JsonSerializer.SerializeToElement(queueIndex);
			current.Other["jamMembers"] = JsonSerializer.SerializeToElement(MembersText());
			current.Other["jamVotes"] = JsonSerializer.SerializeToElement(votes.Count);
			current.Other["jamYt"] = JsonSerializer.SerializeToElement(YtViewJson());
			current.Other["jamYtMode"] = JsonSerializer.SerializeToElement(ytMode ? 1 : 0);
		}
		catch (Exception)
		{
		}
		publish();
	}

	private string MembersText()
	{
		StringBuilder sb = new StringBuilder();
		if (hosting)
		{
			sb.Append(Environment.MachineName).Append(" (host)");
			Local? now = null;
			try
			{
				now = local();
			}
			catch (Exception)
			{
			}
			List<Peer> snapshot;
			lock (peers)
			{
				snapshot = new List<Peer>(peers);
			}
			foreach (Peer peer in snapshot)
			{
				sb.Append('\n').Append(peer.Name.Length > 0 ? peer.Name : "Someone").Append(ytMode ? YtPeerSuffix(peer) : PeerSuffix(peer, now));
			}
		}
		else if (joining)
		{
			sb.Append(leaderName.Length > 0 ? leaderName : "Host").Append(" (host)\n").Append(Environment.MachineName).Append(" (you)");
		}
		return sb.ToString();
	}

	private string YtPeerSuffix(Peer peer)
	{
		JamMessage? report = peer.LastYt;
		if (report == null)
		{
			return " · " + Strings.Get("Jam.PeerConnecting");
		}
		string? currentId = CurrentYtId();
		if (currentId != null && report.VideoId != currentId)
		{
			return " · " + Strings.Get("Jam.YtWaiting");
		}
		if (report.Playing != ytPlaying)
		{
			return " · " + Strings.Get("Jam.PausedPeer");
		}
		long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		double target = ytPlaying ? ytAnchorPos + Math.Max(0.0, (nowMs - ytAnchorMs) / 1000.0) : ytAnchorPos;
		double drift = Math.Abs(target - report.Position);
		return drift > 2.0 ? " · " + Strings.Format("Jam.DriftN", drift) : " · " + Strings.Get("Jam.InSync");
	}

	private string PeerSuffix(Peer peer, Local? now)
	{
		JamMessage? state = peer.LastState;
		if (state == null || state.Track == null)
		{
			return " · " + Strings.Get("Jam.PeerConnecting");
		}
		if (now == null)
		{
			return "";
		}
		if (JamSync.KeyOf(state.Track.Title, state.Track.Artist) != JamSync.KeyOf(now.Title, now.Artist))
		{
			return " · " + Strings.Format("Jam.Needs", state.Track.Title);
		}
		if (state.Playing != now.Playing)
		{
			return " · " + Strings.Get("Jam.PausedPeer");
		}
		double remotePosition = state.Position + (state.Playing ? Math.Max(0.0, (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - state.SentAt) / 1000.0) : 0.0);
		double drift = Math.Abs(remotePosition - now.Position);
		return drift > 2.0 ? " · " + Strings.Format("Jam.DriftN", drift) : " · " + Strings.Get("Jam.InSync");
	}

	private void ClearPublished()
	{
		try
		{
			MeloraSettings current = settings();
			if (current.Other != null)
			{
				current.Other.Remove("jamStatus");
				current.Other.Remove("jamRole");
				current.Other.Remove("jamQueue");
				current.Other.Remove("jamQueueIndex");
				current.Other.Remove("jamYt");
				current.Other.Remove("jamYtMode");
			}
		}
		catch (Exception)
		{
		}
	}

	private void Enqueue(Action action)
	{
		queue.TryEnqueue(delegate { Guard.Run("jam", action); });
	}

	public void Dispose()
	{
		noReconnect = true;
		poll.Stop();
		cts.Cancel();
		try { listener?.Stop(); } catch (Exception) { }
		try { client?.Close(); } catch (Exception) { }
		Peer[] peerSnapshot;
		lock (peers)
		{
			peerSnapshot = peers.ToArray();
			peers.Clear();
		}
		foreach (Peer peer in peerSnapshot)
		{
			try { peer.Client.Close(); } catch (Exception) { }
		}
	}

	private static string NewCode()
	{
		const string alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
		char[] chars = new char[6];
		for (int i = 0; i < chars.Length; i++)
		{
			chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
		}
		return new string(chars);
	}

	private static string Serialize(JamMessage msg)
	{
		return JsonSerializer.Serialize(msg);
	}

	private static JamMessage? Parse(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		try
		{
			return JsonSerializer.Deserialize<JamMessage>(text);
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static async Task<bool> ServerHandshakeAsync(NetworkStream stream, CancellationToken ct)
	{
		string? headers = await ReadHeadersAsync(stream, ct);
		if (headers == null)
		{
			return false;
		}
		string? key = null;
		foreach (string line in headers.Split(new[] { "\r\n" }, StringSplitOptions.None))
		{
			if (line.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase))
			{
				key = line.Substring("Sec-WebSocket-Key:".Length).Trim();
			}
		}
		if (key == null)
		{
			return false;
		}
		string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
		string response = "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n";
		await stream.WriteAsync(Encoding.ASCII.GetBytes(response), ct);
		return true;
	}

	private static async Task<bool> ClientHandshakeAsync(NetworkStream stream, CancellationToken ct)
	{
		string key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
		string request = "GET / HTTP/1.1\r\nHost: jam\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: " + key + "\r\nSec-WebSocket-Version: 13\r\n\r\n";
		await stream.WriteAsync(Encoding.ASCII.GetBytes(request), ct);
		string? headers = await ReadHeadersAsync(stream, ct);
		return headers != null && headers.Contains("101");
	}

	private static async Task<string?> ReadHeadersAsync(NetworkStream stream, CancellationToken ct)
	{
		List<byte> bytes = new List<byte>();
		byte[] buffer = new byte[1024];
		while (bytes.Count < 16384)
		{
			int read = await stream.ReadAsync(buffer.AsMemory(), ct);
			if (read <= 0)
			{
				return null;
			}
			for (int i = 0; i < read; i++)
			{
				bytes.Add(buffer[i]);
			}
			string text = Encoding.ASCII.GetString(bytes.ToArray());
			if (text.Contains("\r\n\r\n"))
			{
				return text;
			}
		}
		return null;
	}

	private static async Task<(string? Text, bool Ok)> ReadTextFrameAsync(NetworkStream stream, CancellationToken ct)
	{
		while (true)
		{
			(byte[]? payload, int opcode) = await ReadFrameAsync(stream, ct);
			if (payload == null)
			{
				return (null, false);
			}
			if (opcode == 9)
			{
				continue;
			}
			if (opcode == 8)
			{
				return (null, false);
			}
			if (opcode == 1 || opcode == 2 || opcode == 0)
			{
				return (Encoding.UTF8.GetString(payload), true);
			}
		}
	}

	private static async Task<(byte[]? Payload, int Opcode)> ReadFrameAsync(NetworkStream stream, CancellationToken ct)
	{
		int opcode = 0;
		byte[] header = await ReadExactAsync(stream, 2, ct);
		if (header == null)
		{
			return (null, opcode);
		}
		opcode = header[0] & 0x0F;
		bool masked = (header[1] & 0x80) != 0;
		long length = header[1] & 0x7F;
		if (length == 126)
		{
			byte[] ext = await ReadExactAsync(stream, 2, ct);
			if (ext == null)
			{
				return (null, opcode);
			}
			length = (ext[0] << 8) | ext[1];
		}
		else if (length == 127)
		{
			byte[] ext = await ReadExactAsync(stream, 8, ct);
			if (ext == null)
			{
				return (null, opcode);
			}
			length = 0;
			foreach (byte b in ext)
			{
				length = (length << 8) | b;
			}
		}
		if (length > 1_000_000)
		{
			return (null, opcode);
		}
		byte[]? mask = null;
		if (masked)
		{
			mask = await ReadExactAsync(stream, 4, ct);
			if (mask == null)
			{
				return (null, opcode);
			}
		}
		byte[] payload = await ReadExactAsync(stream, (int)length, ct);
		if (payload == null)
		{
			return (null, opcode);
		}
		if (mask != null)
		{
			for (int i = 0; i < payload.Length; i++)
			{
				payload[i] = (byte)(payload[i] ^ mask[i % 4]);
			}
		}
		return (payload, opcode);
	}

	private static async Task<byte[]?> ReadExactAsync(NetworkStream stream, int count, CancellationToken ct)
	{
		byte[] buffer = new byte[count];
		int done = 0;
		while (done < count)
		{
			int read = await stream.ReadAsync(buffer.AsMemory(done), ct);
			if (read <= 0)
			{
				return null;
			}
			done += read;
		}
		return buffer;
	}

	private static async Task SendFrameAsync(NetworkStream stream, SemaphoreSlim sendLock, string text, bool mask, CancellationToken ct)
	{
		byte[] payload = Encoding.UTF8.GetBytes(text);
		byte[] maskKey = mask ? RandomNumberGenerator.GetBytes(4) : Array.Empty<byte>();
		if (mask)
		{
			for (int i = 0; i < payload.Length; i++)
			{
				payload[i] = (byte)(payload[i] ^ maskKey[i % 4]);
			}
		}
		using MemoryStream ms = new MemoryStream();
		ms.WriteByte(0x81);
		int maskBit = mask ? 0x80 : 0;
		if (payload.Length < 126)
		{
			ms.WriteByte((byte)(maskBit | payload.Length));
		}
		else if (payload.Length <= 65535)
		{
			ms.WriteByte((byte)(maskBit | 126));
			ms.WriteByte((byte)(payload.Length >> 8));
			ms.WriteByte((byte)payload.Length);
		}
		else
		{
			ms.WriteByte((byte)(maskBit | 127));
			long length = payload.Length;
			for (int shift = 56; shift >= 0; shift -= 8)
			{
				ms.WriteByte((byte)(length >> shift));
			}
		}
		if (mask)
		{
			ms.Write(maskKey);
		}
		ms.Write(payload);
		await sendLock.WaitAsync(ct);
		try
		{
			await stream.WriteAsync(ms.ToArray(), ct);
		}
		finally
		{
			sendLock.Release();
		}
	}
}
