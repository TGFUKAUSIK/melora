using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Melora.Diagnostics;
using Melora.Media;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.System.UserProfile;

namespace Melora.Platform;

public sealed class ArtworkLookup
{
	private static readonly HttpClient http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(10L)
	};

	private const long MaxBytes = 8388608L;

	private readonly CoverFinder finder;

	public Func<byte[], CancellationToken, Task<byte[]?>>? Enlarge
	{
		get
		{
			return finder.Enlarge;
		}
		set
		{
			finder.Enlarge = value;
		}
	}

	public bool KeptOnly { get; init; }

	public ArtworkLookup(string? folder = null)
	{
		finder = Finder(new CoverCache(folder ?? CoverCache.DefaultFolder, 134217728L));
		finder.Enlarge = CoverEnlarger.EnlargeInHelperAsync;
	}

	public static CoverFinder Finder(CoverCache? cache)
	{
		return new CoverFinder(cache, new CoverFinder.Io(TextAsync, BytesAsync, ReadAsync))
		{
			Store = CoverSources.Store(Region())
		};
	}

	public Task<(byte[]? Sharp, bool Ask)> KeptAsync(string artist, string title, string album, byte[] local)
	{
		return Task.Run(() => finder.KeptAsync(artist, title, album, local));
	}

	public Task<byte[]?> FindAsync(string artist, string title, string album, byte[] local)
	{
		if (!KeptOnly)
		{
			return Task.Run(() => finder.FindAsync(artist, title, album, local));
		}
		return Task.Run(() => finder.KeptByAnotherAsync(artist, title, album, local, CoverFinder.WaitForAnother));
	}

	private static string Region()
	{
		try
		{
			string homeGeographicRegion = GlobalizationPreferences.HomeGeographicRegion;
			if (homeGeographicRegion != null && homeGeographicRegion.Length == 2)
			{
				return homeGeographicRegion;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("sharper cover: the PC's region: " + ex.Message);
		}
		try
		{
			return RegionInfo.CurrentRegion.TwoLetterISORegionName;
		}
		catch (ArgumentException)
		{
			return "US";
		}
	}

	private static async Task<HttpResponseMessage?> Get(string url, CancellationToken cancel)
	{
		HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
		request.Headers.TryAddWithoutValidation("User-Agent", CoverSources.UserAgent(MeloraIdentity.Version));
		HttpResponseMessage httpResponseMessage = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
		if (httpResponseMessage.IsSuccessStatusCode && httpResponseMessage.Content.Headers.ContentLength.GetValueOrDefault() <= 8388608)
		{
			return httpResponseMessage;
		}
		if (httpResponseMessage.StatusCode != HttpStatusCode.NotFound)
		{
			Log.Warn($"sharper cover: {httpResponseMessage.StatusCode} from {request.RequestUri?.Host}");
		}
		httpResponseMessage.Dispose();
		return null;
	}

	private static async Task<string?> TextAsync(string url, CancellationToken cancel)
	{
		_ = 1;
		try
		{
			using HttpResponseMessage response = await Get(url, cancel);
			return (response != null) ? (await response.Content.ReadAsStringAsync(cancel)) : null;
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is TaskCanceledException || ex is IOException) ? 1 : 0) != 0)
		{
			if (cancel.IsCancellationRequested)
			{
				throw;
			}
			Log.Warn("sharper cover: " + ex.Message);
			return null;
		}
	}

	private static async Task<byte[]?> BytesAsync(string url, CancellationToken cancel)
	{
		if (!CoverSources.Allowed(url))
		{
			return null;
		}
		try
		{
			using HttpResponseMessage response = await Get(url, cancel);
			if (response != null)
			{
				MediaTypeHeaderValue contentType = response.Content.Headers.ContentType;
				if (contentType != null)
				{
					string mediaType = contentType.MediaType;
					if (mediaType != null && mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
					{
						byte[] array = await response.Content.ReadAsByteArrayAsync(cancel);
						int num = array.Length;
						return (num > 0 && num <= 8388608) ? array : null;
					}
				}
			}
			return null;
		}
		catch (Exception ex) when (((ex is HttpRequestException || ex is TaskCanceledException || ex is IOException) ? 1 : 0) != 0)
		{
			if (cancel.IsCancellationRequested)
			{
				throw;
			}
			Log.Warn("sharper cover: " + ex.Message);
			return null;
		}
	}

	private static async Task<CoverFinder.Picture?> ReadAsync(byte[] bytes)
	{
		_ = 2;
		try
		{
			using InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream();
			await stream.WriteAsync(bytes.AsBuffer());
			stream.Seek(0uL);
			BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream);
			BitmapTransform transform = new BitmapTransform
			{
				ScaledWidth = 64u,
				ScaledHeight = 64u,
				InterpolationMode = BitmapInterpolationMode.Fant
			};
			float[] print = CoverMatch.Fingerprint((await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transform, ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb)).DetachPixelData(), 64, 64);
			return new CoverFinder.Picture((int)decoder.OrientedPixelWidth, (int)decoder.OrientedPixelHeight, print);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
