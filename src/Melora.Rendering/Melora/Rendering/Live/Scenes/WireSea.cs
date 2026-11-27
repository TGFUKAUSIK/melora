using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Melora.Live;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;

namespace Melora.Rendering.Live.Scenes;

public sealed class WireSea : LiveScene
{
	private struct Uniforms
	{
		public Float4x4 ViewProjection;

		public Float4x4 Boat;

		public Vector4 Eye;

		public Vector4 A;

		public Vector4 B;

		public Vector4 C;

		public Vector4 D;

		public Vector4 W0;

		public Vector4 W1;

		public Vector4 W2;

		public Vector4 W3;

		public Vector4 W4;

		public Vector4 W5;

		public Vector4 W6;

		public Vector4 W7;

		public Vector4 G0;

		public Vector4 G1;

		public Vector4 G2;

		public Vector4 G3;

		public Vector4 G4;

		public Vector4 G5;

		public Vector4 G6;

		public Vector4 G7;

		public Vector4 WavePhase0;

		public Vector4 WavePhase1;

		public Vector4 Cells;

		public Vector4 Cycles;

		public Vector4 Sail;

		public Vector4 Hue;
	}

	private static class Hull
	{
		public const float Length = 10f;

		public const float Beam = 2.7f;

		public static float Half(float u)
		{
			return 1.35f * MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * u - 1f), 1.7f)) + 0.03f;
		}

		public static float Gunwale(float u)
		{
			return 0.85f + 0.6f * MathF.Pow(MathF.Abs(2f * u - 1f), 3f);
		}

		public static float Keel(float u)
		{
			return -0.55f * (1f - MathF.Pow(MathF.Abs(2f * u - 1f), 3f)) - 0.05f;
		}

		public static float Z(float u)
		{
			return (u - 0.5f) * 10f;
		}
	}

	private double clock;

	private double flow;

	private double travel;

	private float bass;

	private float bassAverage;

	private float middle;

	private float top;

	private float swell;

	private float heave;

	private float heaveSpeed;

	private float pitch;

	private float pitchSpeed;

	private float roll;

	private float rollSpeed;

	private float yawNow = 1.45f;

	private int beats;

	private const float Yaw = 1.45f;

	private static readonly Vector2 Heading = new Vector2(MathF.Sin(1.45f), MathF.Cos(1.45f));

	private const float BoatScale = 0.8f;

	private const float Spacing = 0.85f;

	private readonly ID3D11VertexShader seaVertex;

	private readonly ID3D11VertexShader boatVertex;

	private readonly ID3D11VertexShader rigVertex;

	private readonly ID3D11PixelShader seaPixel;

	private readonly ID3D11PixelShader boatPixel;

	private readonly ID3D11PixelShader rigPixel;

	private readonly ID3D11Buffer uniforms;

	private readonly ID3D11Buffer seaPoints;

	private readonly ID3D11Buffer seaIndices;

	private readonly ID3D11Buffer boatPoints;

	private readonly ID3D11Buffer boatIndices;

	private readonly ID3D11Buffer rigBuffer;

	private readonly ID3D11ShaderResourceView seaView;

	private readonly ID3D11ShaderResourceView boatView;

	private readonly ID3D11ShaderResourceView rigView;

	private readonly uint seaCount;

	private readonly uint boatCount;

	private readonly uint rigCount;

	private readonly ID3D11RasterizerState lineState;

	private readonly float[] wavePhase = new float[8];

	private readonly float[] groupPhase = new float[8];

	private static readonly (float Angle, float Length, float Height, float Groups)[] WaveSpecs = new(float, float, float, float)[8]
	{
		(0f, 60f, 0.75f, 230f),
		(0.44f, 38f, 0.55f, 170f),
		(-0.61f, 26f, 0.4f, 125f),
		(1.05f, 17f, 0.24f, 95f),
		(-1.22f, 11f, 0.13f, 70f),
		(0.26f, 7f, 0.07f, 52f),
		(-0.35f, 4.6f, 0.035f, 40f),
		(1.4f, 3.2f, 0.02f, 31f)
	};

	private const float MainWay = -0.6f;

	private static readonly Vector4[] Waves = WaveSpecs.Select(((float Angle, float Length, float Height, float Groups) s) => new Vector4(MathF.Cos(-0.6f + s.Angle), MathF.Sin(-0.6f + s.Angle), s.Length, s.Height)).ToArray();

	private static readonly Vector4[] Groups = WaveSpecs.Select(delegate((float Angle, float Length, float Height, float Groups) s, int i)
	{
		float x = -0.6f + s.Angle + 1.3f + (float)i * 0.7f;
		return new Vector4(MathF.Cos(x), MathF.Sin(x), (float)Math.PI * 2f / s.Groups, (float)i * 2.1f);
	}).ToArray();

	private const float MastZ = 0.6f;

	private const float MastTop = 9.6f;

	private const float SailFoot = 1.8f;

	private const float SailHead = 9.1f;

	private const float SailSwing = -0.3f;

	private const string Source = "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}";

	public override FilmLook Look => new FilmLook(0.9f, 0.5f, 0.55f, 0.85f, 0.02f, 1f, 1f);

	public override bool UsesDepth => true;

	private float Amplitude => 1f + 0.45f * MathF.Min(swell, 1f) * base.Reaction + 0.15f * middle * base.Reaction;

	private (double X, double Z) Flowed => (X: (double)Heading.X * travel, Z: (double)Heading.Y * travel);

	public WireSea(LiveGpu gpu)
		: base(gpu)
	{
		seaVertex = gpu.Vertex("sea", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}", "sea_vertex");
		seaPixel = gpu.Pixel("sea", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}", "sea_fragment");
		boatVertex = gpu.Vertex("sea", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}", "boat_vertex");
		boatPixel = gpu.Pixel("sea", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}", "boat_fragment");
		rigVertex = gpu.Vertex("sea", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}", "rig_vertex");
		rigPixel = gpu.Pixel("sea", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nfloat hash21(float2 p) {\r\n    p = frac(p * float2(123.34, 456.21));\r\n    p += dot(p, p + 45.32);\r\n    return frac(p.x * p.y);\r\n}\r\nfloat liveHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat noise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 u = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(liveHash(c), liveHash(c + int2(1, 0)), u.x),\r\n                lerp(liveHash(c + int2(0, 1)), liveHash(c + int2(1, 1)), u.x), u.y);\r\n}\r\nfloat fbm(float2 p) {\r\n    float v = 0.0, a = 0.5;\r\n    [unroll] for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + 17.1; a *= 0.5; }\r\n    return v;\r\n}\r\nfloat2 liveDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\ncbuffer SeaU : register(b0) {\r\n    float4x4 viewProjection;\r\n    float4x4 boat;\r\n    float4 eye;\r\n    float4 a;   // the waves' clock (wrapped, unused: its phases are below), amplitude, swell, top\r\n    float4 b;   // reaction, grid spacing, fade distance, time (wrapped)\r\n    float4 c;   // the fraction of a grid cell the sea has flowed (x, z), the course (x, z)\r\n    float4 d;   // the boat's half length, half beam, wake height, where the mast stands\r\n    float4 w[8];        // direction (x, z), wavelength, height\r\n    float4 g[8];        // the groups' direction (x, z), 2π / their length, their phase now\r\n    float4 wavePhase[2];// the eight waves' phases now\r\n    float4 cells;       // the whole grid cells flowed (x, z; mod 4096), the glints' tick\r\n    float4 cycles;      // phases of t·5, t·7 (the wake), t·3.2, t·2.4 (the sail)\r\n    float4 sail;        // the wind, the flapping's strength, the sail's swing\r\n    float4 hue;         // the colour field's three phases\r\n};\r\n\r\n// (the Mac's `seaHeight` at q = p + the flowed offset; its growing terms come in as phases)\r\nfloat seaHeight(float2 p) {\r\n    float h = 0.0;\r\n    [unroll] for (int i = 0; i < 8; i++) {\r\n        float4 wv = w[i], gv = g[i];\r\n        float k = 6.2831853 / wv.z;\r\n        float group = 0.35 + 0.9 * (0.5 + 0.5 * sin(dot(gv.xy, p) * gv.z + gv.w));\r\n        h += wv.w * group * sin(k * dot(wv.xy, p) + wavePhase[i >> 2][i & 3]);\r\n    }\r\n    return h * a.y;\r\n}\r\n\r\n// a thin, smooth line wherever `coord` crosses a whole number, fading out where they'd crowd together\r\nfloat gridLines(float2 coord, float width) {\r\n    float2 fw = max(fwidth(coord), float2(1e-5, 1e-5));\r\n    float2 gl = abs(frac(coord - 0.5) - 0.5) / fw;\r\n    float2 ln = 1.0 - saturate(gl - width + 0.5);\r\n    // each way on its own: where one set of lines would crowd, it fades to a faint even light\r\n    ln = lerp(ln, float2(0.06, 0.06), smoothstep(0.18, 0.5, fw));\r\n    return max(ln.x, ln.y);\r\n}\r\n\r\nstruct SeaOut {\r\n    float4 position : SV_Position;\r\n    float3 world : TEXCOORD0;\r\n    float2 grid : TEXCOORD1;\r\n    float height : TEXCOORD2;\r\n    float foam : TEXCOORD3;\r\n};\r\n\r\n// the water the boat stirs, in its own frame: a bow wave hugging the hull, two arms spreading behind it\r\n// in a V, and a churned trail right behind the stern\r\nfloat wake(float2 p, inout float foam) {\r\n    float2 fwd = c.zw, side = float2(fwd.y, -fwd.x);\r\n    float along = dot(p, fwd), across = dot(p, side);\r\n    float halfLength = d.x, beam = d.y;\r\n    float wk = 0.0;\r\n    // the bow wave: a raised rim round the hull, higher at the bow\r\n    float r = length(float2(across / beam, along / halfLength));\r\n    float x = (r - 1.5) / 0.32;\r\n    float rim = exp(-x * x) * lerp(0.3, 1.2, saturate(along / halfLength * 0.6 + 0.5));\r\n    wk += rim * 0.55;\r\n    float behind = -(along + halfLength * 0.6);\r\n    if (behind > 0.0) {\r\n        // the two arms, each about 19 degrees off the course (a ship's wake, whatever its speed)\r\n        float arm = abs(abs(across) - (beam * 0.9 + behind * 0.34));\r\n        float width = 1.1 + behind * 0.06;\r\n        float arms = exp(-arm * arm / (width * width)) * exp(-behind / 45.0);\r\n        wk += arms * (0.7 + 0.3 * sin(behind * 1.1 - cycles.x));\r\n        // the churned water straight behind, fading fast\r\n        float trail = exp(-across * across / (beam * beam)) * exp(-behind / 18.0);\r\n        wk += trail * 0.55 * (0.6 + 0.4 * sin(behind * 2.3 - cycles.y));\r\n        foam = max(foam, arms * 0.9 + trail);\r\n    }\r\n    foam = max(foam, rim);\r\n    return wk * d.z;\r\n}\r\n\r\nStructuredBuffer<float2> seaPoints : register(t0);\r\n\r\nSeaOut sea_vertex(uint vid : SV_VertexID) {\r\n    // the sea flows past the boat as it sails: the waves and the grid are where the boat has got to\r\n    float2 p = seaPoints[vid];\r\n    float foam = 0.0;\r\n    float h = seaHeight(p) + wake(p, foam);\r\n    SeaOut o;\r\n    o.world = float3(p.x, h, p.y);\r\n    o.position = mul(viewProjection, float4(o.world, 1.0));\r\n    o.grid = p / b.y + c.xy;\r\n    o.height = h;\r\n    o.foam = saturate(foam);\r\n    return o;\r\n}\r\n\r\nfloat4 sea_fragment(SeaOut i) : SV_Target {\r\n    float ln = gridLines(i.grid, 1.1);\r\n    float dist = distance(i.world, eye.xyz);\r\n    // brighter on the crests, fading into the dark with distance; a kick brightens it all for a moment\r\n    float crest = 0.28 + 0.72 * saturate(i.height / (1.6 * a.y) + 0.45);\r\n    float fade = exp(-dist / b.z) * (1.0 + 0.6 * smoothstep(40.0, 110.0, dist));\r\n    // (the glints: the integer hash of the whole cell and the tick, for long runs)\r\n    int2 cell = int2(floor(i.grid * 2.0)) + int2(cells.xy) * 2;\r\n    int tick = int(cells.z);\r\n    float glint = 1.0 + a.w * 0.6 * step(0.985, liveHash(cell + int2(tick * 7919, tick * 104729)));\r\n    float bright = ln * crest * fade * (0.9 + 0.55 * a.z) * glint;\r\n    // dark violet in the troughs; the crests in neon whose hue changes from place to place across the\r\n    // sea (cyan here, lime there, magenta, pink), the patches of colour drifting slowly; further off the\r\n    // crests catch more colour, so a bright band runs along the horizon\r\n    float2 q = i.world.xz;\r\n    float field = 0.5 + 0.5 * sin(q.x * 0.043 + q.y * 0.021 + hue.x) * cos(q.y * 0.034 - q.x * 0.017 + hue.y)\r\n                + 0.18 * sin(q.x * 0.11 - q.y * 0.07 + hue.z);\r\n    // the video's hues only (no reds or oranges): magenta, violet, blue, cyan, lime, and back\r\n    float sweep = 1.0 - abs(2.0 * frac(field * 1.2) - 1.0);\r\n    float3 stops[5] = { float3(1.0, 0.25, 0.8), float3(0.58, 0.25, 1.0), float3(0.25, 0.45, 1.0),\r\n                        float3(0.2, 0.9, 1.0), float3(0.68, 1.0, 0.3) };\r\n    float at = sweep * 4.0;\r\n    int i0 = min(int(floor(at)), 3);\r\n    float3 neon = lerp(stops[i0], stops[i0 + 1], at - float(i0)) * 1.1;\r\n    float crestness = smoothstep(-0.15, 0.85, i.height / (1.4 * a.y)) + 0.35 * smoothstep(25.0, 90.0, dist);\r\n    float3 violet = float3(0.45, 0.2, 1.0);\r\n    float3 deep = float3(0.36, 0.16, 0.85);\r\n    float3 colour = lerp(deep, neon, saturate(crestness));\r\n    colour = lerp(colour, float3(0.92, 1.0, 1.0), i.foam * 0.5);\r\n    bright *= 1.0 + i.foam * 0.35;\r\n    // a faint glow of colour filling the highest crests and the foam, so they shine through the grid\r\n    float fill = i.foam * 0.025 * fade;\r\n    // a breath of colour low over the far water, so the horizon is felt, not seen\r\n    float haze = smoothstep(120.0, 300.0, dist) * 0.02;\r\n    return float4(colour * (bright * 1.15 + fill) + violet * haze, 1.0);\r\n}\r\n\r\nstruct BoatIn { float4 position; float4 uvPart; float4 normal; };\r\nStructuredBuffer<BoatIn> boatVertices : register(t1);\r\n\r\nfloat3 swingAround(float3 p, float an, float mastZ) {\r\n    float x = p.x, z = p.z - mastZ;\r\n    return float3(x * cos(an) - z * sin(an), p.y, mastZ + x * sin(an) + z * cos(an));\r\n}\r\nstruct BoatOut {\r\n    float4 position : SV_Position;\r\n    float2 uv : TEXCOORD0;\r\n    float part : TEXCOORD1;\r\n    float3 world : TEXCOORD2;\r\n};\r\n\r\nBoatOut boat_vertex(uint vid : SV_VertexID) {\r\n    BoatIn bv = boatVertices[vid];\r\n    float3 p = bv.position.xyz;\r\n    if (bv.uvPart.z > 1.5) {\r\n        // the sail fills with the wind on its own (not with the music, the user's wish): a belly\r\n        // deepest in its middle, the wind gusting slowly; its free edge flutters, a ripple running back\r\n        float2 q = bv.uvPart.xy;\r\n        float3 n = bv.normal.xyz;\r\n        float3 aft = float3(n.z, 0.0, -n.x);\r\n        float wind = sail.x;\r\n        // the belly, breathing with the gusts\r\n        float belly = sin(3.14159 * q.x) * (0.5 + 0.5 * sin(3.14159 * min(q.y * 1.15, 1.0)));\r\n        // waves running back over the cloth, growing towards its free edge, so it flaps\r\n        float flap = 0.32 * sin(q.x * 6.5 - cycles.z + q.y * 2.2) * pow(q.x, 1.4) * sail.y;\r\n        // the free edge bows in and out as it fills and spills\r\n        float bow = 0.55 * sin(3.14159 * q.y) * q.x * (wind - 0.55) + 0.12 * sin(cycles.w + q.y * 3.0) * q.x;\r\n        p += n * (belly * wind * 1.5 + flap) + aft * bow;\r\n        p = swingAround(p, sail.z, d.w);\r\n    }\r\n    BoatOut o;\r\n    float4 world = mul(boat, float4(p, 1.0));\r\n    o.world = world.xyz;\r\n    o.position = mul(viewProjection, world);\r\n    o.uv = bv.uvPart.xy;\r\n    o.part = bv.uvPart.z;\r\n    return o;\r\n}\r\n\r\nfloat4 boat_fragment(BoatOut i) : SV_Target {\r\n    // ribs across the hull and its planks along (four a side); the deck's boards; the sail's seams\r\n    float2 counts = i.part < 0.5 ? float2(26.0, 8.0) : (i.part < 1.5 ? float2(26.0, 3.0) : float2(9.0, 13.0));\r\n    float ln = gridLines(i.uv * counts, 1.05);\r\n    // the edges always drawn\r\n    float2 e = min(i.uv, 1.0 - i.uv) / max(fwidth(i.uv), float2(1e-5, 1e-5));\r\n    ln = max(ln, 1.0 - saturate(min(e.x, e.y) - 0.6));\r\n    float dist = distance(i.world, eye.xyz);\r\n    float bright = ln * exp(-dist / 120.0) * (0.95 + 0.4 * a.z);\r\n    if (i.part > 1.5 && ln < 0.04) discard;   // the sail is only its lines\r\n    return float4(float3(0.95, 0.97, 1.0) * bright, 1.0);\r\n}\r\n\r\nStructuredBuffer<float4> rigPoints : register(t2);\r\n\r\nfloat4 rig_vertex(uint vid : SV_VertexID) : SV_Position {\r\n    float4 p = rigPoints[vid];\r\n    float3 at = p.w > 1.5 ? swingAround(p.xyz, sail.z, d.w) : p.xyz;\r\n    return mul(viewProjection, mul(boat, float4(at, 1.0)));\r\n}\r\n\r\nfloat4 rig_fragment() : SV_Target {\r\n    return float4(0.85, 0.88, 0.92, 1.0);\r\n}", "rig_fragment");
		uniforms = gpu.Constants<Uniforms>();
		lineState = gpu.Device.CreateRasterizerState(new RasterizerDescription(CullMode.None, FillMode.Solid)
		{
			DepthClipEnable = true,
			MultisampleEnable = true
		});
		(Vector2[] Points, uint[] Indices) tuple = MakeSea();
		Vector2[] item = tuple.Points;
		uint[] item2 = tuple.Indices;
		(ID3D11Buffer, ID3D11ShaderResourceView) tuple2 = gpu.StructuredBuffer(item, 8);
		seaPoints = tuple2.Item1;
		seaView = tuple2.Item2;
		seaIndices = Indices(gpu, item2);
		seaCount = (uint)item2.Length;
		(Vector4[] Vertices, uint[] Indices) tuple3 = MakeBoat();
		Vector4[] item3 = tuple3.Vertices;
		uint[] item4 = tuple3.Indices;
		tuple2 = gpu.StructuredBuffer(item3, 48);
		boatPoints = tuple2.Item1;
		boatView = tuple2.Item2;
		boatIndices = Indices(gpu, item4);
		boatCount = (uint)item4.Length;
		Vector4[] array = MakeRig();
		tuple2 = gpu.StructuredBuffer(array, 16);
		rigBuffer = tuple2.Item1;
		rigView = tuple2.Item2;
		rigCount = (uint)array.Length;
		Phases();
	}

	private static ID3D11Buffer Indices(LiveGpu gpu, uint[] indices)
	{
		return gpu.Device.CreateBuffer((ReadOnlySpan<uint>)indices, new BufferDescription((uint)(indices.Length * 4), BindFlags.IndexBuffer, ResourceUsage.Immutable));
	}

	public override void Step(LiveLevels levels, float dt)
	{
		float num = LiveScene.Frames(dt);
		LiveMath.Follow(ref bass, MathF.Min(levels.Bass, 1.3f), 0.9f, num);
		LiveMath.Follow(ref middle, MathF.Min(levels.Mid, 1.3f), 0.97f, num);
		LiveMath.Follow(ref top, MathF.Min(levels.Treble, 1.3f), 0.9f, num);
		float num2 = 0f;
		if (levels.Beats != beats)
		{
			num2 = levels.BeatStrength * 0.5f;
			beats = levels.Beats;
		}
		bassAverage += (bass - bassAverage) * MathF.Min(1f, 0.02f * num);
		float num3 = MathF.Min(1.3f, MathF.Pow(MathF.Max(0f, bass - bassAverage * 1.05f) * 2.4f, 1.2f) + num2);
		if (num3 > swell)
		{
			swell += (num3 - swell) * MathF.Min(1f, 0.18f * num);
		}
		else
		{
			swell *= MathF.Pow(0.965f, num);
		}
		clock = (clock + (double)(dt * base.Speed)) % 1000000.0;
		base.Time = (float)(clock % 4096.0);
		flow += dt * base.Speed * (0.75f + 0.6f * middle * base.Reaction);
		travel += dt * base.Speed * (3f + 1.6f * middle * base.Reaction);
		Phases();
		MoveBoat(dt);
	}

	private void MoveBoat(float dt)
	{
		yawNow = 1.45f + (float)Math.Sin(clock * 0.37) * 0.04f;
		Vector2 vector = new Vector2(MathF.Sin(yawNow), MathF.Cos(yawNow));
		Vector2 vector2 = new Vector2(MathF.Cos(yawNow), 0f - MathF.Sin(yawNow));
		float num = 3.36f;
		float num2 = Height(vector * num);
		float num3 = Height(-vector * num);
		float num4 = Height(Vector2.Zero);
		float num5 = Height(vector2 * 1.1f);
		float num6 = Height(-vector2 * 1.1f);
		float target = (num2 + num3 + 2f * num4) / 4f;
		float num7 = MathF.Atan2(num2 - num3, 2f * num);
		float target2 = MathF.Atan2(num5 - num6, 2.2f) * 0.8f;
		int num8 = Math.Max(1, (int)MathF.Ceiling(dt * 120f));
		float dt2 = dt / (float)num8;
		for (int i = 0; i < num8; i++)
		{
			Spring(ref heave, ref heaveSpeed, target, 2.6f, 0.5f, dt2);
			Spring(ref pitch, ref pitchSpeed, num7 * 0.8f, 1.9f, 0.42f, dt2);
			Spring(ref roll, ref rollSpeed, target2, 1.9f, 0.22f, dt2);
		}
		static void Spring(ref float x, ref float v, float num9, float w, float damping, float num10)
		{
			v += (w * w * (num9 - x) - 2f * damping * w * v) * num10;
			x += v * num10;
		}
	}

	private static float Turn(double x)
	{
		return (float)(x - Math.Floor(x / (Math.PI * 2.0)) * (Math.PI * 2.0));
	}

	private void Phases()
	{
		(double X, double Z) flowed = Flowed;
		double item = flowed.X;
		double item2 = flowed.Z;
		for (int i = 0; i < 8; i++)
		{
			Vector4 vector = Waves[i];
			Vector4 vector2 = Groups[i];
			double num = Math.PI * 2.0 / (double)vector.Z;
			double num2 = Math.Sqrt(9.8 / num) * 0.55;
			wavePhase[i] = Turn(num * ((double)vector.X * item + (double)vector.Y * item2) - num2 * num * flow + (double)i * 1.7);
			groupPhase[i] = Turn(((double)vector2.X * item + (double)vector2.Y * item2) * (double)vector2.Z + flow * 0.08 * (double)(i + 1) + (double)vector2.W);
		}
	}

	private float Height(Vector2 p)
	{
		float num = 0f;
		for (int i = 0; i < 8; i++)
		{
			Vector4 vector = Waves[i];
			Vector4 vector2 = Groups[i];
			float num2 = (float)Math.PI * 2f / vector.Z;
			float num3 = 0.35f + 0.9f * (0.5f + 0.5f * MathF.Sin((vector2.X * p.X + vector2.Y * p.Y) * vector2.Z + groupPhase[i]));
			num += vector.W * num3 * MathF.Sin(num2 * (vector.X * p.X + vector.Y * p.Y) + wavePhase[i]);
		}
		return num * Amplitude;
	}

	public override void Draw(in LiveDraw d)
	{
		float y = heave + 0.08f;
		Float4x4 boat = Float4x4.Translation(new Vector3(0f, y, 0f)) * Float4x4.Scale(0.8f) * Float4x4.Rotation(yawNow, Vector3.UnitY) * Float4x4.Rotation(0f - pitch, Vector3.UnitX) * Float4x4.Rotation(roll, Vector3.UnitZ);
		double num = clock;
		Vector3 vector = new Vector3((float)Math.Sin(num * 0.04) * 1.5f, 7.5f + (float)Math.Sin(num * 0.06) * 0.2f, 22f);
		Float4x4 float4x = Float4x4.Perspective((float)Math.PI * 23f / 90f, d.Aspect, 0.2f, 600f);
		Float4x4 float4x2 = Float4x4.LookAt(vector, new Vector3(0f, 2f, 0f), Vector3.UnitY);
		(double X, double Z) flowed = Flowed;
		double item = flowed.X;
		double item2 = flowed.Z;
		double num2 = item / 0.8500000238418579;
		double num3 = item2 / 0.8500000238418579;
		double num4 = Math.Floor(num2);
		double num5 = Math.Floor(num3);
		Uniforms value = new Uniforms
		{
			ViewProjection = float4x * float4x2,
			Boat = boat,
			Eye = LiveMath.V4(vector, 1f),
			A = new Vector4((float)(flow % 4096.0), Amplitude, swell * base.Reaction, top * base.Reaction),
			B = new Vector4(base.Reaction, 0.85f, 95f, base.Time),
			C = new Vector4((float)(num2 - num4), (float)(num3 - num5), Heading.X, Heading.Y),
			D = new Vector4(4f, 1.08f, 0.45f * (1f + 0.6f * swell * base.Reaction), 0.6f),
			WavePhase0 = new Vector4(wavePhase[0], wavePhase[1], wavePhase[2], wavePhase[3]),
			WavePhase1 = new Vector4(wavePhase[4], wavePhase[5], wavePhase[6], wavePhase[7]),
			Cells = new Vector4((float)(num4 - Math.Floor(num4 / 4096.0) * 4096.0), (float)(num5 - Math.Floor(num5 / 4096.0) * 4096.0), (float)(Math.Floor(num * 8.0) % 1048576.0), 0f),
			Cycles = new Vector4(Turn(num * 5.0), Turn(num * 7.0), Turn(num * 3.2), Turn(num * 2.4)),
			Sail = new Vector4((float)(0.65 + 0.25 * Math.Sin(num * 0.7) + 0.12 * Math.Sin(num * 1.9 + 1.0)), (float)(0.7 + 0.3 * Math.Sin(num * 0.9)), (float)(0.14 * Math.Sin(num * 0.45) + 0.06 * Math.Sin(num * 1.2 + 0.7)), 0f),
			Hue = new Vector4(Turn(0.043 * item + 0.021 * item2 + num * 0.06), Turn(-0.017 * item + 0.034 * item2 - num * 0.045), Turn(0.11 * item - 0.07 * item2 + num * 0.1), 0f)
		};
		Span<Vector4> span = MemoryMarshal.CreateSpan(ref value.W0, 8);
		Span<Vector4> span2 = MemoryMarshal.CreateSpan(ref value.G0, 8);
		for (int i = 0; i < 8; i++)
		{
			span[i] = Waves[i];
			ref Vector4 reference = ref span2[i];
			Vector4 vector2 = Groups[i];
			vector2.W = groupPhase[i];
			reference = vector2;
		}
		base.Gpu.Set(uniforms, in value);
		ID3D11DeviceContext context = d.Context;
		context.OMSetDepthStencilState(base.Gpu.DepthLess);
		context.VSSetConstantBuffer(0u, uniforms);
		context.PSSetConstantBuffer(0u, uniforms);
		context.VSSetShader(seaVertex);
		context.PSSetShader(seaPixel);
		context.VSSetShaderResource(0u, seaView);
		context.IASetIndexBuffer(seaIndices, Format.R32_UInt, 0u);
		context.DrawIndexed(seaCount, 0u, 0);
		context.VSSetShader(boatVertex);
		context.PSSetShader(boatPixel);
		context.VSSetShaderResource(1u, boatView);
		context.IASetIndexBuffer(boatIndices, Format.R32_UInt, 0u);
		context.DrawIndexed(boatCount, 0u, 0);
		context.RSSetState(lineState);
		context.IASetPrimitiveTopology(PrimitiveTopology.LineList);
		context.VSSetShader(rigVertex);
		context.PSSetShader(rigPixel);
		context.VSSetShaderResource(2u, rigView);
		context.Draw(rigCount, 0u);
	}

	public override void Dispose()
	{
		IDisposable[] array = new IDisposable[10] { uniforms, lineState, seaView, seaPoints, seaIndices, boatView, boatPoints, boatIndices, rigView, rigBuffer };
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Dispose();
		}
		base.Dispose();
	}

	private static (Vector2[] Points, uint[] Indices) MakeSea()
	{
		Vector2[] array = new Vector2[83200];
		for (int i = 0; i < 320; i++)
		{
			float num = (float)i / 319f;
			float y = 45f - (num * num * 0.65f + num * 0.35f) * 345f;
			for (int j = 0; j < 260; j++)
			{
				array[i * 260 + j] = new Vector2(((float)j / 259f - 0.5f) * 340f, y);
			}
		}
		uint[] array2 = new uint[495726];
		int num2 = 0;
		for (int k = 0; k < 319; k++)
		{
			for (int l = 0; l < 259; l++)
			{
				uint num3 = (uint)(k * 260 + l);
				InlineArray6<uint> buffer = default(InlineArray6<uint>);
				global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray6<uint>, uint>(ref buffer, 0) = num3;
				global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray6<uint>, uint>(ref buffer, 1) = num3 + 1;
				global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray6<uint>, uint>(ref buffer, 2) = num3 + 260;
				global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray6<uint>, uint>(ref buffer, 3) = num3 + 1;
				global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray6<uint>, uint>(ref buffer, 4) = num3 + 260 + 1;
				global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<InlineArray6<uint>, uint>(ref buffer, 5) = num3 + 260;
				ReadOnlySpan<uint> readOnlySpan = global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<InlineArray6<uint>, uint>(in buffer, 6);
				for (int m = 0; m < readOnlySpan.Length; m++)
				{
					uint num4 = readOnlySpan[m];
					array2[num2++] = num4;
				}
			}
		}
		return (Points: array, Indices: array2);
	}

	private static Vector3 SailPoint(float u, float v)
	{
		float num = 1.6f + 4.6f * MathF.Pow(v, 1.1f);
		float y = 1.8f + 7.3f * v - 0.35f * u * v;
		return new Vector3(0.12f, y, 0.45000002f - num * u);
	}

	private static Vector3 Swung(Vector3 p)
	{
		float x = p.X;
		float num = p.Z - 0.6f;
		return new Vector3(x * MathF.Cos(-0.3f) - num * MathF.Sin(-0.3f), p.Y, 0.6f + x * MathF.Sin(-0.3f) + num * MathF.Cos(-0.3f));
	}

	private static (Vector4[] Vertices, uint[] Indices) MakeBoat()
	{
		List<Vector4> vertices = new List<Vector4>();
		List<uint> indices = new List<uint>();
		Patch(48, 16, 0f, Vector3.UnitY, delegate(float u, float v)
		{
			float num = ((!(v < 0.5f)) ? 1 : (-1));
			float num2 = MathF.Abs(2f * v - 1f);
			float x = num * Hull.Half(u) * MathF.Pow(MathF.Sin(num2 * (float)Math.PI / 2f), 0.35f);
			float y = Hull.Keel(u) + (Hull.Gunwale(u) - Hull.Keel(u)) * MathF.Pow(num2, 1.6f);
			return new Vector3(x, y, Hull.Z(u));
		});
		Patch(48, 2, 1f, Vector3.UnitY, (float u, float v) => new Vector3((v * 2f - 1f) * Hull.Half(u) * 0.96f, Hull.Gunwale(u) - 0.25f, Hull.Z(u)));
		Vector3 normal = Swung(new Vector3(1f, 0f, 0.6f)) - new Vector3(0f, 0f, 0.6f);
		Patch(10, 14, 2f, normal, (float u, float v) => Swung(SailPoint(u, v)));
		return (Vertices: vertices.ToArray(), Indices: indices.ToArray());
		void Patch(int nu, int nv, float part, Vector3 value, Func<float, float, Vector3> point)
		{
			uint num = (uint)(vertices.Count / 3);
			for (int i = 0; i <= nv; i++)
			{
				for (int j = 0; j <= nu; j++)
				{
					float num2 = (float)j / (float)nu;
					float num3 = (float)i / (float)nv;
					vertices.Add(new Vector4(point(num2, num3), 1f));
					vertices.Add(new Vector4(num2, num3, part, 0f));
					vertices.Add(new Vector4(value, 0f));
				}
			}
			uint num4 = (uint)(nu + 1);
			for (uint num5 = 0u; num5 < nv; num5++)
			{
				for (uint num6 = 0u; num6 < nu; num6++)
				{
					uint num7 = num + num5 * num4 + num6;
					indices.AddRange(new global::_003C_003Ez__ReadOnlyArray<uint>(new uint[6]
					{
						num7,
						num7 + 1,
						num7 + num4,
						num7 + 1,
						num7 + num4 + 1,
						num7 + num4
					}));
				}
			}
		}
	}

	private static Vector4[] MakeRig()
	{
		Vector3 p = new Vector3(0f, 9.6f, 0.6f);
		Vector3 p2 = new Vector3(0f, Hull.Gunwale(1f) + 0.6f, Hull.Z(1f) + 0.15f);
		Vector3 p3 = new Vector3(0f, Hull.Gunwale(0f) + 0.6f, Hull.Z(0f) - 0.15f);
		float u = 0.56f;
		List<(Vector4, Vector4)> list = new List<(Vector4, Vector4)>
		{
			(Fixed(new Vector3(0f, Hull.Keel(u) + 0.3f, 0.6f)), Fixed(p)),
			(Fixed(p), Fixed(p2)),
			(Fixed(p), Fixed(p3)),
			(Fixed(p), Fixed(new Vector3((0f - Hull.Half(u)) * 0.95f, Hull.Gunwale(u), 0.100000024f))),
			(Fixed(p), Fixed(new Vector3(Hull.Half(u) * 0.95f, Hull.Gunwale(u), 0.100000024f))),
			(Moves(Swung(SailPoint(0f, 1f) + new Vector3(0f, 0.06f, 0.15f))), Moves(Swung(SailPoint(1f, 1f) + new Vector3(0f, 0.06f, 0f)))),
			(Moves(Swung(SailPoint(1f, 0f))), Fixed(new Vector3(0.6f, Hull.Gunwale(0.12f) + 0.3f, Hull.Z(0.12f)))),
			(Fixed(new Vector3(0f, Hull.Gunwale(1f), Hull.Z(1f))), Fixed(p2)),
			(Fixed(new Vector3(0f, Hull.Gunwale(0f), Hull.Z(0f))), Fixed(p3))
		};
		ReadOnlySpan<float> readOnlySpan = new float[2] { -1f, 1f };
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			float num = readOnlySpan[i];
			Vector4? vector = null;
			for (int j = 0; j <= 14; j++)
			{
				float u2 = 0.07f + 0.86f * (float)j / 14f;
				Vector3 vector2 = new Vector3(num * Hull.Half(u2), Hull.Gunwale(u2), Hull.Z(u2));
				Vector4 vector3 = Fixed(vector2 + new Vector3(0f, 0.32f, 0f));
				list.Add((Fixed(vector2), vector3));
				if (vector.HasValue)
				{
					Vector4 valueOrDefault = vector.GetValueOrDefault();
					list.Add((valueOrDefault, vector3));
				}
				vector = vector3;
			}
		}
		return list.SelectMany(((Vector4, Vector4) s) => new Vector4[2] { s.Item1, s.Item2 }).ToArray();
		static Vector4 Fixed(Vector3 value)
		{
			return new Vector4(value, 1f);
		}
		static Vector4 Moves(Vector3 value)
		{
			return new Vector4(value, 2f);
		}
	}
}
