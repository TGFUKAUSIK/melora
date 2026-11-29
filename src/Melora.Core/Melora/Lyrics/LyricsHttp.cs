using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Melora.Lyrics;

public static class LyricsHttp
{
	private static readonly ConcurrentDictionary<string, string> reached = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static string? FamilyOf(string host)
	{
		if (!reached.TryGetValue(host, out string value))
		{
			return null;
		}
		return value;
	}

	public static HttpClient Create()
	{
		return new HttpClient(new SocketsHttpHandler
		{
			ConnectCallback = ConnectAsync
		});
	}

	private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancel)
	{
		Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp)
		{
			NoDelay = true
		};
		try
		{
			await socket.ConnectAsync(context.DnsEndPoint, cancel).ConfigureAwait(continueOnCapturedContext: false);
			if (socket.RemoteEndPoint is IPEndPoint iPEndPoint)
			{
				reached[context.DnsEndPoint.Host] = ((iPEndPoint.AddressFamily == AddressFamily.InterNetworkV6 && !iPEndPoint.Address.IsIPv4MappedToIPv6) ? "IPv6" : "IPv4");
			}
			return new NetworkStream(socket, ownsSocket: true);
		}
		catch
		{
			socket.Dispose();
			throw;
		}
	}
}
