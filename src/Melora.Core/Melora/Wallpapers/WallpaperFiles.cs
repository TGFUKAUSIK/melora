using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Melora.Storage;

namespace Melora.Wallpapers;

public sealed class WallpaperFiles : IWallpaperFiles
{
	public static readonly Uri DefaultServer = new Uri("https://needlemac.com/wallpapers/");

	private readonly Uri server;

	private readonly string root;

	private readonly HttpClient _003Chttp_003EP;

	public const string WindowsCatalog = "catalog.win.json";

	public const string SharedCatalog = "catalog.json";

	public const long MaxBytes = 52428800L;

	public string Library => Path.Combine(root, "Wallpapers");

	private string Cache => Path.Combine(root, "Cache", "Wallpapers");

	public WallpaperFiles(HttpClient http, Uri? server = null, string? root = null)
	{
		_003Chttp_003EP = http;
		this.server = server ?? DefaultServer;
		this.root = root ?? MeloraData.Root;
	}

	public async Task<WallpaperCatalog> CatalogAsync(CancellationToken cancel = default(CancellationToken))
	{
		WallpaperCatalog wallpaperCatalog = await CatalogAsync("catalog.win.json", optional: true, cancel);
		if (wallpaperCatalog == null)
		{
			wallpaperCatalog = await CatalogAsync("catalog.json", optional: false, cancel);
		}
		return wallpaperCatalog;
	}

	private async Task<WallpaperCatalog?> CatalogAsync(string name, bool optional, CancellationToken cancel)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, new Uri(server, name));
		request.Headers.CacheControl = new CacheControlHeaderValue
		{
			NoCache = true
		};
		using HttpResponseMessage response = await _003Chttp_003EP.SendAsync(request, cancel);
		if (optional && response.StatusCode != HttpStatusCode.OK)
		{
			return null;
		}
		if (response.StatusCode != HttpStatusCode.OK)
		{
			throw new HttpRequestException($"{name}: {response.StatusCode}");
		}
		return JsonSerializer.Deserialize(await response.Content.ReadAsStringAsync(cancel), WallpaperJson.Default.WallpaperCatalog) ?? throw new JsonException("empty catalog");
	}

	public async Task<string> FileAsync(string kind, string id, CancellationToken cancel = default(CancellationToken))
	{
		if (!IsPlainId(id))
		{
			throw new ArgumentException("bad wallpaper id");
		}
		string file = ((kind == "full") ? Path.Combine(Library, id + ".jpg") : Path.Combine(Cache, kind + "-" + id + ".jpg"));
		if (File.Exists(file))
		{
			return file;
		}
		byte[] bytes = await DownloadAsync(new Uri(server, kind + "/" + Uri.EscapeDataString(id) + ".jpg"), cancel);
		Directory.CreateDirectory(Path.GetDirectoryName(file));
		string tmp = file + ".tmp";
		await File.WriteAllBytesAsync(tmp, bytes, cancel);
		File.Move(tmp, file, overwrite: true);
		return file;
	}

	public static bool IsPlainId(string id)
	{
		if (id.Length > 0 && !id.Contains("..", StringComparison.Ordinal))
		{
			char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
			int num = 0;
			char[] array = new char[2 + invalidFileNameChars.Length];
			ReadOnlySpan<char> readOnlySpan = new ReadOnlySpan<char>(invalidFileNameChars);
			readOnlySpan.CopyTo(new Span<char>(array).Slice(num, readOnlySpan.Length));
			num += readOnlySpan.Length;
			array[num] = '/';
			num++;
			array[num] = '\\';
			return id.IndexOfAny(array) < 0;
		}
		return false;
	}

	public static bool IsJpeg(ReadOnlySpan<byte> bytes)
	{
		if (bytes.Length >= 3 && bytes[0] == byte.MaxValue && bytes[1] == 216)
		{
			return bytes[2] == byte.MaxValue;
		}
		return false;
	}

	private async Task<byte[]> DownloadAsync(Uri uri, CancellationToken cancel)
	{
		using HttpResponseMessage response = await _003Chttp_003EP.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancel);
		response.EnsureSuccessStatusCode();
		long? contentLength = response.Content.Headers.ContentLength;
		if (contentLength.HasValue && contentLength.GetValueOrDefault() > 52428800)
		{
			throw new InvalidDataException($"wallpaper over {50} MB");
		}
		byte[] result;
		await using (Stream stream = await response.Content.ReadAsStreamAsync(cancel))
		{
			using MemoryStream bytes = new MemoryStream();
			byte[] buffer = new byte[81920];
			int num;
			while ((num = await stream.ReadAsync(buffer, cancel)) > 0)
			{
				if (bytes.Length + num > 52428800)
				{
					throw new InvalidDataException($"wallpaper over {50} MB");
				}
				bytes.Write(buffer, 0, num);
			}
			byte[] array = bytes.ToArray();
			if (!IsJpeg(array))
			{
				throw new InvalidDataException("wallpaper isn't a JPEG");
			}
			result = array;
		}
		return result;
	}
}
