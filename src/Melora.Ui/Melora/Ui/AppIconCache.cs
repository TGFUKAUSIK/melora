using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Melora.Platform;
using Windows.Storage.Streams;

namespace Melora.Ui;

internal static class AppIconCache
{
	private sealed record Loaded(byte[]? Bgra, byte[]? Encoded);

	private const int Px = 48;

	private static readonly Dictionary<string, Task<Loaded?>> cache = new Dictionary<string, Task<Loaded>>(StringComparer.OrdinalIgnoreCase);

	public static async Task<ImageSource?> Get(string raw)
	{
		if (!cache.TryGetValue(raw, out Task<Loaded> value))
		{
			value = (cache[raw] = Task.Run(() => Read(raw)));
		}
		Loaded loaded;
		try
		{
			loaded = await value;
		}
		catch
		{
			return null;
		}
		byte[] array = loaded?.Bgra;
		if (array != null)
		{
			WriteableBitmap writeableBitmap = new WriteableBitmap(48, 48);
			using (Stream stream = writeableBitmap.PixelBuffer.AsStream())
			{
				stream.Write(array, 0, array.Length);
			}
			writeableBitmap.Invalidate();
			return writeableBitmap;
		}
		byte[] array2 = loaded?.Encoded;
		if (array2 != null)
		{
			BitmapImage b = new BitmapImage
			{
				DecodePixelWidth = 48,
				DecodePixelType = DecodePixelType.Physical
			};
			using InMemoryRandomAccessStream stream2 = new InMemoryRandomAccessStream();
			await stream2.WriteAsync(array2.AsBuffer());
			stream2.Seek(0uL);
			await b.SetSourceAsync(stream2);
			return b;
		}
		return null;
	}

	private static Loaded? Read(string raw)
	{
		string text = Resolve(raw);
		if (text == null)
		{
			return null;
		}
		bool flag;
		switch (Path.GetExtension(text).ToLowerInvariant())
		{
		case ".png":
		case ".jpg":
		case ".jpeg":
		case ".bmp":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return new Loaded(null, File.ReadAllBytes(text));
		}
		AppIcons.Icon icon = AppIcons.FromFile(text, 48);
		if ((object)icon == null)
		{
			return null;
		}
		return new Loaded(icon.Pixels, null);
	}

	private static string? Resolve(string raw)
	{
		string text = Environment.ExpandEnvironmentVariables(raw.Trim().TrimStart('@').Trim('"'));
		int num = text.LastIndexOf(',');
		if (num > 0 && int.TryParse(text.Substring(num + 1), out var _))
		{
			text = text.Substring(0, num);
		}
		if (!File.Exists(text))
		{
			return null;
		}
		return text;
	}
}
