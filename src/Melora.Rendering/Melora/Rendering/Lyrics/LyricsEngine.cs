using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;
using Melora.Diagnostics;
using Melora.Localization;
using Melora.Lyrics;
using Vortice.DCommon;
using Vortice.DXGI;
using Vortice.Direct2D1;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectWrite;
using Vortice.Mathematics;

namespace Melora.Rendering.Lyrics;

public sealed partial class LyricsEngine : IDisposable
{
	internal sealed class Glyph(ID3D11Texture2D texture, ID3D11ShaderResourceView view, Vector2 half, Vector4 textRect) : IDisposable
	{
		public readonly ID3D11Texture2D texture = texture;

		public readonly ID3D11ShaderResourceView view = view;

		public readonly Vector2 half = half;

		public readonly Vector4 textRect = textRect;

		public void Dispose()
		{
			view.Dispose();
			texture.Dispose();
		}
	}

	internal sealed class CoverTexture : IDisposable
	{
		public readonly string Key;

		public readonly ID3D11ShaderResourceView Picture;

		public readonly ID3D11ShaderResourceView Soft;

		private readonly ID3D11Texture2D picture;

		private readonly ID3D11Texture2D soft;

		public CoverTexture(string key, ID3D11Texture2D picture, ID3D11ShaderResourceView pictureView, ID3D11Texture2D soft, ID3D11ShaderResourceView softView)
		{
			Key = key;
			this.picture = picture;
			this.soft = soft;
			Picture = pictureView;
			Soft = softView;
		}

		public void Dispose()
		{
			Picture.Dispose();
			picture.Dispose();
			Soft.Dispose();
			soft.Dispose();
		}
	}

	internal enum Face
	{
		Word,
		WordItalic,
		Mono,
		Lines,
		Message,
		W100,
		W200,
		W300,
		W400,
		W500,
		W600,
		W700,
		W800,
		W900
	}

	internal enum Shape
	{
		Glyph,
		Line,
		Ring
	}

	internal struct Draw
	{
		public Glyph Glyph;

		public Vector2 Center;

		public float Size;

		public Vector3 Ink;

		public Vector3 BarInk;

		public Vector3 BarText;

		public float Bar;

		public float Shadow;

		public float Alpha;

		public float Angle;

		public Vector2? Stretch;

		public float Glow;

		public Shape Shape;

		public float Stroke;

		public bool Taper;

		public float Radius;

		public Vector2? Pad;

		public Vector4 Piece;

		public float Effect;

		public Vector4 Fx;
	}

	private sealed class StarMap
	{
		public readonly List<int> Group = new List<int>();

		public readonly List<int> GroupStart = new List<int>();

		public readonly List<Vector2> Point = new List<Vector2>();

		public readonly List<int?> Extra = new List<int?>();

		public readonly List<bool> Big = new List<bool>();
	}

	private struct WordUniforms
	{
		public Vector2 Center;

		public Vector2 Half;

		public Vector2 Viewport;

		public Vector2 BarPad;

		public Vector4 Ink;

		public Vector4 BarInk;

		public Vector4 TextRect;

		public Vector4 BarText;

		public float Shadow;

		public float Alpha;

		public float Bar;

		public float Corner;

		public float Angle;

		public float Glow;

		public float Shape;

		public float Stroke;

		public float Effect;

		public float FxTime;

		public float FxPad0;

		public float FxPad1;

		public Vector4 Fx;
	}

	private struct BackUniforms
	{
		public float Aspect;

		public float Time;

		public int Mode;

		public float Alpha;

		public float Width;

		public float Height;

		public float Pad0;

		public float Pad1;
	}

	private struct FrontUniforms
	{
		public float Aspect;

		public float Lens;

		public float Centre;

		public float Fill;
	}

	private readonly ID3D11Device device;

	private readonly ID3D11DeviceContext context;

	private readonly ID2D1Factory1 d2dFactory;

	private readonly ID2D1Device d2d;

	private readonly ID2D1DeviceContext dc;

	private readonly IDWriteFactory dwrite;

	private readonly Fonts fonts;

	private readonly bool ownFonts;

	private readonly ID3D11VertexShader fullscreen;

	private readonly ID3D11VertexShader wordV;

	private readonly ID3D11PixelShader backF;

	private readonly ID3D11PixelShader wordF;

	private readonly ID3D11PixelShader frontF;

	private readonly ID3D11BlendState backBlend;

	private readonly ID3D11BlendState wordBlend;

	private readonly ID3D11BlendState frontBlend;

	private readonly ID3D11RasterizerState raster;

	private readonly ID3D11SamplerState sampler;

	private readonly ID3D11Buffer wordBuffer;

	private readonly ID3D11Buffer backBuffer;

	private readonly ID3D11Buffer frontBuffer;

	private readonly ID3D11Texture2D blankTexture;

	private readonly ID3D11ShaderResourceView blank;

	private readonly Glyph lineGlyph;

	private readonly Dictionary<string, Glyph> glyphs = new Dictionary<string, Glyph>();

	private readonly List<string> glyphOrder = new List<string>();

	private readonly Dictionary<string, float> widths = new Dictionary<string, float>();

	private readonly List<ID3D11ShaderResourceView> needsMips = new List<ID3D11ShaderResourceView>();

	private readonly List<CoverTexture> covers = new List<CoverTexture>();

	private const int CoverSide = 1600;

	// Finer steps than the old 96/192/384/640: a ~200px word used to render (and
	// blur, and upload) a 384px texture - 4x the pixels it needed, on the stage
	// thread, at the word's onset. Each bucket still oversamples its users.
	private static readonly float[] TextBuckets = new float[6] { 96f, 160f, 224f, 320f, 448f, 640f };

	private static readonly float[] SymbolBuckets = new float[3] { 96f, 192f, 384f };

	// Glyph creation runs on a worker thread (rasterize + blur are CPU work that
	// used to block the stage thread at word onsets). The stage thread only
	// uploads finished glyph data and evicts; see Cached/UploadGlyph.
	private sealed record GlyphData(byte[] Rgba, int Width, int Height, float Pad, Vector2 Size, float FontSize, long CoverageTicks, long BlurTicks);

	private readonly object glyphGate = new object();

	private readonly Dictionary<string, GlyphData> glyphReady = new Dictionary<string, GlyphData>();

	private readonly HashSet<string> glyphPending = new HashSet<string>();

	private readonly System.Collections.Concurrent.BlockingCollection<(string Key, Func<ID2D1DeviceContext, GlyphData?> Make)> glyphJobs = new System.Collections.Concurrent.BlockingCollection<(string, Func<ID2D1DeviceContext, GlyphData?>)>();

	private readonly Thread glyphWorker;

	private volatile bool glyphDisposed;

	private (double start, int count, StarMap map)? starMap;

	private const int Columns = 8;

	private const int Rows = 3;

	private const double Shutter = 0.03;

	private static readonly double[] Moments = new double[2] { 0.02, 0.3 };

	public ID3D11Device Device => device;

	public static bool HasPicture(string sfSymbol)
	{
		if (!(sfSymbol == "sparkle"))
		{
			return WordPictureGlyphs.Map.ContainsKey(sfSymbol);
		}
		return true;
	}

	public static LyricsEngine? TryCreate(Fonts? fonts = null)
	{
		try
		{
			return new LyricsEngine(fonts);
		}
		catch (Exception e)
		{
			Log.Error("lyrics engine", e);
			return null;
		}
	}

	public LyricsEngine(Fonts? fonts = null)
	{
		D3D11.D3D11CreateDevice(IntPtr.Zero, DriverType.Hardware, DeviceCreationFlags.BgraSupport, new Vortice.Direct3D.FeatureLevel[4]
		{
			Vortice.Direct3D.FeatureLevel.Level_11_1,
			Vortice.Direct3D.FeatureLevel.Level_11_0,
			Vortice.Direct3D.FeatureLevel.Level_10_1,
			Vortice.Direct3D.FeatureLevel.Level_10_0
		}, out ID3D11Device iD3D11Device, out ID3D11DeviceContext immediateContext).CheckError();
		device = iD3D11Device;
		context = immediateContext;
		GpuBlock.Saw(device);
		using (IDXGIDevice dxgiDevice = device.QueryInterface<IDXGIDevice>())
		{
			d2dFactory = D2D1.D2D1CreateFactory<ID2D1Factory1>();
			d2d = d2dFactory.CreateDevice(dxgiDevice);
		}
		dc = d2d.CreateDeviceContext(DeviceContextOptions.None);
		dc.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
		glyphWorker = new Thread(GlyphWorkerMain)
		{
			IsBackground = true,
			Name = "Melora glyphs"
		};
		glyphWorker.Start();
		dwrite = DWrite.DWriteCreateFactory<IDWriteFactory>();
		ownFonts = fonts == null;
		this.fonts = fonts ?? new Fonts(dwrite);
		fullscreen = device.CreateVertexShader(LyricsShaders.Compile("fullscreen", "vs_5_0"));
		wordV = device.CreateVertexShader(LyricsShaders.Compile("word_v", "vs_5_0"));
		backF = device.CreatePixelShader(LyricsShaders.Compile("back_f", "ps_5_0"));
		wordF = device.CreatePixelShader(LyricsShaders.Compile("word_f", "ps_5_0"));
		frontF = device.CreatePixelShader(LyricsShaders.Compile("front_f", "ps_5_0"));
		backBlend = device.CreateBlendState(new Vortice.Direct3D11.BlendDescription(Vortice.Direct3D11.Blend.SourceAlpha, Vortice.Direct3D11.Blend.InverseSourceAlpha));
		wordBlend = device.CreateBlendState(new Vortice.Direct3D11.BlendDescription(Vortice.Direct3D11.Blend.One, Vortice.Direct3D11.Blend.InverseSourceAlpha));
		frontBlend = device.CreateBlendState(new Vortice.Direct3D11.BlendDescription(Vortice.Direct3D11.Blend.One, Vortice.Direct3D11.Blend.InverseSourceAlpha));
		raster = device.CreateRasterizerState(RasterizerDescription.CullNone);
		sampler = device.CreateSamplerState(new SamplerDescription(Vortice.Direct3D11.Filter.MinMagMipLinear, TextureAddressMode.Clamp, 0f, 1u, ComparisonFunction.Never, 0f));
		wordBuffer = Constants<WordUniforms>();
		backBuffer = Constants<BackUniforms>();
		frontBuffer = Constants<FrontUniforms>();
		blankTexture = device.CreateTexture2D(new byte[4], Format.R8G8B8A8_UNorm, 1u, 1u);
		blank = device.CreateShaderResourceView(blankTexture);
		byte[] initialData = new byte[8] { 0, 120, 255, 255, 255, 255, 120, 0 }.SelectMany((byte v) => new byte[4] { v, 0, 0, 255 }).ToArray();
		ID3D11Texture2D iD3D11Texture2D = device.CreateTexture2D(initialData, Format.R8G8B8A8_UNorm, 1u, 8u);
		lineGlyph = new Glyph(iD3D11Texture2D, device.CreateShaderResourceView(iD3D11Texture2D), new Vector2(0.5f, 0.5f), new Vector4(0f, 0f, 1f, 1f));
	}

	private ID3D11Buffer Constants<T>() where T : unmanaged
	{
		return device.CreateBuffer(new BufferDescription((uint)((Marshal.SizeOf<T>() + 15) / 16 * 16), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
	}

	private unsafe void Set<T>(ID3D11Buffer buffer, in T value) where T : unmanaged
	{
		*(T*)context.Map(buffer, MapMode.WriteDiscard).DataPointer = value;
		context.Unmap(buffer);
	}

	internal CoverTexture? Cover(Artwork? artwork)
	{
		if (artwork == null)
		{
			return null;
		}
		CoverTexture coverTexture = covers.FirstOrDefault((CoverTexture c) => c.Key == artwork.Key);
		if (coverTexture != null)
		{
			return coverTexture;
		}
		CoverTexture coverTexture2 = MakeCover(artwork);
		covers.Add(coverTexture2);
		if (covers.Count > 3)
		{
			covers[0].Dispose();
			covers.RemoveAt(0);
		}
		return coverTexture2;
	}

	private CoverTexture MakeCover(Artwork art)
	{
		double num = Math.Min(1600.0 / (double)Math.Max(Math.Max(art.Width, art.Height), 1), 1.0);
		int num2 = Math.Max((int)((double)art.Width * num), 1);
		int num3 = Math.Max((int)((double)art.Height * num), 1);
		byte[] data = ((num < 1.0) ? Shrink(art.Pixels, art.Width, art.Height, num2, num3) : art.Pixels);
		ID3D11Texture2D iD3D11Texture2D = device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)num2, (uint)num3, 1u, 0u, BindFlags.ShaderResource | BindFlags.RenderTarget, ResourceUsage.Default, CpuAccessFlags.None, 1u, 0u, ResourceOptionFlags.GenerateMips));
		context.UpdateSubresource(data, iD3D11Texture2D, 0u, (uint)(num2 * 4));
		ID3D11ShaderResourceView iD3D11ShaderResourceView = device.CreateShaderResourceView(iD3D11Texture2D);
		needsMips.Add(iD3D11ShaderResourceView);
		byte[] initialData = SoftCopy(art, 256);
		ID3D11Texture2D iD3D11Texture2D2 = device.CreateTexture2D(initialData, Format.B8G8R8A8_UNorm, 256u, 256u);
		return new CoverTexture(art.Key, iD3D11Texture2D, iD3D11ShaderResourceView, iD3D11Texture2D2, device.CreateShaderResourceView(iD3D11Texture2D2));
	}

	private static byte[] SoftCopy(Artwork art, int side)
	{
		byte[] array = Resample(art.Pixels, art.Width, art.Height, side, side);
		float[][] array2 = new float[3][];
		for (int i = 0; i < 3; i++)
		{
			array2[i] = new float[side * side];
			for (int j = 0; j < side * side; j++)
			{
				array2[i][j] = (int)array[j * 4 + i];
			}
			for (int k = 0; k < 4; k++)
			{
				BoxBlur(array2[i], side, side, 36);
			}
		}
		for (int l = 0; l < side * side; l++)
		{
			for (int m = 0; m < 3; m++)
			{
				array[l * 4 + m] = (byte)Math.Clamp(Math.Round(array2[m][l]), 0.0, 255.0);
			}
			array[l * 4 + 3] = byte.MaxValue;
		}
		return array;
	}

	private static byte[] Shrink(byte[] src, int sw, int sh, int dw, int dh)
	{
		if (dw > sw || dh > sh)
		{
			return Resample(src, sw, sh, dw, dh);
		}
		(int[] First, float[][] Weights) tuple = Spans(sw, dw);
		int[] item = tuple.First;
		float[][] item2 = tuple.Weights;
		(int[] First, float[][] Weights) tuple2 = Spans(sh, dh);
		int[] item3 = tuple2.First;
		float[][] item4 = tuple2.Weights;
		float[] array = new float[dw * sh * 4];
		for (int i = 0; i < sh; i++)
		{
			for (int j = 0; j < dw; j++)
			{
				float[] array2 = item2[j];
				int num = (i * sw + item[j]) * 4;
				int num2 = (i * dw + j) * 4;
				int num3 = 0;
				while (num3 < array2.Length)
				{
					for (int k = 0; k < 4; k++)
					{
						array[num2 + k] += (float)(int)src[num + k] * array2[num3];
					}
					num3++;
					num += 4;
				}
			}
		}
		byte[] array3 = new byte[dw * dh * 4];
		for (int l = 0; l < dh; l++)
		{
			float[] array4 = item4[l];
			for (int m = 0; m < dw; m++)
			{
				int num4 = (l * dw + m) * 4;
				for (int n = 0; n < 4; n++)
				{
					float num5 = 0f;
					for (int num6 = 0; num6 < array4.Length; num6++)
					{
						num5 += array[((item3[l] + num6) * dw + m) * 4 + n] * array4[num6];
					}
					array3[num4 + n] = (byte)Math.Clamp(MathF.Round(num5), 0f, 255f);
				}
			}
		}
		return array3;
	}

	private static (int[] First, float[][] Weights) Spans(int s, int d)
	{
		double num = (double)s / (double)d;
		int[] array = new int[d];
		float[][] array2 = new float[d][];
		for (int i = 0; i < d; i++)
		{
			double num2 = (double)i * num;
			double num3 = Math.Min(s, (double)(i + 1) * num);
			int num4 = Math.Min((int)num2, s - 1);
			int num5 = Math.Clamp((int)Math.Ceiling(num3) - 1, num4, s - 1);
			array[i] = num4;
			array2[i] = new float[num5 - num4 + 1];
			for (int j = num4; j <= num5; j++)
			{
				array2[i][j - num4] = (float)(Math.Max(0.0, Math.Min(num3, j + 1) - Math.Max(num2, j)) / num);
			}
		}
		return (First: array, Weights: array2);
	}

	private static byte[] Resample(byte[] src, int sw, int sh, int dw, int dh)
	{
		byte[] array = new byte[dw * dh * 4];
		for (int i = 0; i < dh; i++)
		{
			double num = Math.Clamp(((double)i + 0.5) * (double)sh / (double)dh - 0.5, 0.0, sh - 1);
			int num2 = (int)num;
			int num3 = Math.Min(num2 + 1, sh - 1);
			double num4 = num - (double)num2;
			for (int j = 0; j < dw; j++)
			{
				double num5 = Math.Clamp(((double)j + 0.5) * (double)sw / (double)dw - 0.5, 0.0, sw - 1);
				int num6 = (int)num5;
				int num7 = Math.Min(num6 + 1, sw - 1);
				double num8 = num5 - (double)num6;
				for (int k = 0; k < 4; k++)
				{
					double num9 = (double)(int)src[(num2 * sw + num6) * 4 + k] * (1.0 - num8) + (double)(int)src[(num2 * sw + num7) * 4 + k] * num8;
					double num10 = (double)(int)src[(num3 * sw + num6) * 4 + k] * (1.0 - num8) + (double)(int)src[(num3 * sw + num7) * 4 + k] * num8;
					array[(i * dw + j) * 4 + k] = (byte)Math.Round(num9 * (1.0 - num4) + num10 * num4);
				}
			}
		}
		return array;
	}

	private static void BoxBlur(float[] p, int w, int h, int size)
	{
		int r = size / 2;
		float[] array = new float[w];
		float[] array2 = new float[w];
		for (int i = 0; i < h; i++)
		{
			Array.Copy(p, i * w, array, 0, w);
			BlurLine(array, 0, array2, 0, w, r);
			Array.Copy(array2, 0, p, i * w, w);
		}
		float[] array3 = new float[16 * h];
		float[] array4 = new float[16 * h];
		for (int j = 0; j < w; j += 16)
		{
			int num = Math.Min(16, w - j);
			for (int k = 0; k < h; k++)
			{
				for (int l = 0; l < num; l++)
				{
					array3[l * h + k] = p[k * w + j + l];
				}
			}
			for (int m = 0; m < num; m++)
			{
				BlurLine(array3, m * h, array4, m * h, h, r);
			}
			for (int n = 0; n < h; n++)
			{
				for (int num2 = 0; num2 < num; num2++)
				{
					p[n * w + j + num2] = array4[num2 * h + n];
				}
			}
		}
	}

	private static void BlurLine(float[] line, int from, float[] output, int to, int n, int r)
	{
		int num = n - 1;
		float num2 = 0f;
		for (int i = -r; i <= r; i++)
		{
			num2 += line[from + ((i >= 0) ? ((i > num) ? num : i) : 0)];
		}
		float num3 = 1f / (float)(2 * r + 1);
		for (int j = 0; j < n; j++)
		{
			output[to + j] = num2 * num3;
			int num4 = j + r + 1;
			int num5 = j - r;
			num2 += line[from + ((num4 > num) ? num : num4)] - line[from + ((num5 >= 0) ? num5 : 0)];
		}
	}

	private IDWriteTextLayout Layout(string text, float size, Face face)
	{
		var (weight, design, italic) = (face >= Face.W100)
			? ((Weight)(((int)face - 5 + 1) * 100), FontDesign.Default, false)
			: (face switch
			{
				Face.WordItalic => (Weight.Heavy, FontDesign.Default, true),
				Face.Mono => (Weight.Bold, FontDesign.Monospaced, false),
				Face.Lines => (Weight.Bold, FontDesign.Default, false),
				Face.Message => (Weight.Semibold, FontDesign.Default, false),
				_ => (Weight.Heavy, FontDesign.Default, false),
			});
		using IDWriteTextFormat iDWriteTextFormat = fonts.Format(size, weight, design, italic);
		iDWriteTextFormat.WordWrapping = WordWrapping.NoWrap;
		IDWriteTextLayout iDWriteTextLayout = fonts.Layout(text, iDWriteTextFormat, 100000f, size * 4f);
		if ((uint)face <= 1u || face >= Face.W100)
		{
			using IDWriteTextLayout1 iDWriteTextLayout2 = iDWriteTextLayout.QueryInterface<IDWriteTextLayout1>();
			iDWriteTextLayout2.SetCharacterSpacing(0f, (0f - size) * 0.025f, 0f, new TextRange(0u, (uint)text.Length));
		}
		return iDWriteTextLayout;
	}

	private static Vector2 Measure(IDWriteTextLayout layout)
	{
		TextMetrics metrics = layout.Metrics;
		return new Vector2(metrics.WidthIncludingTrailingWhitespace, metrics.Height);
	}

	internal float UnitWidth(string text, Face face = Face.Word)
	{
		int num = (int)face;
		string key = num + "|" + text;
		if (widths.TryGetValue(key, out var value))
		{
			return value;
		}
		if (widths.Count > 400)
		{
			widths.Clear();
		}
		using IDWriteTextLayout layout = Layout(text, 100f, face);
		float num2 = Measure(layout).X / 100f;
		widths[key] = num2;
		return num2;
	}

	private static float Bucket(float[] buckets, float pixels)
	{
		foreach (float num in buckets)
		{
			if (num >= pixels)
			{
				return num;
			}
		}
		return buckets[^1];
	}

	internal Glyph? TextGlyph(string text, Face face, float pixels)
	{
		float bucket = Bucket(TextBuckets, pixels);
		return Cached($"{face}{bucket}|{text}", delegate(ID2D1DeviceContext rasterDc)
		{
			IDWriteTextLayout layout = Layout(text, bucket, face);
			try
			{
				return MakeGlyphData(rasterDc, Measure(layout), bucket, delegate(ID2D1DeviceContext ctx, Vector2 at, ID2D1Brush brush)
				{
					ctx.DrawTextLayout(at, layout, brush, DrawTextOptions.None);
				});
			}
			finally
			{
				if ((object)layout != null)
				{
					((IDisposable)layout).Dispose();
				}
			}
		});
	}

	internal Glyph? SymbolGlyph(string name, float pixels)
	{
		float bucket = Bucket(SymbolBuckets, pixels);
		return Cached($"s{bucket}|{name}", delegate(ID2D1DeviceContext rasterDc)
		{
			if (name == "sparkle")
			{
				return SparkleData(rasterDc, bucket);
			}
			if (!WordPictureGlyphs.Map.TryGetValue(name, out var value))
			{
				return (GlyphData?)null;
			}
			using IDWriteTextFormat format = fonts.IconFormat(bucket * 0.8f * 1.15f, value.Filled);
			IDWriteTextLayout layout = fonts.Layout(value.Text, format, 100000f, bucket * 4f);
			try
			{
				return MakeGlyphData(rasterDc, Measure(layout), bucket, delegate(ID2D1DeviceContext ctx, Vector2 at, ID2D1Brush brush)
				{
					ctx.DrawTextLayout(at, layout, brush, DrawTextOptions.None);
				});
			}
			finally
			{
				if ((object)layout != null)
				{
					((IDisposable)layout).Dispose();
				}
			}
		});
	}

	private GlyphData? SparkleData(ID2D1DeviceContext rasterDc, float bucket)
	{
		float side = bucket * 0.8f * 1.05f;
		return MakeGlyphData(rasterDc, new Vector2(side, side), bucket, delegate(ID2D1DeviceContext ctx, Vector2 at, ID2D1Brush brush)
		{
			Vector2 vector = at + new Vector2(side / 2f, side / 2f);
			float num = side / 2f;
			float num2 = num * 0.13f;
			using ID2D1PathGeometry1 iD2D1PathGeometry = d2dFactory.CreatePathGeometry();
			using (ID2D1GeometrySink iD2D1GeometrySink = iD2D1PathGeometry.Open())
			{
				Vector2[] array = new Vector2[4]
				{
					new Vector2(0f, 0f - num),
					new Vector2(num, 0f),
					new Vector2(0f, num),
					new Vector2(0f - num, 0f)
				};
				iD2D1GeometrySink.BeginFigure(vector + array[0], FigureBegin.Filled);
				for (int i = 0; i < 4; i++)
				{
					Vector2 vector2 = array[i];
					Vector2 vector3 = array[(i + 1) % 4];
					Vector2 vector4 = Vector2.Normalize(vector2 + vector3) * num2;
					iD2D1GeometrySink.AddQuadraticBezier(new QuadraticBezierSegment
					{
						Point1 = vector + vector4,
						Point2 = vector + vector3
					});
				}
				iD2D1GeometrySink.EndFigure(FigureEnd.Closed);
				iD2D1GeometrySink.Close();
			}
			ctx.FillGeometry(iD2D1PathGeometry, brush);
		});
	}

	private void GlyphWorkerMain()
	{
		ID2D1Device? device = null;
		ID2D1DeviceContext? ctx = null;
		try
		{
			D3D11.D3D11CreateDevice(IntPtr.Zero, DriverType.Warp, DeviceCreationFlags.BgraSupport, new Vortice.Direct3D.FeatureLevel[1] { Vortice.Direct3D.FeatureLevel.Level_11_0 }, out ID3D11Device warpD3d, out ID3D11DeviceContext warpContext).CheckError();
			using (IDXGIDevice warpDxgi = warpD3d.QueryInterface<IDXGIDevice>())
			{
				device = d2dFactory.CreateDevice(warpDxgi);
			}
			warpContext.Dispose();
			warpD3d.Dispose();
			ctx = device.CreateDeviceContext(DeviceContextOptions.None);
			ctx.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
			foreach ((string key, Func<ID2D1DeviceContext, GlyphData?> make) in glyphJobs.GetConsumingEnumerable())
			{
				GlyphData? data = null;
				try
				{
					data = make(ctx);
				}
				catch (Exception)
				{
				}
				lock (glyphGate)
				{
					glyphPending.Remove(key);
					if (data != null && !glyphDisposed)
					{
						glyphReady[key] = data;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		finally
		{
			ctx?.Dispose();
			device?.Dispose();
		}
	}

	private Glyph? Cached(string key, Func<ID2D1DeviceContext, GlyphData?> make)
	{
		GlyphData? ready = null;
		lock (glyphGate)
		{
			if (glyphs.TryGetValue(key, out Glyph value))
			{
				List<string> list = glyphOrder;
				if (list[list.Count - 1] != key)
				{
					glyphOrder.Remove(key);
					glyphOrder.Add(key);
				}
				return value;
			}
			if (glyphDisposed)
			{
				return null;
			}
			if (glyphReady.TryGetValue(key, out GlyphData data))
			{
				glyphReady.Remove(key);
				ready = data;
			}
			else
			{
				if (!glyphPending.Contains(key))
				{
					glyphPending.Add(key);
					try
					{
						glyphJobs.Add((key, make));
					}
					catch (InvalidOperationException)
					{
						glyphPending.Remove(key);
					}
				}
				return null;
			}
		}
		Glyph? glyph;
		try
		{
			glyph = UploadGlyph(ready);
		}
		catch (Exception)
		{
			return null;
		}
		if (glyph == null)
		{
			return null;
		}
		lock (glyphGate)
		{
			if (glyphDisposed)
			{
				glyph.Dispose();
				return null;
			}
			glyphs[key] = glyph;
			glyphOrder.Add(key);
			if (glyphOrder.Count > 128)
			{
				string key2 = glyphOrder[0];
				glyphOrder.RemoveAt(0);
				if (glyphs.Remove(key2, out Glyph value2))
				{
					needsMips.Remove(value2.view);
					value2.Dispose();
				}
			}
		}
		return glyph;
	}

	// Env-gated MakeGlyph segment timing (MELORA_GLYPH_TIMING=1): totals are
	// logged once at Dispose to find where glyph creation time actually goes.
	private readonly bool glyphTiming = Environment.GetEnvironmentVariable("MELORA_GLYPH_TIMING") != null;

	private long glyphCoverageTicks;

	private long glyphBlurTicks;

	private long glyphUploadTicks;

	private long glyphMaxTicks;

	private int glyphMade;

	private GlyphData? MakeGlyphData(ID2D1DeviceContext rasterDc, Vector2 size, float fontSize, Action<ID2D1DeviceContext, Vector2, ID2D1Brush> draw)
	{
		long gt0 = glyphTiming ? Stopwatch.GetTimestamp() : 0;
		long gt2 = 0;
		float pad = MathF.Ceiling(fontSize * 0.15f);
		int num = (int)(MathF.Ceiling(size.X) + pad * 2f);
		int num2 = (int)(MathF.Ceiling(size.Y) + pad * 2f);
		if (num >= 8192 || num2 >= 8192 || num <= 0 || num2 <= 0)
		{
			return null;
		}
		int num3 = num * num2;
		byte[] array = Coverage(rasterDc, num, num2, delegate(ID2D1DeviceContext ctx)
		{
			using ID2D1SolidColorBrush arg = ctx.CreateSolidColorBrush(new Color4(1f, 1f, 1f));
			draw(ctx, new Vector2(pad, pad), arg);
		});
		long gt1 = glyphTiming ? Stopwatch.GetTimestamp() : 0;
		float[] array2 = ArrayPool<float>.Shared.Rent(num3);
		byte[] array3 = new byte[num3 * 4];
		try
		{
			for (int num4 = 0; num4 < num3; num4++)
			{
				array2[num4] = (int)array[num4];
			}
			float num5 = fontSize * 0.16f / 2f;
			int num6 = Math.Max(1, (int)MathF.Round(MathF.Sqrt(12f * num5 * num5 / 3f + 1f)));
			// Two passes read as smooth as three at word scale and cost a third
			// less; very large glyphs get one. (Blur measured ~9ms of the ~14ms
			// per-glyph creation cost before this.)
			int blurPasses = (num3 > 600000) ? 1 : 2;
			for (int num7 = 0; num7 < blurPasses; num7++)
			{
				BoxBlur(array2, num, num2, num6 | 1);
			}
			gt2 = glyphTiming ? Stopwatch.GetTimestamp() : 0;
			for (int num8 = 0; num8 < num3; num8++)
			{
				float num9 = (float)(int)array[num8] / 255f;
				float num10 = array2[num8] / 255f;
				array3[num8 * 4] = array[num8];
				array3[num8 * 4 + 1] = (byte)Math.Clamp(MathF.Round((num9 + num10 * (1f - num9)) * 255f), 0f, 255f);
				array3[num8 * 4 + 2] = byte.MaxValue;
				array3[num8 * 4 + 3] = byte.MaxValue;
			}
			// Texture creation + upload happen on the stage thread (UploadGlyph);
			// this worker half is rasterize + blur only.
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(array);
			ArrayPool<float>.Shared.Return(array2);
		}
		return new GlyphData(array3, num, num2, pad, size, fontSize, glyphTiming ? gt1 - gt0 : 0, glyphTiming ? gt2 - gt1 : 0);
	}

	private Glyph? UploadGlyph(GlyphData data)
	{
		long u0 = glyphTiming ? Stopwatch.GetTimestamp() : 0;
		ID3D11Texture2D texture = device.CreateTexture2D(new Texture2DDescription(Format.R8G8B8A8_UNorm, (uint)data.Width, (uint)data.Height, 1u, 0u, BindFlags.ShaderResource | BindFlags.RenderTarget, ResourceUsage.Default, CpuAccessFlags.None, 1u, 0u, ResourceOptionFlags.GenerateMips));
		context.UpdateSubresource(data.Rgba, texture, 0u, (uint)(data.Width * 4));
		ID3D11ShaderResourceView view = device.CreateShaderResourceView(texture);
		needsMips.Add(view);
		if (glyphTiming)
		{
			long u1 = Stopwatch.GetTimestamp();
			glyphCoverageTicks += data.CoverageTicks;
			glyphBlurTicks += data.BlurTicks;
			glyphUploadTicks += u1 - u0;
			glyphMade++;
			glyphMaxTicks = Math.Max(glyphMaxTicks, data.CoverageTicks + data.BlurTicks + (u1 - u0));
		}
		return new Glyph(texture, view, new Vector2(data.Width / data.FontSize / 2f, data.Height / data.FontSize / 2f), new Vector4(data.Pad / data.Width, data.Pad / data.Height, data.Size.X / data.Width, data.Size.Y / data.Height));
	}

	private unsafe byte[] Coverage(ID2D1DeviceContext rasterDc, int width, int height, Action<ID2D1DeviceContext> draw)
	{
		// Rasterize on the caller's WARP (software) context - the glyph worker's:
		// the copy+Map below then touches only CPU memory. On the hardware context
		// the same steps drained the whole GPU pipeline behind the stage.
		PixelFormat pixelFormat = new PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied);
		using ID2D1Bitmap1 iD2D1Bitmap = rasterDc.CreateBitmap(new SizeI(width, height), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.Target | BitmapOptions.CannotDraw));
		using ID2D1Bitmap1 iD2D1Bitmap2 = rasterDc.CreateBitmap(new SizeI(width, height), IntPtr.Zero, 0u, new BitmapProperties1(pixelFormat, 96f, 96f, BitmapOptions.CannotDraw | BitmapOptions.CpuRead));
		rasterDc.Target = iD2D1Bitmap;
		rasterDc.BeginDraw();
		rasterDc.Clear(new Color4(0f, 0f, 0f, 0f));
		draw(rasterDc);
		rasterDc.EndDraw();
		rasterDc.Target = null;
		iD2D1Bitmap2.CopyFromBitmap(iD2D1Bitmap);
		MappedRectangle mappedRectangle = iD2D1Bitmap2.Map(MapOptions.Read);
		byte[] array = ArrayPool<byte>.Shared.Rent(width * height);
		for (int i = 0; i < height; i++)
		{
			byte* ptr = (byte*)(mappedRectangle.Bits + (nint)(i * mappedRectangle.Pitch));
			for (int j = 0; j < width; j++)
			{
				array[i * width + j] = ptr[j * 4 + 3];
			}
		}
		iD2D1Bitmap2.Unmap();
		return array;
	}

	private static Draw Plain(Glyph glyph, Vector2 center, float size, Vector3 ink, float alpha, float angle = 0f, float shadow = 0f, float glow = 0f)
	{
		return new Draw
		{
			Glyph = glyph,
			Center = center,
			Size = size,
			Ink = ink,
			BarInk = ink,
			BarText = ink,
			Alpha = alpha,
			Angle = angle,
			Shadow = shadow,
			Glow = glow
		};
	}

	private static Vector3 Mix(Vector3 a, Vector3 b, float t)
	{
		return a + (b - a) * t;
	}

	private static Vector3 Rgb(Ink c)
	{
		return new Vector3((float)c.R, (float)c.G, (float)c.B);
	}

	private static double Overshoot(double t)
	{
		double num = 2.2;
		double num2 = t - 1.0;
		return 1.0 + (num + 1.0) * num2 * num2 * num2 + num * num2 * num2;
	}

	internal static float Seeded(int id, int salt)
	{
		int num = (int)(id * 2654435761u + (long)salt * 40503L + 7);
		int num2 = (num ^ (num >>> 13)) * 1597334677;
		return (float)((uint)(num2 ^ (num2 >>> 15)) % 10000u) / 10000f;
	}

	private StarMap Stars(IReadOnlyList<LyricWord> words)
	{
		(double, int, StarMap)? tuple = this.starMap;
		if (tuple.HasValue)
		{
			(double, int, StarMap) valueOrDefault = tuple.GetValueOrDefault();
			if (valueOrDefault.Item2 == words.Count && valueOrDefault.Item1 == words[0].Start)
			{
				return valueOrDefault.Item3;
			}
		}
		StarMap starMap = new StarMap();
		List<int> list = new List<int>();
		List<(int x, int y)> cells = new List<(int, int)>();
		int i;
		for (i = 0; i < words.Count; i++)
		{
			LyricWord lyricWord = words[i];
			bool flag = i == 0 || lyricWord.Line != words[i - 1].Line;
			bool flag2 = i > 0 && lyricWord.Start - words[i - 1].End > 1.8;
			if (i == 0 || (flag && list.Count >= 12) || flag2 || list.Count >= 20)
			{
				starMap.GroupStart.Add(i);
				list.Clear();
			}
			starMap.Group.Add(starMap.GroupStart.Count - 1);
			starMap.Big.Add((i + 1 == words.Count || words[i + 1].Line != lyricWord.Line) && CodeLine.Length(lyricWord.Text) >= 3);
			(int, int) tuple2 = (4, 1);
			Vector2 item = new Vector2(0.5f, 0.5f);
			if (list.Count > 0)
			{
				int index = list[list.Count - 1];
				float num = float.NegativeInfinity;
				for (int y = 0; y < 3; y++)
				{
					int x;
					for (x = 0; x < 8; x++)
					{
						if (!list.Any(delegate(int k)
						{
							(int, int) tuple4 = cells[k];
							int num8 = x;
							int num9 = y;
							return tuple4.Item1 == num8 && tuple4.Item2 == num9;
						}))
						{
							(int, int) tuple3 = (x, y);
							float num2 = 0f - MathF.Abs(Hop(tuple3, cells[index]) - 1.9f);
							float num3 = Seeded(i, 30 + x * 16 + y) * 0.9f;
							float num4 = ((y != cells[index].y) ? 0.7f : 0f);
							float num5 = num2 + num3 + num4;
							if (num5 > num)
							{
								num = num5;
								tuple2 = tuple3;
							}
						}
					}
				}
				item = CellPoint(tuple2, 20);
			}
			cells.Add(tuple2);
			int? item2 = null;
			if (list.Count >= 2 && Seeded(i, 7) < 0.55f)
			{
				int num6 = -1;
				for (int num7 = 0; num7 < list.Count - 1; num7++)
				{
					if (num6 < 0 || Hop(tuple2, cells[list[num7]]) < Hop(tuple2, cells[num6]))
					{
						num6 = list[num7];
					}
				}
				if (num6 >= 0 && Hop(tuple2, cells[num6]) < 2.7f)
				{
					item2 = num6;
				}
			}
			starMap.Point.Add(item);
			starMap.Extra.Add(item2);
			list.Add(i);
		}
		this.starMap = (words[0].Start, words.Count, starMap);
		return starMap;
		Vector2 CellPoint((int x, int y) c, int salt)
		{
			Vector2 vector = new Vector2(Seeded(i, salt), Seeded(i, salt + 1)) - new Vector2(0.5f);
			return (new Vector2(c.x, c.y) + new Vector2(0.5f) + vector * 0.62f) / new Vector2(8f, 3f);
		}
		static float Hop((int x, int y) a, (int x, int y) b)
		{
			Vector2 vector = new Vector2(a.x - b.x, (float)(a.y - b.y) * 1.4f);
			return MathF.Sqrt(vector.X * vector.X + vector.Y * vector.Y);
		}
	}

	private List<Draw> Constellation(LyricsScene scene, float width, float height)
	{
		List<Draw> output = new List<Draw>();
		IReadOnlyList<LyricWord> words = scene.Words;
		WordClock wordClock = new WordClock(words, scene.Position);
		if (words.Count == 0 || wordClock.Index < 0)
		{
			return output;
		}
		StarMap map = Stars(words);
		int index = wordClock.Index;
		int num = map.GroupStart[map.Group[index]];
		float num2 = (float)wordClock.SinceStart;
		float fading = (float)wordClock.Shown(index);
		Vector3 vector = Rgb(scene.Inks.Now);
		Vector3 vector2 = Rgb(scene.Inks.Past);
		float areaW = width * (0.55f + 0.5f * scene.Scatter);
		float areaH = height * 0.4f;
		float unit = MathF.Max(height * 0.00055f, 0.7f);
		if (num < index)
		{
			for (int i = num + 1; i <= index; i++)
			{
				bool flag = i == index;
				float reach = (flag ? MathF.Min(num2 / 0.13f, 1f) : 1f);
				float num3 = (flag ? MathF.Max(1f - num2 / 0.45f, 0f) : 0f);
				float bright = 0.62f + 0.38f * num3;
				Vector3 ink = Mix(vector2, vector, num3);
				Link(Spot(i - 1), Spot(i));
				int? num4 = map.Extra[i];
				if (num4.HasValue)
				{
					int valueOrDefault = num4.GetValueOrDefault();
					Link(Spot(valueOrDefault), Spot(i));
				}
				void Link(Vector2 a, Vector2 b)
				{
					Stroke(a, a + (b - a) * reach, ink, bright * fading, unit, unit * 3.2f);
				}
			}
			if (num2 < 0.2f)
			{
				Glyph glyph = SymbolGlyph("sparkle", height * 0.04f);
				if (glyph != null)
				{
					Vector2 vector3 = Spot(index - 1);
					Vector2 vector4 = Spot(index);
					Vector2 center = vector3 + (vector4 - vector3) * MathF.Min(num2 / 0.13f, 1f);
					output.Add(Plain(glyph, center, height * 0.028f, vector, (1f - MathF.Max(num2 - 0.13f, 0f) / 0.07f) * fading, num2 * 9f, 0f, 1f));
				}
			}
		}
		LyricsBackdrop backdrop = scene.Backdrop;
		bool flag2 = (uint)backdrop <= 1u;
		float shadow = (flag2 ? 0f : 0.5f);
		for (int j = num; j <= index; j++)
		{
			LyricWord lyricWord = words[j];
			bool flag3 = map.Big[j];
			Vector2 vector5 = Spot(j);
			bool flag4 = j == index;
			float num5 = (flag4 ? 0f : ((j == index - 1) ? MathF.Min(num2 / 0.1f, 1f) : 1f));
			float num6 = height * (flag3 ? 0.125f : 0.05f);
			float num7 = height * (flag3 ? 0.047f : 0.021f);
			float x = num6 + (num7 - num6) * num5;
			float num8 = UnitWidth(lyricWord.Text);
			float num9 = MathF.Min(x, width * 0.42f / MathF.Max(num8, 0.01f));
			Vector3 ink2 = Mix(vector, vector2, num5);
			float num10 = (flag3 ? 0.82f : 0.7f);
			float num11 = (flag4 ? MathF.Min(num2 / 0.05f, 1f) : (1f + (num10 - 1f) * num5)) * fading;
			float num12 = Seeded(j, 11) * 6.28f;
			float num13 = 1.3f + Seeded(j, 12) * 1.4f;
			float num14 = 0.5f + 0.5f * MathF.Sin((float)scene.Time * num13 + num12);
			float num15 = (flag4 ? MathF.Max(1f - num2 / 0.22f, 0f) : 0f);
			float num16 = (flag4 ? 0.034f : (flag3 ? 0.024f : 0.017f));
			float num17 = height * num16 * (1f + 0.5f * num15);
			float num18 = num17 * ((flag4 ? 1.9f : 1.05f) + (flag4 ? 0.5f : 0.75f) * num14 + 2.2f * num15);
			float alpha = ((flag4 ? 0.85f : 0.3f) + (flag4 ? 0.15f : 0.42f) * num14) * num11;
			Stroke(vector5 - new Vector2(num18, 0f), vector5 + new Vector2(num18, 0f), ink2, alpha, unit * 0.9f, unit * 3.4f, taper: true);
			Stroke(vector5 - new Vector2(0f, num18), vector5 + new Vector2(0f, num18), ink2, alpha, unit * 0.9f, unit * 3.4f, taper: true);
			if (flag4)
			{
				float num19 = 1f - MathF.Pow(1f - MathF.Min(num2 / 0.2f, 1f), 3f);
				float num20 = height * 0.044f * (0.35f + 0.65f * num19);
				float num21 = unit * 5f;
				float num22 = num20 + unit + num21 * 2.4f + 2f;
				output.Add(new Draw
				{
					Glyph = lineGlyph,
					Center = vector5,
					Size = 1f,
					Ink = vector,
					BarInk = vector,
					BarText = vector,
					Alpha = (0.5f + 0.5f * num15) * fading,
					Stretch = new Vector2(num22, num22),
					Glow = num21,
					Shape = Shape.Ring,
					Stroke = unit,
					Radius = num20
				});
			}
			Glyph glyph2 = SymbolGlyph("sparkle", num17);
			if (glyph2 != null)
			{
				output.Add(Plain(glyph2, vector5, num17, ink2, num11, 0f, 0f, flag4 ? 1f : (0.35f + 0.5f * num14)));
			}
			float num23 = num8 * num9;
			float x2 = MathF.Min(MathF.Max(vector5.X + (map.Point[j].X - 0.5f) * (0f - num23) * 0.7f, num23 / 2f + width * 0.03f), width - num23 / 2f - width * 0.03f);
			float y = vector5.Y + num17 * 0.6f + num9 * 0.62f + (flag4 ? (height * 0.018f) : 0f);
			Glyph glyph3 = TextGlyph(lyricWord.Text, Face.Word, num9);
			if (glyph3 != null)
			{
				output.Add(Plain(glyph3, new Vector2(x2, y), num9, ink2, num11, 0f, shadow, flag4 ? (0.3f + 0.6f * num15) : 0f));
			}
		}
		return output;
		Vector2 Spot(int index2)
		{
			return new Vector2(width / 2f + (map.Point[index2].X - 0.5f) * areaW, height * (float)scene.Centre + (map.Point[index2].Y - 0.5f) * areaH);
		}
		void Stroke(Vector2 a, Vector2 b, Vector3 vector7, float num25, float half, float glow, bool taper = false)
		{
			Vector2 vector6 = b - a;
			float num24 = vector6.Length();
			if (num24 > 0.5f && num25 > 0.003f)
			{
				output.Add(new Draw
				{
					Glyph = lineGlyph,
					Center = (a + b) / 2f,
					Size = 1f,
					Ink = vector7,
					BarInk = vector7,
					BarText = vector7,
					Alpha = num25,
					Angle = MathF.Atan2(vector6.Y, vector6.X),
					Stretch = new Vector2(num24 / 2f, half + glow * 2.4f + 2f),
					Glow = glow,
					Shape = Shape.Line,
					Stroke = half,
					Taper = taper
				});
			}
		}
	}

	private void Draws(LyricsScene scene, float width, float height, double position, float weight, List<Draw> output)
	{
		IReadOnlyList<LyricWord> words = scene.Words;
		if (words.Count == 0)
		{
			return;
		}
		WordClock wordClock = new WordClock(words, position);
		int num = Math.Max(wordClock.Index - 2, 0);
		int num2 = Math.Min(wordClock.Index + 2, words.Count - 1);
		if (num > num2)
		{
			return;
		}
		Vector3 vector = Rgb(scene.Inks.Now);
		Vector3 b = Rgb(scene.Inks.Past);
		Vector3 vector2 = Rgb(scene.Inks.Next);
		LyricsBackdrop backdrop = scene.Backdrop;
		bool flag = (uint)backdrop <= 1u;
		bool flag2 = flag;
		float shadow = (flag2 ? 0f : 0.5f);
		bool flag3 = scene.Style == LyricsStyle.Lens;
		float num3 = height * (flag3 ? 0.18f : 0.26f);
		float num4 = width * (flag3 ? 0.56f : 0.86f);
		float num5 = (float)Math.Max(wordClock.SinceStart, 0.0);
		bool flag4 = MathF.Max(vector.X, MathF.Max(vector.Y, vector.Z)) - MathF.Min(vector.X, MathF.Min(vector.Y, vector.Z)) > 0.14f;
		bool flag5 = flag3 && wordClock.Index >= 0 && (wordClock.Index == 0 || words[wordClock.Index].Line != words[wordClock.Index - 1].Line);
		string? currentTranslation = null;
		if (scene.Translations != null && wordClock.Index >= 0 && scene.Translations.TryGetValue(wordClock.LineOf(wordClock.Index).Start, out string? translation) && !string.IsNullOrWhiteSpace(translation))
		{
			currentTranslation = translation;
		}
		float yLift = (currentTranslation != null) ? num3 * 0.34f : 0f;
		for (int i = num; i <= num2; i++)
		{
			LyricWord word = words[i];
			bool flag6 = i == 0 || word.Line != words[i - 1].Line;
			float num6 = (float)((double)i - wordClock.Scroll);
			float num7 = 1f;
			if (flag5)
			{
				if (i == wordClock.Index)
				{
					num6 = 0f;
					// The new line used to pop in over 0.05 s while the old one vanished
					// over 0.1 s - at desktop frame rates that is a cut, not a move.
					// Cross-fading both over a fifth of a second reads as the line
					// handing over instead.
					num7 = MathF.Min(num5 / 0.12f, 1f);
				}
				else if (i < wordClock.Index)
				{
					num6 = i - wordClock.Index + 1;
					num7 = MathF.Max(1f - num5 / 0.22f, 0f);
				}
			}
			else if (flag3 && wordClock.Index >= 0 && i < wordClock.Index && word.Line != words[wordClock.Index].Line)
			{
				num7 = 0f;
			}
			float num8 = MathF.Min(MathF.Abs(num6), 1f);
			float num9 = (float)wordClock.Shown(i) * MathF.Max(1f - MathF.Max(MathF.Abs(num6) - 1f, 0f) / 0.5f, 0f) * num7;
			if (!(num9 > 0.002f))
			{
				continue;
			}
			string text = (scene.Pictures ? WordPictures.Symbol(word.Text) : null);
			float num10 = UnitWidth(word.Text) * num3;
			float num11 = ((text == null) ? 0f : (num3 * (flag3 ? 0.62f : 0.56f)));
			float num12 = ((text == null) ? 0f : (num11 * (flag3 ? 1.22f : 1.3f)));
			float num13 = MathF.Min(1f, num4 / (num10 + num12));
			float num14 = ((!(num6 < 0f)) ? (flag3 ? 0.62f : 0.66f) : (flag3 ? 0.5f : 0.66f));
			float num15 = (1f - num14 * num8) * num13;
			float num16 = height * (flag3 ? 0.165f : 0.208f);
			float num17 = height * (flag3 ? 0.148f : 0.208f);
			float y = height * (float)scene.Centre + ((num6 < 0f) ? (num6 * num16) : (num6 * num17)) - yLift;
			float size = num3 * num15;
			float num18 = ((!flag6) ? ((Seeded(word.Id, 3) - 0.5f) * 2f * width * scene.Scatter * (0.14f + 0.08f * num8)) : 0f);
			float tilt = (Seeded(word.Id, 1) - 0.5f) * 2f * scene.Tilt * 0.1f;
			float swing = ((i == wordClock.Index) ? ((Seeded(word.Id, 2) - 0.5f) * 2f * scene.Tilt * 0.3f * MathF.Exp((0f - num5) / 0.09f)) : 0f);
			float num19 = ((flag3 && num6 > 0.55f) ? MathF.Min((num6 - 0.55f) / 0.3f, 1f) : 0f);
			float num20 = ((flag3 && flag6 && num6 <= 0.01f) ? MathF.Max(1f - num8 * 2.2f, 0f) : 0f);
			float bar = MathF.Max(num19, num20);
			bool flag7 = num20 > num19 || !flag4;
			Vector3 ink = ((num6 < 0f) ? Mix(vector, b, num8) : Mix(vector, flag3 ? vector : vector2, num8));
			bool flag8 = scene.Backdrop == LyricsBackdrop.White;
			Vector3 barInk = (flag7 ? new Vector3(flag8 ? 0.87f : 0.13f) : vector);
			bool flag9 = vector.X * 0.2126f + vector.Y * 0.7152f + vector.Z * 0.0722f > 0.5f;
			Vector3 barText = (flag7 ? ink : (flag9 ? new Vector3(0.05f, 0.05f, 0.09f) : new Vector3(1f)));
			float num21 = ((num6 < 0f) ? (1f - 0.2f * num8) : 1f);
			float alpha = num9 * num21 * weight;
			float num22 = ((num6 > 0f) ? MathF.Min(num6 * 2f, 1f) : 0f);
			bool flag10 = flag3 && Seeded(word.Id, 4) > 0.3f;
			float num23 = num10 * num15;
			float num24 = ((text == null) ? 0f : (flag3 ? 1f : (1f - MathF.Min(MathF.Max(num6, 0f) * 2.5f, 1f))));
			float num25 = num12 * num15 / 2f * num24;
			float textX = width / 2f + num18 + (flag10 ? num25 : (0f - num25));
			Add(italicFace: false, 1f - num22);
			Add(italicFace: true, num22);
			if (text != null && num24 > 0f)
			{
				Glyph glyph = SymbolGlyph(text, num11 * num15);
				if (glyph != null)
				{
					float num26 = ((!flag3 && i == wordClock.Index) ? ((float)Overshoot(Math.Min(wordClock.SinceStart / 0.26, 1.0))) : 1f);
					float num27 = num23 / 2f + num12 * num15 * 0.6f;
					float x = (flag10 ? (textX - num27) : (textX + num27));
					float num28 = ((!flag3) ? 1f : ((i == wordClock.Index) ? 0.85f : 0.45f));
					output.Add(Plain(glyph, new Vector2(x, y), num11 * num15 * num26, ink, alpha * num24 * num28, tilt + swing, shadow));
				}
			}
			void Add(bool italicFace, float amount)
			{
				if (amount > 0.002f)
				{
					Glyph glyph2 = TextGlyph(word.Text, italicFace ? Face.WordItalic : Face.Word, size);
					if (glyph2 != null)
					{
						output.Add(new Draw
						{
							Glyph = glyph2,
							Center = new Vector2(textX, y),
							Size = size,
							Ink = ink,
							BarInk = barInk,
							BarText = barText,
							Bar = bar,
							Shadow = shadow,
							Alpha = alpha * amount,
							Angle = tilt + swing
						});
					}
				}
			}
		}

		// Translated second line under the current word (stack lifted above when
		// present), fading out as the line ends so it never fights the next line.
		if (currentTranslation != null && wordClock.Index >= 0)
		{
			int lineEndIndex = wordClock.LineOf(wordClock.Index).End - 1;
			double lineEnd = (lineEndIndex >= wordClock.Index) ? words[lineEndIndex].End : position;
			float endFade = Math.Clamp((float)((lineEnd - position) / 0.4), 0f, 1f);
			float translationAlpha = (float)wordClock.Shown(wordClock.Index) * 0.55f * endFade * weight;
			if (translationAlpha > 0.01f)
			{
				float translationSize = num3 * 0.30f;
				Glyph? translationGlyph = TextGlyph(currentTranslation, Face.Word, translationSize);
				if (translationGlyph != null)
				{
					output.Add(Plain(translationGlyph, new Vector2(width / 2f, height * (float)scene.Centre + num3 * 0.62f), translationSize, Mix(vector, b, 0.45f), translationAlpha, 0f, shadow * 0.5f));
				}
			}
		}

		// Interlude: in a long gap between lines the word stack is empty (the last
		// line has faded, the next has not appeared yet), so count down to it
		// instead of leaving a bare backdrop. Same windows the words use: the
		// previous line is gone by End+1.05, the next fades in from Start-0.45.
		LyricWord? nextWord = null;
		double gapStart = 0.0;
		if (wordClock.Index < 0 && words.Count > 0)
		{
			nextWord = words[0];
		}
		else if (wordClock.Index + 1 < words.Count)
		{
			nextWord = words[wordClock.Index + 1];
			gapStart = words[wordClock.Index].End;
		}
		if (nextWord != null)
		{
			double gap = nextWord.Start - gapStart;
			double remaining = nextWord.Start - position;
			if (gap > 1.8 && remaining > 0.45 && remaining < gap - 1.0)
			{
				float fadeIn = Math.Clamp((float)((position - gapStart - 1.0) / 0.3), 0f, 1f);
				float fadeOut = Math.Clamp((float)((remaining - 0.45) / 0.3), 0f, 1f);
				float alpha = 0.75f * MathF.Min(fadeIn, fadeOut) * weight;
				if (alpha > 0.01f)
				{
					Glyph glyph = TextGlyph(((int)Math.Ceiling(remaining)).ToString(), Face.Word, num3 * 0.34f);
					if (glyph != null)
					{
						output.Add(Plain(glyph, new Vector2(width / 2f, height * (float)scene.Centre), num3 * 0.34f, vector, alpha, 0f, shadow));
					}
				}
			}
		}
	}

	private List<Draw> Terminal(LyricsScene scene, float width, float height)
	{
		List<Draw> output = new List<Draw>();
		WordClock wordClock = new WordClock(scene.Words, scene.Position);
		float num = height * 0.072f;
		float num2 = ((wordClock.Index >= 0) ? ((float)wordClock.Shown(wordClock.Index)) : 0f);
		Vector3 vector = Rgb(scene.Inks.Now);
		Vector3 vector2 = Rgb(scene.Inks.Past);
		Vector3 vector3 = Rgb(scene.Inks.Cursor);
		float num3 = UnitWidth("0", Face.Mono);
		foreach (TerminalLayout.Row item3 in TerminalLayout.Rows(wordClock))
		{
			(double, double, double) tuple = TerminalLayout.Look(item3.Slot);
			int num4 = (item3.Finished ? item3.Line.Code.Sum<(string, CodeLine.Kind)>(((string Text, CodeLine.Kind Kind) r) => CodeLine.Length(r.Text)) : (CodeLine.Length(item3.Line.Plain) + 1));
			float num5 = (float)num4 * num * 0.6f;
			float num6 = MathF.Min(1f, width * 0.86f / num5) * (float)tuple.Item1;
			float num7 = (float)tuple.Item3 * num2;
			if (!(num7 > 0.002f))
			{
				continue;
			}
			float size = num * num6;
			float step = num3 * size;
			float left = width / 2f - (float)num4 * step / 2f;
			float y = height * ((float)scene.Centre + (float)tuple.Item2);
			bool flag = item3.Slot > -0.5;
			Vector3 vector4 = (flag ? vector : vector2);
			float glow = (flag ? 0.45f : 0f);
			int at = 0;
			if (item3.Finished)
			{
				foreach (var item4 in item3.Line.Code)
				{
					string item = item4.Text;
					CodeLine.Kind item2 = item4.Kind;
					string text = item;
					Run(text, item2 switch
					{
						CodeLine.Kind.Keyword => vector3, 
						CodeLine.Kind.Plain => vector4, 
						_ => vector2, 
					}, num7 * ((item2 == CodeLine.Kind.Comment) ? 0.55f : 1f));
				}
			}
			else
			{
				Run(new string(WordTiming.Characters(item3.Line.Plain).Take(item3.Typed).SelectMany((string c) => c)
					.ToArray()), vector4, num7);
				if (item3.Block)
				{
					Run("█", vector3, num7);
				}
				else
				{
					at++;
				}
			}
			void Run(string text2, Vector3 colour, float alpha)
			{
				int num8 = CodeLine.Length(text2);
				if (num8 > 0 && text2.Trim().Length > 0 && alpha > 0.002f)
				{
					Glyph glyph = TextGlyph(text2, Face.Mono, size);
					if (glyph != null)
					{
						output.Add(Plain(glyph, new Vector2(left + ((float)at + (float)num8 / 2f) * step, y), size, colour, alpha, 0f, 0f, glow));
					}
				}
				at += num8;
			}
		}
		return output;
	}

	private List<Draw> Lines(LyricsScene scene, float width, float height)
	{
		List<Draw> list = new List<Draw>();
		List<(int, string, bool)> list2 = LinesLayout.Around(new WordClock(scene.Words, scene.Position));
		if (list2.Count == 0)
		{
			return list;
		}
		float num = height * 0.085f;
		float num2 = height * 0.05f;
		float num3 = width * 0.88f;
		float num4 = num * 1.21f;
		float num5 = (float)list2.Count * num4 + (float)(list2.Count - 1) * num2;
		float num6 = (height - num5) / 2f;
		for (int i = 0; i < list2.Count; i++)
		{
			(int, string, bool) tuple = list2[i];
			string item = tuple.Item2;
			bool item2 = tuple.Item3;
			float x = UnitWidth(item, Face.Lines) * num;
			float num7 = num * MathF.Max(MathF.Min(1f, num3 / MathF.Max(x, 1f)), 0.5f);
			Glyph glyph = TextGlyph(item, Face.Lines, num7);
			if (glyph != null)
			{
				list.Add(Plain(glyph, new Vector2(width / 2f, num6 + (float)i * (num4 + num2) + num4 / 2f), num7, Vector3.One, item2 ? 1f : 0.4f));
			}
		}
		return list;
	}

	// The station, trace and paper marks behind Metro, Waveform and Collage.
	// Drawn by hand for Melora; created by kausik.
	private Draw InkLine(Vector2 a, Vector2 b, float thickness, Vector3 ink, float alpha, float glow = 0f, float spread = 0f)
	{
		Vector2 d = b - a;
		float half = thickness * 0.5f;
		return new Draw
		{
			Glyph = lineGlyph,
			Center = (a + b) * 0.5f,
			Stretch = new Vector2(d.Length() * 0.5f + half, half + 1.6f + spread),
			Ink = ink,
			BarInk = ink,
			BarText = ink,
			Stroke = half,
			Glow = glow,
			Alpha = alpha,
			Angle = MathF.Atan2(d.Y, d.X),
			Shape = Shape.Line
		};
	}

	private Draw InkDot(Vector2 center, float radius, Vector3 ink, float alpha, float glow = 0f)
	{
		return new Draw
		{
			Glyph = lineGlyph,
			Center = center,
			Stretch = new Vector2(radius + glow * 2f + 2.2f),
			Radius = 0f,
			Stroke = radius,
			Ink = ink,
			BarInk = ink,
			BarText = ink,
			Glow = glow,
			Alpha = alpha,
			Shape = Shape.Ring
		};
	}

	private Draw InkRing(Vector2 center, float radius, float thickness, Vector3 ink, float alpha, float glow = 0f)
	{
		float half = thickness * 0.5f;
		return new Draw
		{
			Glyph = lineGlyph,
			Center = center,
			Stretch = new Vector2(radius + half + glow * 2f + 2f),
			Radius = radius,
			Stroke = half,
			Ink = ink,
			BarInk = ink,
			BarText = ink,
			Glow = glow,
			Alpha = alpha,
			Shape = Shape.Ring
		};
	}

	private static Draw Card(Glyph glyph, Vector2 center, float size, float angle, Vector3 paper, Vector3 ink, float alpha, float glow = 0f)
	{
		return new Draw
		{
			Glyph = glyph,
			Center = center,
			Size = size,
			Ink = paper,
			BarInk = paper,
			BarText = ink,
			Bar = 1f,
			Pad = new Vector2(size * 0.17f, size * 0.09f),
			Alpha = alpha,
			Angle = angle,
			Glow = glow
		};
	}

	private List<Draw> Waveform(LyricsScene scene, float width, float height)
	{
		List<Draw> output = new List<Draw>();
		IReadOnlyList<LyricWord> words = scene.Words;
		if (words.Count == 0)
		{
			return output;
		}
		WordClock clock = new WordClock(words, scene.Position);
		int index = clock.Index;
		Vector3 now = Rgb(scene.Inks.Now);
		Vector3 past = Rgb(scene.Inks.Past);
		Vector3 next = Rgb(scene.Inks.Next);
		Vector3 accent = Rgb(scene.Inks.Cursor);
		bool dark = scene.Backdrop != LyricsBackdrop.White;
		Vector3 trace = Mix(accent, dark ? Vector3.One : new Vector3(0f), dark ? 0.3f : 0.28f);
		float mid = height * Math.Clamp((float)scene.Centre, 0.34f, 0.66f);
		float amplitude = height * 0.115f;
		float phase = (float)(scene.Time * 0.4);
		float turns = MathF.PI * 2f * 2.4f;
		float Wave(float x)
		{
			float u = Math.Clamp(x / width, 0f, 1f);
			return mid + amplitude * MathF.Sin(u * MathF.PI) * MathF.Sin(u * turns + phase);
		}
		float Slope(float x)
		{
			return (Wave(x + 2f) - Wave(x - 2f)) / 4f;
		}
		int steps = 72;
		Vector2 previous = new Vector2(0f, Wave(0f));
		for (int i = 1; i <= steps; i++)
		{
			float x = width * (float)i / (float)steps;
			Vector2 point = new Vector2(x, Wave(x));
			output.Add(InkLine(previous, point, 1.2f, trace, 0.22f, 22f, 22f));
			previous = point;
		}
		previous = new Vector2(0f, Wave(0f));
		for (int i = 1; i <= steps; i++)
		{
			float x = width * (float)i / (float)steps;
			Vector2 point = new Vector2(x, Wave(x));
			output.Add(InkLine(previous, point, 2.1f, trace, 0.55f));
			previous = point;
		}
		for (int i = 0; i <= 88; i++)
		{
			float x = width * (float)i / 88f;
			float y = Wave(x);
			float u = Math.Clamp(x / width, 0f, 1f);
			float tick = 2.5f + 7f * MathF.Abs(MathF.Sin((float)i * 1.63f + phase * 1.7f)) * MathF.Sin(u * MathF.PI);
			output.Add(InkLine(new Vector2(x, y - tick), new Vector2(x, y + tick), 1.3f, trace, 0.2f));
		}
		float spacing = width * 0.175f;
		double anchor = ((index < 0) ? (-1.0) : clock.Scroll);
		int from = Math.Max((int)Math.Floor(anchor) - 2, 0);
		int to = Math.Min((int)Math.Ceiling(anchor) + 3, words.Count - 1);
		for (int i = from; i <= to; i++)
		{
			float x = width / 2f + (float)((double)i - anchor) * spacing;
			if (x < 0f - width * 0.16f || x > width * 1.16f)
			{
				continue;
			}
			float shown = ((index < 0) ? 1f : (float)clock.Shown(i));
			if (shown <= 0.002f)
			{
				continue;
			}
			float distance = MathF.Min(MathF.Abs(x - width / 2f) / (width * 0.5f), 1f);
			float fade = 1f - distance * 0.55f;
			bool current = i == index;
			float size = (current ? height * 0.098f : height * 0.066f) * (1f - distance * 0.12f);
			Glyph glyph = TextGlyph(words[i].Text, Face.Word, size);
			if (glyph == null)
			{
				continue;
			}
			float y = Wave(x);
			float lift = size * 0.92f + 6f;
			float angle = MathF.Atan(Slope(x)) * 0.6f + (Seeded(words[i].Id, 61) - 0.5f) * scene.Tilt * 0.1f;
			float jitter = (Seeded(words[i].Id, 62) - 0.5f) * height * scene.Scatter * 0.03f;
			Vector2 foot = new Vector2(x, y + jitter);
			Vector3 ink = (current ? now : (i < index ? past : next));
			float alpha = shown * fade * (current ? 1f : 0.76f);
			output.Add(InkLine(foot, new Vector2(foot.X, foot.Y - lift), current ? 2f : 1.3f, trace, shown * fade * 0.45f));
			output.Add(InkDot(foot, current ? 4.8f : 2.9f, current ? accent : trace, shown * fade * (current ? 1f : 0.6f), current ? 9f : 0f));
			output.Add(Plain(glyph, new Vector2(foot.X, foot.Y - lift), size, ink, alpha, angle, current ? 0.15f : 0f, current ? 0.5f : 0f));
		}
		return output;
	}

	private List<Draw> Collage(LyricsScene scene, float width, float height)
	{
		List<Draw> output = new List<Draw>();
		IReadOnlyList<LyricWord> words = scene.Words;
		if (words.Count == 0)
		{
			return output;
		}
		WordClock clock = new WordClock(words, scene.Position);
		int index = clock.Index;
		int anchor = Math.Max(index, 0);
		(int Start, int End) line = clock.LineOf(anchor);
		int n = line.End - line.Start;
		if (n <= 0)
		{
			return output;
		}
		Vector3 now = Rgb(scene.Inks.Now);
		Vector3 accent = Rgb(scene.Inks.Cursor);
		bool dark = scene.Backdrop != LyricsBackdrop.White;
		Vector3 paperLight = (dark ? new Vector3(0.94f, 0.93f, 0.89f) : new Vector3(0.99f, 0.98f, 0.95f));
		Vector3 paperDark = (dark ? new Vector3(0.12f, 0.12f, 0.15f) : new Vector3(0.1f, 0.09f, 0.12f));
		Vector3 paperAccent = Mix(accent, paperLight, dark ? 0.35f : 0.55f);
		Vector3[] papers = new Vector3[5]
		{
			paperLight,
			paperAccent,
			accent,
			paperDark,
			Mix(now, paperLight, 0.5f)
		};
		float baseSize = height * 0.082f;
		float[] sizes = new float[n];
		float[] cards = new float[n];
		float total = 0f;
		for (int i = 0; i < n; i++)
		{
			int at = line.Start + i;
			sizes[i] = baseSize * (0.82f + Seeded(words[at].Id, 11) * 0.34f) * ((at == index) ? 1.16f : 1f);
			cards[i] = UnitWidth(words[at].Text) * sizes[i] + sizes[i] * 0.34f + baseSize * 0.18f;
			total += cards[i];
		}
		float fit = MathF.Min(1f, width * 0.88f / MathF.Max(total, 1f));
		float x = width / 2f - total * fit / 2f;
		float mid = height * Math.Clamp((float)scene.Centre, 0.34f, 0.66f);
		float lineShown = ((index < 0) ? 1f : Math.Clamp((float)((clock.Position - words[line.Start].Start) / 0.22), 0f, 1f));
		for (int i = 0; i < n; i++)
		{
			int at = line.Start + i;
			float size = sizes[i] * fit;
			float card = cards[i] * fit;
			float center = x + card / 2f;
			float angle = (Seeded(words[at].Id, 12) - 0.5f) * (0.16f + scene.Tilt * 0.5f);
			float drop = (Seeded(words[at].Id, 13) - 0.5f) * height * (0.05f + scene.Scatter * 0.14f);
			float wave = MathF.Sin(center / width * MathF.PI * 1.6f) * height * 0.018f;
			Vector2 place = new Vector2(center, mid + drop + wave);
			bool current = at == index;
			float shown = ((index < 0) ? 1f : (float)clock.Shown(at) * lineShown);
			x += card;
			if (shown <= 0.002f)
			{
				continue;
			}
			if (current)
			{
				place.Y -= height * 0.015f;
				angle *= 0.35f;
			}
			Vector3 paper = (current ? accent : papers[(int)(Seeded(words[at].Id, 21) * (float)papers.Length) % papers.Length]);
			Vector3 on = (((paper.X * 0.2126f + paper.Y * 0.7152f + paper.Z * 0.0722f) > 0.52f) ? new Vector3(0.05f, 0.04f, 0.08f) : new Vector3(1f, 0.99f, 0.97f));
			Glyph glyph = TextGlyph(words[at].Text, (Seeded(words[at].Id, 22) < 0.36f) ? Face.WordItalic : Face.Word, size);
			if (glyph == null)
			{
				continue;
			}
			float alpha = shown * ((current || index < 0) ? 1f : 0.95f);
			output.Add(Card(glyph, place + new Vector2(3.5f, 5.5f), size, angle, paperDark, paperDark, alpha * 0.35f));
			output.Add(Card(glyph, place, size, angle, paper, on, alpha, current ? 0.55f : 0f));
		}
		return output;
	}

	private List<Draw> Message(LyricsScene scene, float width, float height)
	{
		List<Draw> list = new List<Draw>();
		if (scene.Status == LyricsStatus.Loading)
		{
			float num = height / 500f;
			for (int i = 0; i < 3; i++)
			{
				float x = MathF.Sin((float)((scene.Time * 1.4 - (double)i * 0.18) * 2.0 * Math.PI));
				Vector2 center = new Vector2(width / 2f + (float)((i - 1) * 11) * num, height / 2f - MathF.Max(x, 0f) * 5f * num);
				list.Add(new Draw
				{
					Glyph = lineGlyph,
					Center = center,
					Size = 1f,
					Ink = Vector3.One,
					BarInk = Vector3.One,
					BarText = Vector3.One,
					Alpha = 0.45f + 0.55f * MathF.Max(x, 0f),
					Stretch = new Vector2(3f * num + 2f),
					Shape = Shape.Ring,
					Stroke = 3f * num,
					Radius = 0f
				});
			}
			return list;
		}
		string key = scene.Status switch
		{
			LyricsStatus.Plain => "Lyrics.NotTimed", 
			LyricsStatus.Instrumental => "Lyrics.Instrumental", 
			LyricsStatus.Unavailable => "Lyrics.Unavailable", 
			_ => "Lyrics.NoLyrics", 
		};
		float num2 = height * 0.03f;
		Glyph glyph = TextGlyph(Strings.Get(key), Face.Message, num2);
		if (glyph != null)
		{
			list.Add(Plain(glyph, new Vector2(width / 2f, height * (float)scene.Centre), num2, Vector3.One, 0.7f));
		}
		return list;
	}

	public void Render(LyricsScene scene, LyricsViewState state, ID3D11RenderTargetView target, int width, int height, float step)
	{
		if (state.Layer == null || state.Width != width || state.Height != height)
		{
			state.Dispose();
			state.Layer = device.CreateTexture2D(new Texture2DDescription(Format.R8G8B8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.ShaderResource | BindFlags.RenderTarget));
			state.LayerTarget = device.CreateRenderTargetView(state.Layer);
			state.LayerView = device.CreateShaderResourceView(state.Layer);
			state.Width = width;
			state.Height = height;
		}
		CoverTexture coverTexture = Cover(scene.Artwork);
		if (coverTexture != state.Cover || !state.Started)
		{
			state.Previous = (state.Started ? state.Cover : null);
			state.Cover = coverTexture;
			state.Fade = ((state.Previous == null) ? 1 : 0);
			state.Started = true;
		}
		state.Fade = MathF.Min(state.Fade + step / 0.6f, 1f);
		if (state.Fade >= 1f)
		{
			state.Previous = null;
		}
		if (state.Previous != null && !covers.Contains(state.Previous))
		{
			state.Previous = null;
		}
		float w = width;
		float h = height;
		WordClock wordClock = new WordClock(scene.Words, scene.Position);
		bool flag = scene.Words.Count > 0 && wordClock.Index >= 0 && wordClock.SinceStart < 0.26;
		bool flag2 = scene.Style.UsesEngine();
		// The near-word-start trail samples the lookback 9x at low rates; at high
		// refresh rates consecutive presented frames already smear temporally, so
		// fewer samples keep the same look without missing deadlines.
		List<Draw> list = Layout(scene, w, h, (!flag) ? 1 : (step <= 1f / 120f ? 3 : (step <= 1f / 90f ? 5 : 9)));
		bool flag3 = state.Previous != null;
		LyricsBackdrop backdrop;
		if (!flag3)
		{
			bool flag4 = scene.Style != LyricsStyle.Lines;
			if (flag4)
			{
				backdrop = scene.Backdrop;
				bool flag5 = (uint)(backdrop - 2) <= 1u;
				flag4 = flag5;
			}
			flag3 = flag4;
		}
		bool flag6 = flag3 && !state.Still;
		if (!state.SkipSame || flag6)
		{
			state.Last.Forget();
		}
		else if (state.Last.Same(list, new LyricsLastFrame.Key(width, height, scene.Style, scene.Backdrop, state.Cover, scene.Bulge, scene.Centre, scene.CoverInWords, flag)))
		{
			state.Skip(skipped: true);
			return;
		}
		state.Skip(skipped: false);
		foreach (ID3D11ShaderResourceView needsMip in needsMips)
		{
			context.GenerateMips(needsMip);
		}
		needsMips.Clear();
		Viewport viewport = new Viewport(0f, 0f, w, h, 0f, 1f);
		context.RSSetViewport(viewport);
		context.RSSetState(raster);
		context.IASetInputLayout(null);
		context.PSSetSampler(0u, sampler);
		context.OMSetRenderTargets(state.LayerTarget);
		context.ClearRenderTargetView(state.LayerTarget, new Color4(0f, 0f, 0f, 0f));
		context.IASetPrimitiveTopology(PrimitiveTopology.TriangleStrip);
		context.VSSetShader(wordV);
		context.PSSetShader(wordF);
		context.OMSetBlendState(wordBlend);
		context.VSSetConstantBuffer(0u, wordBuffer);
		context.PSSetConstantBuffer(0u, wordBuffer);
		foreach (Draw item in list)
		{
			bool flag7 = item.Shape == Shape.Glyph;
			WordUniforms value = new WordUniforms
			{
				Center = item.Center,
				Half = (item.Stretch ?? (item.Glyph.half * item.Size)),
				Viewport = new Vector2(w, h),
				BarPad = (flag7 ? (item.Pad ?? new Vector2(item.Size * 0.09f, item.Size * 0.02f)) : new Vector2(item.Taper ? 1 : 0, 0f)),
				Ink = new Vector4(item.Ink, 1f),
				BarInk = new Vector4(item.BarInk, 1f),
				TextRect = (flag7 ? item.Glyph.textRect : new Vector4(item.Radius, 0f, 0f, 0f)),
				BarText = new Vector4(item.BarText, 1f),
				Shadow = item.Shadow,
				Alpha = item.Alpha,
				Bar = item.Bar,
				Corner = item.Size * 0.05f,
				Angle = item.Angle,
				Glow = item.Glow,
				Shape = (float)item.Shape,
				Stroke = item.Stroke,
				Effect = item.Effect,
				FxTime = (float)scene.Time,
				Fx = item.Fx
			};
			Set(wordBuffer, in value);
			context.PSSetShaderResource(0u, item.Glyph.view);
			context.Draw(4u, 0u);
		}
		context.OMSetRenderTargets(target);
		context.ClearRenderTargetView(target, new Color4(0f, 0f, 0f));
		context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
		context.VSSetShader(fullscreen);
		context.PSSetShader(backF);
		context.OMSetBlendState(backBlend);
		context.PSSetConstantBuffer(0u, backBuffer);
		backdrop = scene.Backdrop;
		flag3 = (uint)backdrop <= 1u;
		bool plainBack = flag3;
		int num = ((scene.Style != LyricsStyle.Lines) ? (scene.Backdrop switch
		{
			LyricsBackdrop.Cover => 0, 
			LyricsBackdrop.Aura => 1, 
			LyricsBackdrop.Black => 2, 
			_ => 3, 
		}) : 4);
		int mode = num;
		if (state.Previous != null)
		{
			Back(state.Previous, 1f);
		}
		Back(state.Cover, (state.Previous == null) ? 1f : state.Fade);
		context.PSSetShader(frontF);
		context.OMSetBlendState(frontBlend);
		context.PSSetConstantBuffer(0u, frontBuffer);
		float lens = -1f;
		if (scene.Style == LyricsStyle.Lens && scene.Status == LyricsStatus.Synced)
		{
			bool flag8 = wordClock.Index >= 0 && (wordClock.Index == 0 || scene.Words[wordClock.Index].Line != scene.Words[wordClock.Index - 1].Line);
			float num2 = ((flag && !flag8) ? MathF.Sin((float)Math.Min(wordClock.SinceStart / 0.24, 1.0) * (float)Math.PI) : 0f);
			lens = scene.Bulge * (3.2f + 4.4f * num2);
		}
		float fill = ((flag2 && scene.CoverInWords && plainBack) ? 1 : 0);
		Set<FrontUniforms>(frontBuffer, new FrontUniforms
		{
			Aspect = w / h,
			Lens = lens,
			Centre = (float)scene.Centre,
			Fill = fill
		});
		context.PSSetShaderResource(0u, state.LayerView);
		context.PSSetShaderResource(1u, state.Cover?.Picture ?? blank);
		context.Draw(3u, 0u);
		context.PSSetShaderResource(0u, null);
		context.PSSetShaderResource(1u, null);
		void Back(CoverTexture? c, float alpha)
		{
			int mode2 = ((c != null) ? mode : ((mode == 4) ? 5 : (plainBack ? mode : 2)));
			Set<BackUniforms>(backBuffer, new BackUniforms
			{
				Aspect = w / h,
				Time = (float)scene.Time,
				Mode = mode2,
				Alpha = alpha,
				Width = w,
				Height = h
			});
			context.PSSetShaderResource(0u, c?.Picture ?? blank);
			context.PSSetShaderResource(1u, c?.Soft ?? blank);
			context.Draw(3u, 0u);
		}
	}

	private List<Draw> Layout(LyricsScene scene, float w, float h, int samples)
	{
		if (scene.Status != LyricsStatus.Synced)
		{
			return Message(scene, w, h);
		}
		if (scene.Style == LyricsStyle.Stars)
		{
			return Constellation(scene, w, h);
		}
		if (scene.Style == LyricsStyle.Terminal)
		{
			return Terminal(scene, w, h);
		}
		if (scene.Style == LyricsStyle.Lines)
		{
			return Lines(scene, w, h);
		}
		if (scene.Style == LyricsStyle.Metro)
		{
			return Metro(scene, w, h);
		}
		if (scene.Style == LyricsStyle.Waveform)
		{
			return Waveform(scene, w, h);
		}
		if (scene.Style == LyricsStyle.Collage)
		{
			return Collage(scene, w, h);
		}
		List<Draw> list = new List<Draw>();
		float weight = ((samples == 1) ? 1f : (1f - MathF.Pow(0.05f, 1f / (float)samples)));
		double num = ((scene.Style == LyricsStyle.Lens) ? 0.05 : 0.03);
		for (int i = 0; i < samples; i++)
		{
			// Append straight into the one list: near a word's start this runs nine times a
			// frame, and nine throwaway lists (plus their copies) a frame was steady garbage.
			Draws(scene, w, h, scene.Position - (double)i / (double)samples * num, weight, list);
		}
		return list;
	}

	public void Prepare(LyricsScene scene, int width, int height, long until)
	{
		if (scene.Status != LyricsStatus.Synced || scene.Words.Count == 0)
		{
			return;
		}
		WordClock wordClock = new WordClock(scene.Words, scene.Position);
		// Glyph creation itself now happens on the worker thread; this just queues
		// requests for the next words (and uploads any already finished) within
		// the deadline, so warming never blocks the stage past its frame.
		for (int i = 1; i <= 6; i++)
		{
			int num = wordClock.Index + i;
			if (num < 0 || num >= scene.Words.Count)
			{
				break;
			}
			double[] moments = Moments;
			foreach (double num2 in moments)
			{
				if (Stopwatch.GetTimestamp() >= until)
				{
					return;
				}
				Layout(scene with
				{
					Position = scene.Words[num].Start + num2
				}, width, height, 1);
			}
		}
	}

	public byte[] Picture(LyricsScene scene, LyricsViewState state, int width, int height)
	{
		using ID3D11Texture2D iD3D11Texture2D = device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.ShaderResource | BindFlags.RenderTarget));
		using ID3D11RenderTargetView target = device.CreateRenderTargetView(iD3D11Texture2D);
		Render(scene, state, target, width, height, 1f);
		using ID3D11Texture2D iD3D11Texture2D2 = device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1u, 1u, BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));
		context.CopyResource(iD3D11Texture2D2, iD3D11Texture2D);
		MappedSubresource mappedSubresource = context.Map(iD3D11Texture2D2, 0u);
		byte[] array = new byte[width * height * 4];
		for (int i = 0; i < height; i++)
		{
			Marshal.Copy(mappedSubresource.DataPointer + (nint)(i * mappedSubresource.RowPitch), array, i * width * 4, width * 4);
		}
		context.Unmap(iD3D11Texture2D2, 0u);
		return array;
	}

	public void Dispose()
	{
		lock (glyphGate)
		{
			glyphDisposed = true;
		}
		try
		{
			glyphJobs.CompleteAdding();
		}
		catch (Exception)
		{
		}
		try
		{
			glyphWorker.Join(2000);
		}
		catch (Exception)
		{
		}
		glyphJobs.Dispose();
		if (glyphTiming && glyphMade > 0)
		{
			double f = 1000.0 / (double)Stopwatch.Frequency;
			Log.Info($"glyph timing: made={glyphMade} coverage avg={glyphCoverageTicks * f / glyphMade:F2}ms blur avg={glyphBlurTicks * f / glyphMade:F2}ms upload avg={glyphUploadTicks * f / glyphMade:F2}ms max={glyphMaxTicks * f:F2}ms");
		}
		foreach (Glyph value in glyphs.Values)
		{
			value.Dispose();
		}
		glyphs.Clear();
		foreach (CoverTexture cover in covers)
		{
			cover.Dispose();
		}
		covers.Clear();
		lineGlyph.Dispose();
		blank.Dispose();
		blankTexture.Dispose();
		wordBuffer.Dispose();
		backBuffer.Dispose();
		frontBuffer.Dispose();
		sampler.Dispose();
		raster.Dispose();
		backBlend.Dispose();
		wordBlend.Dispose();
		frontBlend.Dispose();
		fullscreen.Dispose();
		wordV.Dispose();
		backF.Dispose();
		wordF.Dispose();
		frontF.Dispose();
		if (ownFonts)
		{
			fonts.Dispose();
		}
		dwrite.Dispose();
		dc.Dispose();
		d2d.Dispose();
		d2dFactory.Dispose();
		context.ClearState();
		context.Dispose();
		device.Dispose();
	}
}
