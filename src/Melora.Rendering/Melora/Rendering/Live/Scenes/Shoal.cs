using System;
using System.Collections.Generic;
using System.Numerics;
using Melora.Live;
using Vortice.DXGI;
using Vortice.Direct3D11;

namespace Melora.Rendering.Live.Scenes;

public sealed class Shoal : LiveScene
{
	private struct Uniforms
	{
		public Float4x4 ViewProjection;

		public Vector4 Eye;

		public Vector4 Forward;

		public Vector4 Right;

		public Vector4 Up;

		public Vector4 A;

		public Vector4 B;

		public Float4x4 Model;
	}

	public const int FishCount = 700;

	private double clock;

	private float bass;

	private float bassAverage;

	private float middle;

	private float top;

	private float flare;

	private int beats;

	private readonly Vector3[] position = new Vector3[700];

	private Vector3[] velocity = new Vector3[700];

	private Vector3[] newVelocity = new Vector3[700];

	private readonly float[] phase = new float[700];

	private readonly float[] bank = new float[700];

	private readonly float[] size = new float[700];

	private readonly Vector3[] lean = new Vector3[700];

	private Vector4 wave = new Vector4(0f, 0f, 0f, 99f);

	private float waveStrength;

	private float sinceWave = 10f;

	private int waveNumber;

	private readonly int[] reached = new int[700];

	private readonly float[] flash = new float[700];

	private readonly float[] rollWay = new float[700];

	private readonly float[] wobble = new float[4200];

	private readonly Random rng = new Random();

	private float aspect = 1.54f;

	private const int Buckets = 4096;

	private readonly int[] bucketStart = new int[4097];

	private readonly int[] fill = new int[4097];

	private readonly int[] sorted = new int[700];

	private readonly int[] fishBucket = new int[700];

	private readonly ID3D11VertexShader waterVertex;

	private readonly ID3D11VertexShader fishVertex;

	private readonly ID3D11PixelShader water;

	private readonly ID3D11PixelShader fishPixel;

	private readonly ID3D11Buffer uniforms;

	private readonly ID3D11Buffer instances;

	private readonly ID3D11ShaderResourceView instanceView;

	private readonly LiveModel? fish;

	private readonly Float4x4 fishSpace;

	private const string Source = "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct ShoalU {\r\n    float4x4 viewProjection;\r\n    float4 eye, forward, right, up;\r\n    float4 a;        // aspect, time\r\n    float4 b;        // flare, middle, top, reaction\r\n    float4x4 model;  // the fish model's space to a fish one long, nose +x, back +y\r\n};\r\ncbuffer ShoalB : register(b0) { ShoalU u; };\r\n\r\nstatic const float SHOAL_SURFACE = 2.6;   // how far above us the surface is\r\nstatic const float SHOAL_ROUND = 6.2831853 / 4096.0;   // a whole turn while the clock goes round\r\n\r\nfloat shoalHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat shoalNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(shoalHash(c), shoalHash(c + int2(1, 0)), w.x),\r\n                lerp(shoalHash(c + int2(0, 1)), shoalHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\nfloat2 shoalDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\n\r\nstatic const float3 SHOAL_SUN = float3(0.33, 0.9, 0.28);   // towards the sun, above and a little to the right\r\n\r\n// the water seen along a direction: what light is scattered towards us, bright teal looking up, deep blue\r\n// looking down, and brightest towards the sun\r\nfloat3 shoalWater(float3 d) {\r\n    float3 deep = float3(0.004, 0.02, 0.045), mid = float3(0.016, 0.11, 0.155), high = float3(0.05, 0.3, 0.37);\r\n    float3 col = lerp(deep, mid, smoothstep(-0.7, 0.0, d.y));\r\n    col = lerp(col, high, smoothstep(-0.05, 0.6, d.y));\r\n    float sun = saturate(dot(d, normalize(SHOAL_SUN)));\r\n    return col + float3(0.06, 0.25, 0.28) * pow(sun, 5.0) * 0.6;\r\n}\r\n\r\n// the sea's surface, height above its rest at p: long swells from a few ways, and finer chop over them\r\n// (the swells' speeds 1.1, 1.45, 1.9 as whole turns in the clock's round: 717, 945, 1239)\r\nfloat shoalWave(float2 p, float t) {\r\n    float h = sin(dot(p, float2(0.45, 0.89)) * 1.6 + t * (717.0 * SHOAL_ROUND)) * 0.12\r\n            + sin(dot(p, float2(-0.7, 0.71)) * 2.3 + t * (945.0 * SHOAL_ROUND)) * 0.07\r\n            + sin(dot(p, float2(0.95, -0.3)) * 3.4 + t * (1239.0 * SHOAL_ROUND)) * 0.04;\r\n    h += (shoalNoise(p * 1.7 + shoalDrift(t, 0.4, 0.3)) - 0.5) * 0.08\r\n       + (shoalNoise(p * 4.1 - shoalDrift(t, 0.7, 2.0)) - 0.5) * 0.035\r\n       + (shoalNoise(p * 9.0 + shoalDrift(t, 1.1, 4.0)) - 0.5) * 0.012;\r\n    return h;\r\n}\r\n// where the sun's light, bent by the waves, gathers into bright threads: the caustics, at a point under the\r\n// surface (looked up along the sun)\r\nfloat shoalCaustic(float2 p, float t) {\r\n    float a = shoalNoise(p * 1.3 + shoalDrift(t, 0.35, 1.0));\r\n    float b = shoalNoise(p * 1.3 * float2(1.0, -1.0) + float2(7.3, 2.1) - shoalDrift(t, 0.3, 3.0));\r\n    float ridge = 1.0 - abs(a - b) * 2.4;\r\n    return pow(saturate(ridge), 6.0);\r\n}\r\n\r\n// the surface from below: where its waves face us steeply enough the sky shines through (bright, rippling);\r\n// elsewhere it's a mirror of the water below it\r\nfloat3 shoalSurface(float3 s, float3 rd) {\r\n    float t = u.a.y;\r\n    float e = 0.05;\r\n    float h = shoalWave(s.xz, t);\r\n    float hx = (shoalWave(s.xz + float2(e, 0.0), t) - h) / e, hz = (shoalWave(s.xz + float2(0.0, e), t) - h) / e;\r\n    float3 n = normalize(float3(-hx, 1.0, -hz));\r\n    float3 N = -n;\r\n    float3 mirror = shoalWater(reflect(rd, N)) * 1.6 + float3(0.01, 0.05, 0.06);\r\n    // how much gets through, by Fresnel's law from water into air: none past the critical angle, and it fades\r\n    // smoothly to none as it nears it, so the bright patches have soft edges\r\n    float ci = saturate(-dot(rd, N)), eta = 1.33;\r\n    float st2 = eta * eta * (1.0 - ci * ci);\r\n    if (st2 >= 1.0) return mirror;\r\n    float ct = sqrt(1.0 - st2);\r\n    float rs = (eta * ci - ct) / (eta * ci + ct), rp = (eta * ct - ci) / (eta * ct + ci);\r\n    float F = saturate(0.5 * (rs * rs + rp * rp));\r\n    // (and a little more softly still, so the patches glow at their edges rather than end)\r\n    float through = (1.0 - F) * smoothstep(0.0, 0.35, 1.0 - st2);\r\n    float3 leaving = normalize(eta * rd + (eta * ci - ct) * N);\r\n    float3 sky = lerp(float3(0.28, 0.58, 0.66), float3(0.62, 0.84, 0.88), smoothstep(0.2, 0.9, leaving.y));\r\n    sky *= 0.8 + 0.4 * shoalNoise(s.xz * 3.0 + shoalDrift(t, 0.5, 1.0));\r\n    sky += float3(1.0, 0.95, 0.85) * pow(saturate(dot(leaving, normalize(SHOAL_SUN))), 60.0) * 2.5;\r\n    return lerp(mirror, sky * (1.0 + 0.6 * u.b.x), through);\r\n}\r\n\r\n// the light coming down through the water along a ray: sun shafts, sampled at a few depths along it, each\r\n// looked up along the sun to the caustics on the surface above it\r\nfloat shoalShafts(float3 ro, float3 rd, float jitter) {\r\n    float t = u.a.y;\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float sum = 0.0;\r\n    [loop] for (int i = 0; i < 5; i++) {\r\n        float d = 1.0 + (float(i) + jitter) * 2.6;\r\n        float3 x = ro + rd * d;\r\n        if (x.y > SHOAL_SURFACE) break;\r\n        float rise = (SHOAL_SURFACE - x.y) / sun.y;\r\n        float2 at = (x + sun * rise).xz;\r\n        float beam = smoothstep(0.42, 0.85, shoalNoise(at * 0.55 + shoalDrift(t, 0.08, 1.7)));\r\n        sum += beam * exp(-rise * 0.22) * exp(-d * 0.07);\r\n    }\r\n    return sum / 5.0;\r\n}\r\n\r\nfloat4 shoal_water(FilmOut i) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + (i.uv.x * 2.0 - 1.0) * aspect * tanH * u.right.xyz\r\n                                        + (1.0 - i.uv.y * 2.0) * tanH * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float t = u.a.y, flare = u.b.x;\r\n    float3 col = shoalWater(rd);\r\n    // the surface, the water's haze closing over it far off\r\n    if (rd.y > 0.0) {\r\n        float dist = (SHOAL_SURFACE - ro.y) / rd.y;\r\n        float3 s = ro + rd * dist;\r\n        float haze = 1.0 - exp(-dist * 0.085);\r\n        col = lerp(shoalSurface(s, rd), col, haze);\r\n    }\r\n    // the shafts of sunlight in the water, flaring on a kick\r\n    // (the samples start a little further in for each pixel, hiding their steps; only a little, so it doesn't\r\n    // turn to grain)\r\n    float jitter = 0.5 + (shoalHash(int2(i.position.xy)) - 0.5) * 0.35;\r\n    col += float3(0.15, 0.5, 0.54) * shoalShafts(ro, rd, jitter) * (1.15 + 0.9 * flare);\r\n    // specks drifting in the water, near and far (Windows: their drift, the Mac's t·(0.6, 0.35) and\r\n    // t·(0.35, 0.35), round shoalDrift's circle: the same speed and way, and no jump when the clock comes round)\r\n    [unroll] for (int layer = 0; layer < 2; layer++) {\r\n        float scale = layer == 0 ? 90.0 : 170.0;\r\n        float2 g = i.uv * float2(aspect, 1.0) * scale\r\n                 + (layer == 0 ? shoalDrift(t, 0.69462, 0.52807 - 1.5707963) : shoalDrift(t, 0.49497, 0.78540 - 1.5707963));\r\n        int2 c = int2(floor(g));\r\n        float lucky = shoalHash(c + int2(layer * 7919, 31));\r\n        float2 at = float2(shoalHash(c + int2(5, layer)), shoalHash(c + int2(layer, 9))) * 0.7 + 0.15;\r\n        float2 o = frac(g) - at;\r\n        float speck = exp(-dot(o, o) * (layer == 0 ? 160.0 : 400.0)) * step(0.93, lucky);\r\n        col += float3(0.25, 0.45, 0.5) * speck * (layer == 0 ? 0.3 : 0.18);\r\n    }\r\n    return float4(col, 1.0);\r\n}\r\n\r\n// the fish: the model's vertices (three float4 each: position, normal, texture place), and this frame's\r\n// fish (three float4 each: where and its tail's phase; its way and size; its bank and flash)\r\nStructuredBuffer<float4> mesh : register(t0);\r\nStructuredBuffer<float4> fish : register(t1);\r\nTexture2D tex : register(t2);\r\nSamplerState ms : register(s0);\r\nstruct FishOut {\r\n    float4 position : SV_Position;\r\n    float3 normal : TEXCOORD0;\r\n    float3 world : TEXCOORD1;\r\n    float2 uv : TEXCOORD2;\r\n    float back : TEXCOORD3;      // how much this point faces up the fish's back (dark) or down its belly (bright)\r\n    float flash : TEXCOORD4;     // the beat's wave passing through it\r\n};\r\n\r\nFishOut shoal_fish_vertex(uint vid : SV_VertexID, uint iid : SV_InstanceID) {\r\n    float4 vp = mesh[vid * 3], vn = mesh[vid * 3 + 1], vt = mesh[vid * 3 + 2];\r\n    float4 a = fish[iid * 3], b = fish[iid * 3 + 1], c = fish[iid * 3 + 2];\r\n    float3 p = a.xyz, vel = b.xyz;\r\n    float phase = a.w, size = b.w, bank = c.x;\r\n    // the model, in a fish's own space: one long, nose along +x, back up +y\r\n    float3 q = mul(u.model, float4(vp.xyz, 1.0)).xyz;\r\n    float3 nq = normalize(mul(u.model, float4(vn.xyz, 0.0)).xyz);\r\n    // the body bends side to side in a wave running back to the tail, more towards the tail\r\n    float tail = smoothstep(0.2, -0.5, q.x);\r\n    float bend = sin(phase - q.x * 6.0) * 0.09 * tail * tail + sin(phase - q.x * 6.0) * 0.012;\r\n    q.z += bend;\r\n    // its frame: nose along its way, rolled into its turn\r\n    float3 fwd = normalize(vel);\r\n    float3 side = normalize(cross(fwd, float3(0.0, 1.0, 0.0)));\r\n    float3 upv = cross(side, fwd);\r\n    float cb = cos(bank), sb = sin(bank);\r\n    float3 up2 = upv * cb + side * sb, side2 = side * cb - upv * sb;\r\n    float len = 0.36 * size;\r\n    float3 world = p + (fwd * q.x + up2 * q.y + side2 * q.z) * len;\r\n    FishOut o;\r\n    o.position = mul(u.viewProjection, float4(world, 1.0));\r\n    o.world = world;\r\n    o.normal = normalize(fwd * nq.x + up2 * nq.y + side2 * nq.z);\r\n    o.uv = vt.xy;\r\n    o.back = nq.y;\r\n    o.flash = c.y;\r\n    return o;\r\n}\r\n\r\nfloat4 shoal_fish(FishOut i) : SV_Target {\r\n    float3 n = normalize(i.normal);\r\n    float3 eye = u.eye.xyz;\r\n    float3 I = normalize(i.world - eye);\r\n    if (dot(n, I) > 0.0) n = -n;\r\n    float3 albedo = pow(tex.Sample(ms, i.uv).rgb, 2.2);\r\n    float lum = dot(albedo, float3(0.3, 0.55, 0.15));\r\n    // a silver fish: mostly a mirror of the water round it, tinted by its own colouring (dark back, stripes,\r\n    // pale belly), with the light from above on its back\r\n    float3 r = reflect(I, n);\r\n    // what a fish mirrors: the bright water towards the surface above, the dark below\r\n    float3 mirror = lerp(float3(0.06, 0.16, 0.2), float3(0.42, 0.68, 0.72), smoothstep(-0.55, 0.5, r.y));\r\n    float3 lit = albedo * (float3(0.25, 0.55, 0.6) * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5)) + 0.04);\r\n    float silver = smoothstep(0.02, 0.3, lum);\r\n    float3 col = lerp(lit * 1.6, mirror * (0.6 + 0.9 * lum) + albedo * 0.12, silver);\r\n    // the caustics play over its back: the surface's threads of light, looked up along the sun\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float rise = max(SHOAL_SURFACE - i.world.y, 0.0) / sun.y;\r\n    float caustic = shoalCaustic((i.world + sun * rise).xz, u.a.y) * exp(-rise * 0.25);\r\n    col *= 0.85 + caustic * 1.4 * saturate(n.y + 0.4);\r\n    // flashes where its side catches the sun, and as the beat's wave rolls it\r\n    float F = 0.2 + 0.8 * pow(1.0 - saturate(dot(n, -I)), 4.0);\r\n    float flash = pow(saturate(dot(r, sun)), 30.0) * (0.8 + 1.4 * u.b.z) * silver;\r\n    col += float3(0.65, 0.88, 0.92) * flash * 1.8 + mirror * F * 0.15;\r\n    col += mirror * i.flash * 0.9 * silver;\r\n    // far fish fade into the blue\r\n    float dist = length(i.world - eye);\r\n    col = lerp(col, shoalWater(I), saturate(1.0 - exp(-max(dist - 6.5, 0.0) * 0.12)));\r\n    return float4(col, 1.0);\r\n}";

	public override FilmLook Look => new FilmLook(0.9f, 0.45f, 0.35f, 0.75f, 0.02f, 1f, 1f, 0f, 0.8f);

	public override bool UsesDepth => true;

	public Shoal(LiveGpu gpu)
		: base(gpu)
	{
		waterVertex = gpu.Vertex("shoal", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct ShoalU {\r\n    float4x4 viewProjection;\r\n    float4 eye, forward, right, up;\r\n    float4 a;        // aspect, time\r\n    float4 b;        // flare, middle, top, reaction\r\n    float4x4 model;  // the fish model's space to a fish one long, nose +x, back +y\r\n};\r\ncbuffer ShoalB : register(b0) { ShoalU u; };\r\n\r\nstatic const float SHOAL_SURFACE = 2.6;   // how far above us the surface is\r\nstatic const float SHOAL_ROUND = 6.2831853 / 4096.0;   // a whole turn while the clock goes round\r\n\r\nfloat shoalHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat shoalNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(shoalHash(c), shoalHash(c + int2(1, 0)), w.x),\r\n                lerp(shoalHash(c + int2(0, 1)), shoalHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\nfloat2 shoalDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\n\r\nstatic const float3 SHOAL_SUN = float3(0.33, 0.9, 0.28);   // towards the sun, above and a little to the right\r\n\r\n// the water seen along a direction: what light is scattered towards us, bright teal looking up, deep blue\r\n// looking down, and brightest towards the sun\r\nfloat3 shoalWater(float3 d) {\r\n    float3 deep = float3(0.004, 0.02, 0.045), mid = float3(0.016, 0.11, 0.155), high = float3(0.05, 0.3, 0.37);\r\n    float3 col = lerp(deep, mid, smoothstep(-0.7, 0.0, d.y));\r\n    col = lerp(col, high, smoothstep(-0.05, 0.6, d.y));\r\n    float sun = saturate(dot(d, normalize(SHOAL_SUN)));\r\n    return col + float3(0.06, 0.25, 0.28) * pow(sun, 5.0) * 0.6;\r\n}\r\n\r\n// the sea's surface, height above its rest at p: long swells from a few ways, and finer chop over them\r\n// (the swells' speeds 1.1, 1.45, 1.9 as whole turns in the clock's round: 717, 945, 1239)\r\nfloat shoalWave(float2 p, float t) {\r\n    float h = sin(dot(p, float2(0.45, 0.89)) * 1.6 + t * (717.0 * SHOAL_ROUND)) * 0.12\r\n            + sin(dot(p, float2(-0.7, 0.71)) * 2.3 + t * (945.0 * SHOAL_ROUND)) * 0.07\r\n            + sin(dot(p, float2(0.95, -0.3)) * 3.4 + t * (1239.0 * SHOAL_ROUND)) * 0.04;\r\n    h += (shoalNoise(p * 1.7 + shoalDrift(t, 0.4, 0.3)) - 0.5) * 0.08\r\n       + (shoalNoise(p * 4.1 - shoalDrift(t, 0.7, 2.0)) - 0.5) * 0.035\r\n       + (shoalNoise(p * 9.0 + shoalDrift(t, 1.1, 4.0)) - 0.5) * 0.012;\r\n    return h;\r\n}\r\n// where the sun's light, bent by the waves, gathers into bright threads: the caustics, at a point under the\r\n// surface (looked up along the sun)\r\nfloat shoalCaustic(float2 p, float t) {\r\n    float a = shoalNoise(p * 1.3 + shoalDrift(t, 0.35, 1.0));\r\n    float b = shoalNoise(p * 1.3 * float2(1.0, -1.0) + float2(7.3, 2.1) - shoalDrift(t, 0.3, 3.0));\r\n    float ridge = 1.0 - abs(a - b) * 2.4;\r\n    return pow(saturate(ridge), 6.0);\r\n}\r\n\r\n// the surface from below: where its waves face us steeply enough the sky shines through (bright, rippling);\r\n// elsewhere it's a mirror of the water below it\r\nfloat3 shoalSurface(float3 s, float3 rd) {\r\n    float t = u.a.y;\r\n    float e = 0.05;\r\n    float h = shoalWave(s.xz, t);\r\n    float hx = (shoalWave(s.xz + float2(e, 0.0), t) - h) / e, hz = (shoalWave(s.xz + float2(0.0, e), t) - h) / e;\r\n    float3 n = normalize(float3(-hx, 1.0, -hz));\r\n    float3 N = -n;\r\n    float3 mirror = shoalWater(reflect(rd, N)) * 1.6 + float3(0.01, 0.05, 0.06);\r\n    // how much gets through, by Fresnel's law from water into air: none past the critical angle, and it fades\r\n    // smoothly to none as it nears it, so the bright patches have soft edges\r\n    float ci = saturate(-dot(rd, N)), eta = 1.33;\r\n    float st2 = eta * eta * (1.0 - ci * ci);\r\n    if (st2 >= 1.0) return mirror;\r\n    float ct = sqrt(1.0 - st2);\r\n    float rs = (eta * ci - ct) / (eta * ci + ct), rp = (eta * ct - ci) / (eta * ct + ci);\r\n    float F = saturate(0.5 * (rs * rs + rp * rp));\r\n    // (and a little more softly still, so the patches glow at their edges rather than end)\r\n    float through = (1.0 - F) * smoothstep(0.0, 0.35, 1.0 - st2);\r\n    float3 leaving = normalize(eta * rd + (eta * ci - ct) * N);\r\n    float3 sky = lerp(float3(0.28, 0.58, 0.66), float3(0.62, 0.84, 0.88), smoothstep(0.2, 0.9, leaving.y));\r\n    sky *= 0.8 + 0.4 * shoalNoise(s.xz * 3.0 + shoalDrift(t, 0.5, 1.0));\r\n    sky += float3(1.0, 0.95, 0.85) * pow(saturate(dot(leaving, normalize(SHOAL_SUN))), 60.0) * 2.5;\r\n    return lerp(mirror, sky * (1.0 + 0.6 * u.b.x), through);\r\n}\r\n\r\n// the light coming down through the water along a ray: sun shafts, sampled at a few depths along it, each\r\n// looked up along the sun to the caustics on the surface above it\r\nfloat shoalShafts(float3 ro, float3 rd, float jitter) {\r\n    float t = u.a.y;\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float sum = 0.0;\r\n    [loop] for (int i = 0; i < 5; i++) {\r\n        float d = 1.0 + (float(i) + jitter) * 2.6;\r\n        float3 x = ro + rd * d;\r\n        if (x.y > SHOAL_SURFACE) break;\r\n        float rise = (SHOAL_SURFACE - x.y) / sun.y;\r\n        float2 at = (x + sun * rise).xz;\r\n        float beam = smoothstep(0.42, 0.85, shoalNoise(at * 0.55 + shoalDrift(t, 0.08, 1.7)));\r\n        sum += beam * exp(-rise * 0.22) * exp(-d * 0.07);\r\n    }\r\n    return sum / 5.0;\r\n}\r\n\r\nfloat4 shoal_water(FilmOut i) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + (i.uv.x * 2.0 - 1.0) * aspect * tanH * u.right.xyz\r\n                                        + (1.0 - i.uv.y * 2.0) * tanH * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float t = u.a.y, flare = u.b.x;\r\n    float3 col = shoalWater(rd);\r\n    // the surface, the water's haze closing over it far off\r\n    if (rd.y > 0.0) {\r\n        float dist = (SHOAL_SURFACE - ro.y) / rd.y;\r\n        float3 s = ro + rd * dist;\r\n        float haze = 1.0 - exp(-dist * 0.085);\r\n        col = lerp(shoalSurface(s, rd), col, haze);\r\n    }\r\n    // the shafts of sunlight in the water, flaring on a kick\r\n    // (the samples start a little further in for each pixel, hiding their steps; only a little, so it doesn't\r\n    // turn to grain)\r\n    float jitter = 0.5 + (shoalHash(int2(i.position.xy)) - 0.5) * 0.35;\r\n    col += float3(0.15, 0.5, 0.54) * shoalShafts(ro, rd, jitter) * (1.15 + 0.9 * flare);\r\n    // specks drifting in the water, near and far (Windows: their drift, the Mac's t·(0.6, 0.35) and\r\n    // t·(0.35, 0.35), round shoalDrift's circle: the same speed and way, and no jump when the clock comes round)\r\n    [unroll] for (int layer = 0; layer < 2; layer++) {\r\n        float scale = layer == 0 ? 90.0 : 170.0;\r\n        float2 g = i.uv * float2(aspect, 1.0) * scale\r\n                 + (layer == 0 ? shoalDrift(t, 0.69462, 0.52807 - 1.5707963) : shoalDrift(t, 0.49497, 0.78540 - 1.5707963));\r\n        int2 c = int2(floor(g));\r\n        float lucky = shoalHash(c + int2(layer * 7919, 31));\r\n        float2 at = float2(shoalHash(c + int2(5, layer)), shoalHash(c + int2(layer, 9))) * 0.7 + 0.15;\r\n        float2 o = frac(g) - at;\r\n        float speck = exp(-dot(o, o) * (layer == 0 ? 160.0 : 400.0)) * step(0.93, lucky);\r\n        col += float3(0.25, 0.45, 0.5) * speck * (layer == 0 ? 0.3 : 0.18);\r\n    }\r\n    return float4(col, 1.0);\r\n}\r\n\r\n// the fish: the model's vertices (three float4 each: position, normal, texture place), and this frame's\r\n// fish (three float4 each: where and its tail's phase; its way and size; its bank and flash)\r\nStructuredBuffer<float4> mesh : register(t0);\r\nStructuredBuffer<float4> fish : register(t1);\r\nTexture2D tex : register(t2);\r\nSamplerState ms : register(s0);\r\nstruct FishOut {\r\n    float4 position : SV_Position;\r\n    float3 normal : TEXCOORD0;\r\n    float3 world : TEXCOORD1;\r\n    float2 uv : TEXCOORD2;\r\n    float back : TEXCOORD3;      // how much this point faces up the fish's back (dark) or down its belly (bright)\r\n    float flash : TEXCOORD4;     // the beat's wave passing through it\r\n};\r\n\r\nFishOut shoal_fish_vertex(uint vid : SV_VertexID, uint iid : SV_InstanceID) {\r\n    float4 vp = mesh[vid * 3], vn = mesh[vid * 3 + 1], vt = mesh[vid * 3 + 2];\r\n    float4 a = fish[iid * 3], b = fish[iid * 3 + 1], c = fish[iid * 3 + 2];\r\n    float3 p = a.xyz, vel = b.xyz;\r\n    float phase = a.w, size = b.w, bank = c.x;\r\n    // the model, in a fish's own space: one long, nose along +x, back up +y\r\n    float3 q = mul(u.model, float4(vp.xyz, 1.0)).xyz;\r\n    float3 nq = normalize(mul(u.model, float4(vn.xyz, 0.0)).xyz);\r\n    // the body bends side to side in a wave running back to the tail, more towards the tail\r\n    float tail = smoothstep(0.2, -0.5, q.x);\r\n    float bend = sin(phase - q.x * 6.0) * 0.09 * tail * tail + sin(phase - q.x * 6.0) * 0.012;\r\n    q.z += bend;\r\n    // its frame: nose along its way, rolled into its turn\r\n    float3 fwd = normalize(vel);\r\n    float3 side = normalize(cross(fwd, float3(0.0, 1.0, 0.0)));\r\n    float3 upv = cross(side, fwd);\r\n    float cb = cos(bank), sb = sin(bank);\r\n    float3 up2 = upv * cb + side * sb, side2 = side * cb - upv * sb;\r\n    float len = 0.36 * size;\r\n    float3 world = p + (fwd * q.x + up2 * q.y + side2 * q.z) * len;\r\n    FishOut o;\r\n    o.position = mul(u.viewProjection, float4(world, 1.0));\r\n    o.world = world;\r\n    o.normal = normalize(fwd * nq.x + up2 * nq.y + side2 * nq.z);\r\n    o.uv = vt.xy;\r\n    o.back = nq.y;\r\n    o.flash = c.y;\r\n    return o;\r\n}\r\n\r\nfloat4 shoal_fish(FishOut i) : SV_Target {\r\n    float3 n = normalize(i.normal);\r\n    float3 eye = u.eye.xyz;\r\n    float3 I = normalize(i.world - eye);\r\n    if (dot(n, I) > 0.0) n = -n;\r\n    float3 albedo = pow(tex.Sample(ms, i.uv).rgb, 2.2);\r\n    float lum = dot(albedo, float3(0.3, 0.55, 0.15));\r\n    // a silver fish: mostly a mirror of the water round it, tinted by its own colouring (dark back, stripes,\r\n    // pale belly), with the light from above on its back\r\n    float3 r = reflect(I, n);\r\n    // what a fish mirrors: the bright water towards the surface above, the dark below\r\n    float3 mirror = lerp(float3(0.06, 0.16, 0.2), float3(0.42, 0.68, 0.72), smoothstep(-0.55, 0.5, r.y));\r\n    float3 lit = albedo * (float3(0.25, 0.55, 0.6) * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5)) + 0.04);\r\n    float silver = smoothstep(0.02, 0.3, lum);\r\n    float3 col = lerp(lit * 1.6, mirror * (0.6 + 0.9 * lum) + albedo * 0.12, silver);\r\n    // the caustics play over its back: the surface's threads of light, looked up along the sun\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float rise = max(SHOAL_SURFACE - i.world.y, 0.0) / sun.y;\r\n    float caustic = shoalCaustic((i.world + sun * rise).xz, u.a.y) * exp(-rise * 0.25);\r\n    col *= 0.85 + caustic * 1.4 * saturate(n.y + 0.4);\r\n    // flashes where its side catches the sun, and as the beat's wave rolls it\r\n    float F = 0.2 + 0.8 * pow(1.0 - saturate(dot(n, -I)), 4.0);\r\n    float flash = pow(saturate(dot(r, sun)), 30.0) * (0.8 + 1.4 * u.b.z) * silver;\r\n    col += float3(0.65, 0.88, 0.92) * flash * 1.8 + mirror * F * 0.15;\r\n    col += mirror * i.flash * 0.9 * silver;\r\n    // far fish fade into the blue\r\n    float dist = length(i.world - eye);\r\n    col = lerp(col, shoalWater(I), saturate(1.0 - exp(-max(dist - 6.5, 0.0) * 0.12)));\r\n    return float4(col, 1.0);\r\n}", "film_fullscreen");
		water = gpu.Pixel("shoal", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct ShoalU {\r\n    float4x4 viewProjection;\r\n    float4 eye, forward, right, up;\r\n    float4 a;        // aspect, time\r\n    float4 b;        // flare, middle, top, reaction\r\n    float4x4 model;  // the fish model's space to a fish one long, nose +x, back +y\r\n};\r\ncbuffer ShoalB : register(b0) { ShoalU u; };\r\n\r\nstatic const float SHOAL_SURFACE = 2.6;   // how far above us the surface is\r\nstatic const float SHOAL_ROUND = 6.2831853 / 4096.0;   // a whole turn while the clock goes round\r\n\r\nfloat shoalHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat shoalNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(shoalHash(c), shoalHash(c + int2(1, 0)), w.x),\r\n                lerp(shoalHash(c + int2(0, 1)), shoalHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\nfloat2 shoalDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\n\r\nstatic const float3 SHOAL_SUN = float3(0.33, 0.9, 0.28);   // towards the sun, above and a little to the right\r\n\r\n// the water seen along a direction: what light is scattered towards us, bright teal looking up, deep blue\r\n// looking down, and brightest towards the sun\r\nfloat3 shoalWater(float3 d) {\r\n    float3 deep = float3(0.004, 0.02, 0.045), mid = float3(0.016, 0.11, 0.155), high = float3(0.05, 0.3, 0.37);\r\n    float3 col = lerp(deep, mid, smoothstep(-0.7, 0.0, d.y));\r\n    col = lerp(col, high, smoothstep(-0.05, 0.6, d.y));\r\n    float sun = saturate(dot(d, normalize(SHOAL_SUN)));\r\n    return col + float3(0.06, 0.25, 0.28) * pow(sun, 5.0) * 0.6;\r\n}\r\n\r\n// the sea's surface, height above its rest at p: long swells from a few ways, and finer chop over them\r\n// (the swells' speeds 1.1, 1.45, 1.9 as whole turns in the clock's round: 717, 945, 1239)\r\nfloat shoalWave(float2 p, float t) {\r\n    float h = sin(dot(p, float2(0.45, 0.89)) * 1.6 + t * (717.0 * SHOAL_ROUND)) * 0.12\r\n            + sin(dot(p, float2(-0.7, 0.71)) * 2.3 + t * (945.0 * SHOAL_ROUND)) * 0.07\r\n            + sin(dot(p, float2(0.95, -0.3)) * 3.4 + t * (1239.0 * SHOAL_ROUND)) * 0.04;\r\n    h += (shoalNoise(p * 1.7 + shoalDrift(t, 0.4, 0.3)) - 0.5) * 0.08\r\n       + (shoalNoise(p * 4.1 - shoalDrift(t, 0.7, 2.0)) - 0.5) * 0.035\r\n       + (shoalNoise(p * 9.0 + shoalDrift(t, 1.1, 4.0)) - 0.5) * 0.012;\r\n    return h;\r\n}\r\n// where the sun's light, bent by the waves, gathers into bright threads: the caustics, at a point under the\r\n// surface (looked up along the sun)\r\nfloat shoalCaustic(float2 p, float t) {\r\n    float a = shoalNoise(p * 1.3 + shoalDrift(t, 0.35, 1.0));\r\n    float b = shoalNoise(p * 1.3 * float2(1.0, -1.0) + float2(7.3, 2.1) - shoalDrift(t, 0.3, 3.0));\r\n    float ridge = 1.0 - abs(a - b) * 2.4;\r\n    return pow(saturate(ridge), 6.0);\r\n}\r\n\r\n// the surface from below: where its waves face us steeply enough the sky shines through (bright, rippling);\r\n// elsewhere it's a mirror of the water below it\r\nfloat3 shoalSurface(float3 s, float3 rd) {\r\n    float t = u.a.y;\r\n    float e = 0.05;\r\n    float h = shoalWave(s.xz, t);\r\n    float hx = (shoalWave(s.xz + float2(e, 0.0), t) - h) / e, hz = (shoalWave(s.xz + float2(0.0, e), t) - h) / e;\r\n    float3 n = normalize(float3(-hx, 1.0, -hz));\r\n    float3 N = -n;\r\n    float3 mirror = shoalWater(reflect(rd, N)) * 1.6 + float3(0.01, 0.05, 0.06);\r\n    // how much gets through, by Fresnel's law from water into air: none past the critical angle, and it fades\r\n    // smoothly to none as it nears it, so the bright patches have soft edges\r\n    float ci = saturate(-dot(rd, N)), eta = 1.33;\r\n    float st2 = eta * eta * (1.0 - ci * ci);\r\n    if (st2 >= 1.0) return mirror;\r\n    float ct = sqrt(1.0 - st2);\r\n    float rs = (eta * ci - ct) / (eta * ci + ct), rp = (eta * ct - ci) / (eta * ct + ci);\r\n    float F = saturate(0.5 * (rs * rs + rp * rp));\r\n    // (and a little more softly still, so the patches glow at their edges rather than end)\r\n    float through = (1.0 - F) * smoothstep(0.0, 0.35, 1.0 - st2);\r\n    float3 leaving = normalize(eta * rd + (eta * ci - ct) * N);\r\n    float3 sky = lerp(float3(0.28, 0.58, 0.66), float3(0.62, 0.84, 0.88), smoothstep(0.2, 0.9, leaving.y));\r\n    sky *= 0.8 + 0.4 * shoalNoise(s.xz * 3.0 + shoalDrift(t, 0.5, 1.0));\r\n    sky += float3(1.0, 0.95, 0.85) * pow(saturate(dot(leaving, normalize(SHOAL_SUN))), 60.0) * 2.5;\r\n    return lerp(mirror, sky * (1.0 + 0.6 * u.b.x), through);\r\n}\r\n\r\n// the light coming down through the water along a ray: sun shafts, sampled at a few depths along it, each\r\n// looked up along the sun to the caustics on the surface above it\r\nfloat shoalShafts(float3 ro, float3 rd, float jitter) {\r\n    float t = u.a.y;\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float sum = 0.0;\r\n    [loop] for (int i = 0; i < 5; i++) {\r\n        float d = 1.0 + (float(i) + jitter) * 2.6;\r\n        float3 x = ro + rd * d;\r\n        if (x.y > SHOAL_SURFACE) break;\r\n        float rise = (SHOAL_SURFACE - x.y) / sun.y;\r\n        float2 at = (x + sun * rise).xz;\r\n        float beam = smoothstep(0.42, 0.85, shoalNoise(at * 0.55 + shoalDrift(t, 0.08, 1.7)));\r\n        sum += beam * exp(-rise * 0.22) * exp(-d * 0.07);\r\n    }\r\n    return sum / 5.0;\r\n}\r\n\r\nfloat4 shoal_water(FilmOut i) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + (i.uv.x * 2.0 - 1.0) * aspect * tanH * u.right.xyz\r\n                                        + (1.0 - i.uv.y * 2.0) * tanH * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float t = u.a.y, flare = u.b.x;\r\n    float3 col = shoalWater(rd);\r\n    // the surface, the water's haze closing over it far off\r\n    if (rd.y > 0.0) {\r\n        float dist = (SHOAL_SURFACE - ro.y) / rd.y;\r\n        float3 s = ro + rd * dist;\r\n        float haze = 1.0 - exp(-dist * 0.085);\r\n        col = lerp(shoalSurface(s, rd), col, haze);\r\n    }\r\n    // the shafts of sunlight in the water, flaring on a kick\r\n    // (the samples start a little further in for each pixel, hiding their steps; only a little, so it doesn't\r\n    // turn to grain)\r\n    float jitter = 0.5 + (shoalHash(int2(i.position.xy)) - 0.5) * 0.35;\r\n    col += float3(0.15, 0.5, 0.54) * shoalShafts(ro, rd, jitter) * (1.15 + 0.9 * flare);\r\n    // specks drifting in the water, near and far (Windows: their drift, the Mac's t·(0.6, 0.35) and\r\n    // t·(0.35, 0.35), round shoalDrift's circle: the same speed and way, and no jump when the clock comes round)\r\n    [unroll] for (int layer = 0; layer < 2; layer++) {\r\n        float scale = layer == 0 ? 90.0 : 170.0;\r\n        float2 g = i.uv * float2(aspect, 1.0) * scale\r\n                 + (layer == 0 ? shoalDrift(t, 0.69462, 0.52807 - 1.5707963) : shoalDrift(t, 0.49497, 0.78540 - 1.5707963));\r\n        int2 c = int2(floor(g));\r\n        float lucky = shoalHash(c + int2(layer * 7919, 31));\r\n        float2 at = float2(shoalHash(c + int2(5, layer)), shoalHash(c + int2(layer, 9))) * 0.7 + 0.15;\r\n        float2 o = frac(g) - at;\r\n        float speck = exp(-dot(o, o) * (layer == 0 ? 160.0 : 400.0)) * step(0.93, lucky);\r\n        col += float3(0.25, 0.45, 0.5) * speck * (layer == 0 ? 0.3 : 0.18);\r\n    }\r\n    return float4(col, 1.0);\r\n}\r\n\r\n// the fish: the model's vertices (three float4 each: position, normal, texture place), and this frame's\r\n// fish (three float4 each: where and its tail's phase; its way and size; its bank and flash)\r\nStructuredBuffer<float4> mesh : register(t0);\r\nStructuredBuffer<float4> fish : register(t1);\r\nTexture2D tex : register(t2);\r\nSamplerState ms : register(s0);\r\nstruct FishOut {\r\n    float4 position : SV_Position;\r\n    float3 normal : TEXCOORD0;\r\n    float3 world : TEXCOORD1;\r\n    float2 uv : TEXCOORD2;\r\n    float back : TEXCOORD3;      // how much this point faces up the fish's back (dark) or down its belly (bright)\r\n    float flash : TEXCOORD4;     // the beat's wave passing through it\r\n};\r\n\r\nFishOut shoal_fish_vertex(uint vid : SV_VertexID, uint iid : SV_InstanceID) {\r\n    float4 vp = mesh[vid * 3], vn = mesh[vid * 3 + 1], vt = mesh[vid * 3 + 2];\r\n    float4 a = fish[iid * 3], b = fish[iid * 3 + 1], c = fish[iid * 3 + 2];\r\n    float3 p = a.xyz, vel = b.xyz;\r\n    float phase = a.w, size = b.w, bank = c.x;\r\n    // the model, in a fish's own space: one long, nose along +x, back up +y\r\n    float3 q = mul(u.model, float4(vp.xyz, 1.0)).xyz;\r\n    float3 nq = normalize(mul(u.model, float4(vn.xyz, 0.0)).xyz);\r\n    // the body bends side to side in a wave running back to the tail, more towards the tail\r\n    float tail = smoothstep(0.2, -0.5, q.x);\r\n    float bend = sin(phase - q.x * 6.0) * 0.09 * tail * tail + sin(phase - q.x * 6.0) * 0.012;\r\n    q.z += bend;\r\n    // its frame: nose along its way, rolled into its turn\r\n    float3 fwd = normalize(vel);\r\n    float3 side = normalize(cross(fwd, float3(0.0, 1.0, 0.0)));\r\n    float3 upv = cross(side, fwd);\r\n    float cb = cos(bank), sb = sin(bank);\r\n    float3 up2 = upv * cb + side * sb, side2 = side * cb - upv * sb;\r\n    float len = 0.36 * size;\r\n    float3 world = p + (fwd * q.x + up2 * q.y + side2 * q.z) * len;\r\n    FishOut o;\r\n    o.position = mul(u.viewProjection, float4(world, 1.0));\r\n    o.world = world;\r\n    o.normal = normalize(fwd * nq.x + up2 * nq.y + side2 * nq.z);\r\n    o.uv = vt.xy;\r\n    o.back = nq.y;\r\n    o.flash = c.y;\r\n    return o;\r\n}\r\n\r\nfloat4 shoal_fish(FishOut i) : SV_Target {\r\n    float3 n = normalize(i.normal);\r\n    float3 eye = u.eye.xyz;\r\n    float3 I = normalize(i.world - eye);\r\n    if (dot(n, I) > 0.0) n = -n;\r\n    float3 albedo = pow(tex.Sample(ms, i.uv).rgb, 2.2);\r\n    float lum = dot(albedo, float3(0.3, 0.55, 0.15));\r\n    // a silver fish: mostly a mirror of the water round it, tinted by its own colouring (dark back, stripes,\r\n    // pale belly), with the light from above on its back\r\n    float3 r = reflect(I, n);\r\n    // what a fish mirrors: the bright water towards the surface above, the dark below\r\n    float3 mirror = lerp(float3(0.06, 0.16, 0.2), float3(0.42, 0.68, 0.72), smoothstep(-0.55, 0.5, r.y));\r\n    float3 lit = albedo * (float3(0.25, 0.55, 0.6) * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5)) + 0.04);\r\n    float silver = smoothstep(0.02, 0.3, lum);\r\n    float3 col = lerp(lit * 1.6, mirror * (0.6 + 0.9 * lum) + albedo * 0.12, silver);\r\n    // the caustics play over its back: the surface's threads of light, looked up along the sun\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float rise = max(SHOAL_SURFACE - i.world.y, 0.0) / sun.y;\r\n    float caustic = shoalCaustic((i.world + sun * rise).xz, u.a.y) * exp(-rise * 0.25);\r\n    col *= 0.85 + caustic * 1.4 * saturate(n.y + 0.4);\r\n    // flashes where its side catches the sun, and as the beat's wave rolls it\r\n    float F = 0.2 + 0.8 * pow(1.0 - saturate(dot(n, -I)), 4.0);\r\n    float flash = pow(saturate(dot(r, sun)), 30.0) * (0.8 + 1.4 * u.b.z) * silver;\r\n    col += float3(0.65, 0.88, 0.92) * flash * 1.8 + mirror * F * 0.15;\r\n    col += mirror * i.flash * 0.9 * silver;\r\n    // far fish fade into the blue\r\n    float dist = length(i.world - eye);\r\n    col = lerp(col, shoalWater(I), saturate(1.0 - exp(-max(dist - 6.5, 0.0) * 0.12)));\r\n    return float4(col, 1.0);\r\n}", "shoal_water");
		fishVertex = gpu.Vertex("shoal", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct ShoalU {\r\n    float4x4 viewProjection;\r\n    float4 eye, forward, right, up;\r\n    float4 a;        // aspect, time\r\n    float4 b;        // flare, middle, top, reaction\r\n    float4x4 model;  // the fish model's space to a fish one long, nose +x, back +y\r\n};\r\ncbuffer ShoalB : register(b0) { ShoalU u; };\r\n\r\nstatic const float SHOAL_SURFACE = 2.6;   // how far above us the surface is\r\nstatic const float SHOAL_ROUND = 6.2831853 / 4096.0;   // a whole turn while the clock goes round\r\n\r\nfloat shoalHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat shoalNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(shoalHash(c), shoalHash(c + int2(1, 0)), w.x),\r\n                lerp(shoalHash(c + int2(0, 1)), shoalHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\nfloat2 shoalDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\n\r\nstatic const float3 SHOAL_SUN = float3(0.33, 0.9, 0.28);   // towards the sun, above and a little to the right\r\n\r\n// the water seen along a direction: what light is scattered towards us, bright teal looking up, deep blue\r\n// looking down, and brightest towards the sun\r\nfloat3 shoalWater(float3 d) {\r\n    float3 deep = float3(0.004, 0.02, 0.045), mid = float3(0.016, 0.11, 0.155), high = float3(0.05, 0.3, 0.37);\r\n    float3 col = lerp(deep, mid, smoothstep(-0.7, 0.0, d.y));\r\n    col = lerp(col, high, smoothstep(-0.05, 0.6, d.y));\r\n    float sun = saturate(dot(d, normalize(SHOAL_SUN)));\r\n    return col + float3(0.06, 0.25, 0.28) * pow(sun, 5.0) * 0.6;\r\n}\r\n\r\n// the sea's surface, height above its rest at p: long swells from a few ways, and finer chop over them\r\n// (the swells' speeds 1.1, 1.45, 1.9 as whole turns in the clock's round: 717, 945, 1239)\r\nfloat shoalWave(float2 p, float t) {\r\n    float h = sin(dot(p, float2(0.45, 0.89)) * 1.6 + t * (717.0 * SHOAL_ROUND)) * 0.12\r\n            + sin(dot(p, float2(-0.7, 0.71)) * 2.3 + t * (945.0 * SHOAL_ROUND)) * 0.07\r\n            + sin(dot(p, float2(0.95, -0.3)) * 3.4 + t * (1239.0 * SHOAL_ROUND)) * 0.04;\r\n    h += (shoalNoise(p * 1.7 + shoalDrift(t, 0.4, 0.3)) - 0.5) * 0.08\r\n       + (shoalNoise(p * 4.1 - shoalDrift(t, 0.7, 2.0)) - 0.5) * 0.035\r\n       + (shoalNoise(p * 9.0 + shoalDrift(t, 1.1, 4.0)) - 0.5) * 0.012;\r\n    return h;\r\n}\r\n// where the sun's light, bent by the waves, gathers into bright threads: the caustics, at a point under the\r\n// surface (looked up along the sun)\r\nfloat shoalCaustic(float2 p, float t) {\r\n    float a = shoalNoise(p * 1.3 + shoalDrift(t, 0.35, 1.0));\r\n    float b = shoalNoise(p * 1.3 * float2(1.0, -1.0) + float2(7.3, 2.1) - shoalDrift(t, 0.3, 3.0));\r\n    float ridge = 1.0 - abs(a - b) * 2.4;\r\n    return pow(saturate(ridge), 6.0);\r\n}\r\n\r\n// the surface from below: where its waves face us steeply enough the sky shines through (bright, rippling);\r\n// elsewhere it's a mirror of the water below it\r\nfloat3 shoalSurface(float3 s, float3 rd) {\r\n    float t = u.a.y;\r\n    float e = 0.05;\r\n    float h = shoalWave(s.xz, t);\r\n    float hx = (shoalWave(s.xz + float2(e, 0.0), t) - h) / e, hz = (shoalWave(s.xz + float2(0.0, e), t) - h) / e;\r\n    float3 n = normalize(float3(-hx, 1.0, -hz));\r\n    float3 N = -n;\r\n    float3 mirror = shoalWater(reflect(rd, N)) * 1.6 + float3(0.01, 0.05, 0.06);\r\n    // how much gets through, by Fresnel's law from water into air: none past the critical angle, and it fades\r\n    // smoothly to none as it nears it, so the bright patches have soft edges\r\n    float ci = saturate(-dot(rd, N)), eta = 1.33;\r\n    float st2 = eta * eta * (1.0 - ci * ci);\r\n    if (st2 >= 1.0) return mirror;\r\n    float ct = sqrt(1.0 - st2);\r\n    float rs = (eta * ci - ct) / (eta * ci + ct), rp = (eta * ct - ci) / (eta * ct + ci);\r\n    float F = saturate(0.5 * (rs * rs + rp * rp));\r\n    // (and a little more softly still, so the patches glow at their edges rather than end)\r\n    float through = (1.0 - F) * smoothstep(0.0, 0.35, 1.0 - st2);\r\n    float3 leaving = normalize(eta * rd + (eta * ci - ct) * N);\r\n    float3 sky = lerp(float3(0.28, 0.58, 0.66), float3(0.62, 0.84, 0.88), smoothstep(0.2, 0.9, leaving.y));\r\n    sky *= 0.8 + 0.4 * shoalNoise(s.xz * 3.0 + shoalDrift(t, 0.5, 1.0));\r\n    sky += float3(1.0, 0.95, 0.85) * pow(saturate(dot(leaving, normalize(SHOAL_SUN))), 60.0) * 2.5;\r\n    return lerp(mirror, sky * (1.0 + 0.6 * u.b.x), through);\r\n}\r\n\r\n// the light coming down through the water along a ray: sun shafts, sampled at a few depths along it, each\r\n// looked up along the sun to the caustics on the surface above it\r\nfloat shoalShafts(float3 ro, float3 rd, float jitter) {\r\n    float t = u.a.y;\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float sum = 0.0;\r\n    [loop] for (int i = 0; i < 5; i++) {\r\n        float d = 1.0 + (float(i) + jitter) * 2.6;\r\n        float3 x = ro + rd * d;\r\n        if (x.y > SHOAL_SURFACE) break;\r\n        float rise = (SHOAL_SURFACE - x.y) / sun.y;\r\n        float2 at = (x + sun * rise).xz;\r\n        float beam = smoothstep(0.42, 0.85, shoalNoise(at * 0.55 + shoalDrift(t, 0.08, 1.7)));\r\n        sum += beam * exp(-rise * 0.22) * exp(-d * 0.07);\r\n    }\r\n    return sum / 5.0;\r\n}\r\n\r\nfloat4 shoal_water(FilmOut i) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + (i.uv.x * 2.0 - 1.0) * aspect * tanH * u.right.xyz\r\n                                        + (1.0 - i.uv.y * 2.0) * tanH * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float t = u.a.y, flare = u.b.x;\r\n    float3 col = shoalWater(rd);\r\n    // the surface, the water's haze closing over it far off\r\n    if (rd.y > 0.0) {\r\n        float dist = (SHOAL_SURFACE - ro.y) / rd.y;\r\n        float3 s = ro + rd * dist;\r\n        float haze = 1.0 - exp(-dist * 0.085);\r\n        col = lerp(shoalSurface(s, rd), col, haze);\r\n    }\r\n    // the shafts of sunlight in the water, flaring on a kick\r\n    // (the samples start a little further in for each pixel, hiding their steps; only a little, so it doesn't\r\n    // turn to grain)\r\n    float jitter = 0.5 + (shoalHash(int2(i.position.xy)) - 0.5) * 0.35;\r\n    col += float3(0.15, 0.5, 0.54) * shoalShafts(ro, rd, jitter) * (1.15 + 0.9 * flare);\r\n    // specks drifting in the water, near and far (Windows: their drift, the Mac's t·(0.6, 0.35) and\r\n    // t·(0.35, 0.35), round shoalDrift's circle: the same speed and way, and no jump when the clock comes round)\r\n    [unroll] for (int layer = 0; layer < 2; layer++) {\r\n        float scale = layer == 0 ? 90.0 : 170.0;\r\n        float2 g = i.uv * float2(aspect, 1.0) * scale\r\n                 + (layer == 0 ? shoalDrift(t, 0.69462, 0.52807 - 1.5707963) : shoalDrift(t, 0.49497, 0.78540 - 1.5707963));\r\n        int2 c = int2(floor(g));\r\n        float lucky = shoalHash(c + int2(layer * 7919, 31));\r\n        float2 at = float2(shoalHash(c + int2(5, layer)), shoalHash(c + int2(layer, 9))) * 0.7 + 0.15;\r\n        float2 o = frac(g) - at;\r\n        float speck = exp(-dot(o, o) * (layer == 0 ? 160.0 : 400.0)) * step(0.93, lucky);\r\n        col += float3(0.25, 0.45, 0.5) * speck * (layer == 0 ? 0.3 : 0.18);\r\n    }\r\n    return float4(col, 1.0);\r\n}\r\n\r\n// the fish: the model's vertices (three float4 each: position, normal, texture place), and this frame's\r\n// fish (three float4 each: where and its tail's phase; its way and size; its bank and flash)\r\nStructuredBuffer<float4> mesh : register(t0);\r\nStructuredBuffer<float4> fish : register(t1);\r\nTexture2D tex : register(t2);\r\nSamplerState ms : register(s0);\r\nstruct FishOut {\r\n    float4 position : SV_Position;\r\n    float3 normal : TEXCOORD0;\r\n    float3 world : TEXCOORD1;\r\n    float2 uv : TEXCOORD2;\r\n    float back : TEXCOORD3;      // how much this point faces up the fish's back (dark) or down its belly (bright)\r\n    float flash : TEXCOORD4;     // the beat's wave passing through it\r\n};\r\n\r\nFishOut shoal_fish_vertex(uint vid : SV_VertexID, uint iid : SV_InstanceID) {\r\n    float4 vp = mesh[vid * 3], vn = mesh[vid * 3 + 1], vt = mesh[vid * 3 + 2];\r\n    float4 a = fish[iid * 3], b = fish[iid * 3 + 1], c = fish[iid * 3 + 2];\r\n    float3 p = a.xyz, vel = b.xyz;\r\n    float phase = a.w, size = b.w, bank = c.x;\r\n    // the model, in a fish's own space: one long, nose along +x, back up +y\r\n    float3 q = mul(u.model, float4(vp.xyz, 1.0)).xyz;\r\n    float3 nq = normalize(mul(u.model, float4(vn.xyz, 0.0)).xyz);\r\n    // the body bends side to side in a wave running back to the tail, more towards the tail\r\n    float tail = smoothstep(0.2, -0.5, q.x);\r\n    float bend = sin(phase - q.x * 6.0) * 0.09 * tail * tail + sin(phase - q.x * 6.0) * 0.012;\r\n    q.z += bend;\r\n    // its frame: nose along its way, rolled into its turn\r\n    float3 fwd = normalize(vel);\r\n    float3 side = normalize(cross(fwd, float3(0.0, 1.0, 0.0)));\r\n    float3 upv = cross(side, fwd);\r\n    float cb = cos(bank), sb = sin(bank);\r\n    float3 up2 = upv * cb + side * sb, side2 = side * cb - upv * sb;\r\n    float len = 0.36 * size;\r\n    float3 world = p + (fwd * q.x + up2 * q.y + side2 * q.z) * len;\r\n    FishOut o;\r\n    o.position = mul(u.viewProjection, float4(world, 1.0));\r\n    o.world = world;\r\n    o.normal = normalize(fwd * nq.x + up2 * nq.y + side2 * nq.z);\r\n    o.uv = vt.xy;\r\n    o.back = nq.y;\r\n    o.flash = c.y;\r\n    return o;\r\n}\r\n\r\nfloat4 shoal_fish(FishOut i) : SV_Target {\r\n    float3 n = normalize(i.normal);\r\n    float3 eye = u.eye.xyz;\r\n    float3 I = normalize(i.world - eye);\r\n    if (dot(n, I) > 0.0) n = -n;\r\n    float3 albedo = pow(tex.Sample(ms, i.uv).rgb, 2.2);\r\n    float lum = dot(albedo, float3(0.3, 0.55, 0.15));\r\n    // a silver fish: mostly a mirror of the water round it, tinted by its own colouring (dark back, stripes,\r\n    // pale belly), with the light from above on its back\r\n    float3 r = reflect(I, n);\r\n    // what a fish mirrors: the bright water towards the surface above, the dark below\r\n    float3 mirror = lerp(float3(0.06, 0.16, 0.2), float3(0.42, 0.68, 0.72), smoothstep(-0.55, 0.5, r.y));\r\n    float3 lit = albedo * (float3(0.25, 0.55, 0.6) * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5)) + 0.04);\r\n    float silver = smoothstep(0.02, 0.3, lum);\r\n    float3 col = lerp(lit * 1.6, mirror * (0.6 + 0.9 * lum) + albedo * 0.12, silver);\r\n    // the caustics play over its back: the surface's threads of light, looked up along the sun\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float rise = max(SHOAL_SURFACE - i.world.y, 0.0) / sun.y;\r\n    float caustic = shoalCaustic((i.world + sun * rise).xz, u.a.y) * exp(-rise * 0.25);\r\n    col *= 0.85 + caustic * 1.4 * saturate(n.y + 0.4);\r\n    // flashes where its side catches the sun, and as the beat's wave rolls it\r\n    float F = 0.2 + 0.8 * pow(1.0 - saturate(dot(n, -I)), 4.0);\r\n    float flash = pow(saturate(dot(r, sun)), 30.0) * (0.8 + 1.4 * u.b.z) * silver;\r\n    col += float3(0.65, 0.88, 0.92) * flash * 1.8 + mirror * F * 0.15;\r\n    col += mirror * i.flash * 0.9 * silver;\r\n    // far fish fade into the blue\r\n    float dist = length(i.world - eye);\r\n    col = lerp(col, shoalWater(I), saturate(1.0 - exp(-max(dist - 6.5, 0.0) * 0.12)));\r\n    return float4(col, 1.0);\r\n}", "shoal_fish_vertex");
		fishPixel = gpu.Pixel("shoal", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct ShoalU {\r\n    float4x4 viewProjection;\r\n    float4 eye, forward, right, up;\r\n    float4 a;        // aspect, time\r\n    float4 b;        // flare, middle, top, reaction\r\n    float4x4 model;  // the fish model's space to a fish one long, nose +x, back +y\r\n};\r\ncbuffer ShoalB : register(b0) { ShoalU u; };\r\n\r\nstatic const float SHOAL_SURFACE = 2.6;   // how far above us the surface is\r\nstatic const float SHOAL_ROUND = 6.2831853 / 4096.0;   // a whole turn while the clock goes round\r\n\r\nfloat shoalHash(int2 c) {\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat shoalNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(shoalHash(c), shoalHash(c + int2(1, 0)), w.x),\r\n                lerp(shoalHash(c + int2(0, 1)), shoalHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\nfloat2 shoalDrift(float t, float k, float heading) {\r\n    float a = t * (6.2831853 / 4096.0) + heading;\r\n    float r = k * 4096.0 / 6.2831853;\r\n    return (float2(cos(a), sin(a)) - float2(cos(heading), sin(heading))) * r;\r\n}\r\n\r\nstatic const float3 SHOAL_SUN = float3(0.33, 0.9, 0.28);   // towards the sun, above and a little to the right\r\n\r\n// the water seen along a direction: what light is scattered towards us, bright teal looking up, deep blue\r\n// looking down, and brightest towards the sun\r\nfloat3 shoalWater(float3 d) {\r\n    float3 deep = float3(0.004, 0.02, 0.045), mid = float3(0.016, 0.11, 0.155), high = float3(0.05, 0.3, 0.37);\r\n    float3 col = lerp(deep, mid, smoothstep(-0.7, 0.0, d.y));\r\n    col = lerp(col, high, smoothstep(-0.05, 0.6, d.y));\r\n    float sun = saturate(dot(d, normalize(SHOAL_SUN)));\r\n    return col + float3(0.06, 0.25, 0.28) * pow(sun, 5.0) * 0.6;\r\n}\r\n\r\n// the sea's surface, height above its rest at p: long swells from a few ways, and finer chop over them\r\n// (the swells' speeds 1.1, 1.45, 1.9 as whole turns in the clock's round: 717, 945, 1239)\r\nfloat shoalWave(float2 p, float t) {\r\n    float h = sin(dot(p, float2(0.45, 0.89)) * 1.6 + t * (717.0 * SHOAL_ROUND)) * 0.12\r\n            + sin(dot(p, float2(-0.7, 0.71)) * 2.3 + t * (945.0 * SHOAL_ROUND)) * 0.07\r\n            + sin(dot(p, float2(0.95, -0.3)) * 3.4 + t * (1239.0 * SHOAL_ROUND)) * 0.04;\r\n    h += (shoalNoise(p * 1.7 + shoalDrift(t, 0.4, 0.3)) - 0.5) * 0.08\r\n       + (shoalNoise(p * 4.1 - shoalDrift(t, 0.7, 2.0)) - 0.5) * 0.035\r\n       + (shoalNoise(p * 9.0 + shoalDrift(t, 1.1, 4.0)) - 0.5) * 0.012;\r\n    return h;\r\n}\r\n// where the sun's light, bent by the waves, gathers into bright threads: the caustics, at a point under the\r\n// surface (looked up along the sun)\r\nfloat shoalCaustic(float2 p, float t) {\r\n    float a = shoalNoise(p * 1.3 + shoalDrift(t, 0.35, 1.0));\r\n    float b = shoalNoise(p * 1.3 * float2(1.0, -1.0) + float2(7.3, 2.1) - shoalDrift(t, 0.3, 3.0));\r\n    float ridge = 1.0 - abs(a - b) * 2.4;\r\n    return pow(saturate(ridge), 6.0);\r\n}\r\n\r\n// the surface from below: where its waves face us steeply enough the sky shines through (bright, rippling);\r\n// elsewhere it's a mirror of the water below it\r\nfloat3 shoalSurface(float3 s, float3 rd) {\r\n    float t = u.a.y;\r\n    float e = 0.05;\r\n    float h = shoalWave(s.xz, t);\r\n    float hx = (shoalWave(s.xz + float2(e, 0.0), t) - h) / e, hz = (shoalWave(s.xz + float2(0.0, e), t) - h) / e;\r\n    float3 n = normalize(float3(-hx, 1.0, -hz));\r\n    float3 N = -n;\r\n    float3 mirror = shoalWater(reflect(rd, N)) * 1.6 + float3(0.01, 0.05, 0.06);\r\n    // how much gets through, by Fresnel's law from water into air: none past the critical angle, and it fades\r\n    // smoothly to none as it nears it, so the bright patches have soft edges\r\n    float ci = saturate(-dot(rd, N)), eta = 1.33;\r\n    float st2 = eta * eta * (1.0 - ci * ci);\r\n    if (st2 >= 1.0) return mirror;\r\n    float ct = sqrt(1.0 - st2);\r\n    float rs = (eta * ci - ct) / (eta * ci + ct), rp = (eta * ct - ci) / (eta * ct + ci);\r\n    float F = saturate(0.5 * (rs * rs + rp * rp));\r\n    // (and a little more softly still, so the patches glow at their edges rather than end)\r\n    float through = (1.0 - F) * smoothstep(0.0, 0.35, 1.0 - st2);\r\n    float3 leaving = normalize(eta * rd + (eta * ci - ct) * N);\r\n    float3 sky = lerp(float3(0.28, 0.58, 0.66), float3(0.62, 0.84, 0.88), smoothstep(0.2, 0.9, leaving.y));\r\n    sky *= 0.8 + 0.4 * shoalNoise(s.xz * 3.0 + shoalDrift(t, 0.5, 1.0));\r\n    sky += float3(1.0, 0.95, 0.85) * pow(saturate(dot(leaving, normalize(SHOAL_SUN))), 60.0) * 2.5;\r\n    return lerp(mirror, sky * (1.0 + 0.6 * u.b.x), through);\r\n}\r\n\r\n// the light coming down through the water along a ray: sun shafts, sampled at a few depths along it, each\r\n// looked up along the sun to the caustics on the surface above it\r\nfloat shoalShafts(float3 ro, float3 rd, float jitter) {\r\n    float t = u.a.y;\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float sum = 0.0;\r\n    [loop] for (int i = 0; i < 5; i++) {\r\n        float d = 1.0 + (float(i) + jitter) * 2.6;\r\n        float3 x = ro + rd * d;\r\n        if (x.y > SHOAL_SURFACE) break;\r\n        float rise = (SHOAL_SURFACE - x.y) / sun.y;\r\n        float2 at = (x + sun * rise).xz;\r\n        float beam = smoothstep(0.42, 0.85, shoalNoise(at * 0.55 + shoalDrift(t, 0.08, 1.7)));\r\n        sum += beam * exp(-rise * 0.22) * exp(-d * 0.07);\r\n    }\r\n    return sum / 5.0;\r\n}\r\n\r\nfloat4 shoal_water(FilmOut i) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + (i.uv.x * 2.0 - 1.0) * aspect * tanH * u.right.xyz\r\n                                        + (1.0 - i.uv.y * 2.0) * tanH * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float t = u.a.y, flare = u.b.x;\r\n    float3 col = shoalWater(rd);\r\n    // the surface, the water's haze closing over it far off\r\n    if (rd.y > 0.0) {\r\n        float dist = (SHOAL_SURFACE - ro.y) / rd.y;\r\n        float3 s = ro + rd * dist;\r\n        float haze = 1.0 - exp(-dist * 0.085);\r\n        col = lerp(shoalSurface(s, rd), col, haze);\r\n    }\r\n    // the shafts of sunlight in the water, flaring on a kick\r\n    // (the samples start a little further in for each pixel, hiding their steps; only a little, so it doesn't\r\n    // turn to grain)\r\n    float jitter = 0.5 + (shoalHash(int2(i.position.xy)) - 0.5) * 0.35;\r\n    col += float3(0.15, 0.5, 0.54) * shoalShafts(ro, rd, jitter) * (1.15 + 0.9 * flare);\r\n    // specks drifting in the water, near and far (Windows: their drift, the Mac's t·(0.6, 0.35) and\r\n    // t·(0.35, 0.35), round shoalDrift's circle: the same speed and way, and no jump when the clock comes round)\r\n    [unroll] for (int layer = 0; layer < 2; layer++) {\r\n        float scale = layer == 0 ? 90.0 : 170.0;\r\n        float2 g = i.uv * float2(aspect, 1.0) * scale\r\n                 + (layer == 0 ? shoalDrift(t, 0.69462, 0.52807 - 1.5707963) : shoalDrift(t, 0.49497, 0.78540 - 1.5707963));\r\n        int2 c = int2(floor(g));\r\n        float lucky = shoalHash(c + int2(layer * 7919, 31));\r\n        float2 at = float2(shoalHash(c + int2(5, layer)), shoalHash(c + int2(layer, 9))) * 0.7 + 0.15;\r\n        float2 o = frac(g) - at;\r\n        float speck = exp(-dot(o, o) * (layer == 0 ? 160.0 : 400.0)) * step(0.93, lucky);\r\n        col += float3(0.25, 0.45, 0.5) * speck * (layer == 0 ? 0.3 : 0.18);\r\n    }\r\n    return float4(col, 1.0);\r\n}\r\n\r\n// the fish: the model's vertices (three float4 each: position, normal, texture place), and this frame's\r\n// fish (three float4 each: where and its tail's phase; its way and size; its bank and flash)\r\nStructuredBuffer<float4> mesh : register(t0);\r\nStructuredBuffer<float4> fish : register(t1);\r\nTexture2D tex : register(t2);\r\nSamplerState ms : register(s0);\r\nstruct FishOut {\r\n    float4 position : SV_Position;\r\n    float3 normal : TEXCOORD0;\r\n    float3 world : TEXCOORD1;\r\n    float2 uv : TEXCOORD2;\r\n    float back : TEXCOORD3;      // how much this point faces up the fish's back (dark) or down its belly (bright)\r\n    float flash : TEXCOORD4;     // the beat's wave passing through it\r\n};\r\n\r\nFishOut shoal_fish_vertex(uint vid : SV_VertexID, uint iid : SV_InstanceID) {\r\n    float4 vp = mesh[vid * 3], vn = mesh[vid * 3 + 1], vt = mesh[vid * 3 + 2];\r\n    float4 a = fish[iid * 3], b = fish[iid * 3 + 1], c = fish[iid * 3 + 2];\r\n    float3 p = a.xyz, vel = b.xyz;\r\n    float phase = a.w, size = b.w, bank = c.x;\r\n    // the model, in a fish's own space: one long, nose along +x, back up +y\r\n    float3 q = mul(u.model, float4(vp.xyz, 1.0)).xyz;\r\n    float3 nq = normalize(mul(u.model, float4(vn.xyz, 0.0)).xyz);\r\n    // the body bends side to side in a wave running back to the tail, more towards the tail\r\n    float tail = smoothstep(0.2, -0.5, q.x);\r\n    float bend = sin(phase - q.x * 6.0) * 0.09 * tail * tail + sin(phase - q.x * 6.0) * 0.012;\r\n    q.z += bend;\r\n    // its frame: nose along its way, rolled into its turn\r\n    float3 fwd = normalize(vel);\r\n    float3 side = normalize(cross(fwd, float3(0.0, 1.0, 0.0)));\r\n    float3 upv = cross(side, fwd);\r\n    float cb = cos(bank), sb = sin(bank);\r\n    float3 up2 = upv * cb + side * sb, side2 = side * cb - upv * sb;\r\n    float len = 0.36 * size;\r\n    float3 world = p + (fwd * q.x + up2 * q.y + side2 * q.z) * len;\r\n    FishOut o;\r\n    o.position = mul(u.viewProjection, float4(world, 1.0));\r\n    o.world = world;\r\n    o.normal = normalize(fwd * nq.x + up2 * nq.y + side2 * nq.z);\r\n    o.uv = vt.xy;\r\n    o.back = nq.y;\r\n    o.flash = c.y;\r\n    return o;\r\n}\r\n\r\nfloat4 shoal_fish(FishOut i) : SV_Target {\r\n    float3 n = normalize(i.normal);\r\n    float3 eye = u.eye.xyz;\r\n    float3 I = normalize(i.world - eye);\r\n    if (dot(n, I) > 0.0) n = -n;\r\n    float3 albedo = pow(tex.Sample(ms, i.uv).rgb, 2.2);\r\n    float lum = dot(albedo, float3(0.3, 0.55, 0.15));\r\n    // a silver fish: mostly a mirror of the water round it, tinted by its own colouring (dark back, stripes,\r\n    // pale belly), with the light from above on its back\r\n    float3 r = reflect(I, n);\r\n    // what a fish mirrors: the bright water towards the surface above, the dark below\r\n    float3 mirror = lerp(float3(0.06, 0.16, 0.2), float3(0.42, 0.68, 0.72), smoothstep(-0.55, 0.5, r.y));\r\n    float3 lit = albedo * (float3(0.25, 0.55, 0.6) * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5)) + 0.04);\r\n    float silver = smoothstep(0.02, 0.3, lum);\r\n    float3 col = lerp(lit * 1.6, mirror * (0.6 + 0.9 * lum) + albedo * 0.12, silver);\r\n    // the caustics play over its back: the surface's threads of light, looked up along the sun\r\n    float3 sun = normalize(SHOAL_SUN);\r\n    float rise = max(SHOAL_SURFACE - i.world.y, 0.0) / sun.y;\r\n    float caustic = shoalCaustic((i.world + sun * rise).xz, u.a.y) * exp(-rise * 0.25);\r\n    col *= 0.85 + caustic * 1.4 * saturate(n.y + 0.4);\r\n    // flashes where its side catches the sun, and as the beat's wave rolls it\r\n    float F = 0.2 + 0.8 * pow(1.0 - saturate(dot(n, -I)), 4.0);\r\n    float flash = pow(saturate(dot(r, sun)), 30.0) * (0.8 + 1.4 * u.b.z) * silver;\r\n    col += float3(0.65, 0.88, 0.92) * flash * 1.8 + mirror * F * 0.15;\r\n    col += mirror * i.flash * 0.9 * silver;\r\n    // far fish fade into the blue\r\n    float dist = length(i.world - eye);\r\n    col = lerp(col, shoalWater(I), saturate(1.0 - exp(-max(dist - 6.5, 0.0) * 0.12)));\r\n    return float4(col, 1.0);\r\n}", "shoal_fish");
		uniforms = gpu.Constants<Uniforms>();
		instances = gpu.Device.CreateBuffer(new BufferDescription(33600u, BindFlags.ShaderResource, ResourceUsage.Dynamic, CpuAccessFlags.Write, ResourceOptionFlags.BufferStructured, 16u));
		instanceView = gpu.Device.CreateShaderResourceView(instances, new ShaderResourceViewDescription(instances, Format.Unknown, 0u, 2100u));
		fish = gpu.Model("LiveFish.glb");
		float num = MathF.Max(fish?.Height ?? 1f, 0.001f);
		Vector3 vector = fish?.Centre ?? Vector3.Zero;
		fishSpace = new Float4x4(new Vector4(0f, 0f, 1f / num, 0f), new Vector4(0f, 1f / num, 0f, 0f), new Vector4(1f / num, 0f, 0f, 0f), Vector4.UnitW) * Float4x4.Translation(-vector);
		ulong seed = 11400714819323198485uL;
		Vector3 vector2 = Lead(0.0);
		for (int i = 0; i < 700; i++)
		{
			Vector3 vector3 = Vector3.Normalize(new Vector3(Rand() - 0.5f, (Rand() - 0.5f) * 0.6f, Rand() - 0.5f) + new Vector3(0.0001f));
			position[i] = vector2 + vector3 * MathF.Pow(Rand(), 0.5f) * 1.6f;
			velocity[i] = new Vector3(1.4f, 0f, -0.2f) + new Vector3(Rand() - 0.5f, (Rand() - 0.5f) * 0.2f, Rand() - 0.5f) * 0.4f;
			phase[i] = Rand() * 6.28f;
			size[i] = 0.85f + 0.3f * Rand();
			lean[i] = new Vector3(Rand() - 0.5f, (Rand() - 0.5f) * 0.5f, Rand() - 0.5f) * 0.9f;
			rollWay[i] = ((!(Rand() < 0.5f)) ? 1 : (-1));
			wobble[i * 6] = MathF.Sin((float)i * 0.71f);
			wobble[i * 6 + 1] = MathF.Cos((float)i * 0.71f);
			wobble[i * 6 + 2] = MathF.Sin((float)i * 1.37f);
			wobble[i * 6 + 3] = MathF.Cos((float)i * 1.37f);
			wobble[i * 6 + 4] = MathF.Sin((float)i * 0.53f);
			wobble[i * 6 + 5] = MathF.Cos((float)i * 0.53f);
		}
		float Rand()
		{
			seed = seed * 6364136223846793005L + 1442695040888963407L;
			return (float)(seed >> 40) / 16777216f;
		}
	}

	private static Vector3 Lead(double t)
	{
		return new Vector3((float)(Math.Sin(t * 0.083) * 1.5 + Math.Sin(t * 0.047 + 1.3) * 0.7 + 0.4), (float)(Math.Sin(t * 0.061 + 2.1) * 0.4 + Math.Sin(t * 0.13) * 0.15 - 0.35), (float)(-6.2 + Math.Sin(t * 0.053 + 0.7) * 0.9));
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
		float y = MathF.Min(1.3f, MathF.Pow(MathF.Max(0f, bass - bassAverage * 1.05f) * 2.4f, 1.2f) + num2);
		float num3 = flare;
		flare = MathF.Max(flare * MathF.Pow(0.9f, num), y);
		clock = (clock + (double)(dt * base.Speed)) % 1000000000.0;
		base.Time = (float)(clock % 4096.0);
		sinceWave += dt;
		wave.W += dt;
		if (flare * base.Reaction > 0.3f && num3 * base.Reaction <= 0.3f && sinceWave > 0.25f)
		{
			Vector3 value = position[rng.Next(700)];
			wave = new Vector4(value, 0f);
			waveStrength = MathF.Min(1.1f, flare * base.Reaction);
			waveNumber++;
			sinceWave = 0f;
		}
		float num4 = MathF.Min(dt * base.Speed, 0.1f);
		while (num4 > 0.0001f)
		{
			float num5 = MathF.Min(num4, 1f / 60f);
			Simulate(num5);
			num4 -= num5;
		}
	}

	private static int Bucket(int x, int y, int z)
	{
		return ((x * 73856093) ^ (y * 19349663) ^ (z * 83492791)) & 0xFFF;
	}

	private static int Floor(float x)
	{
		return (int)MathF.Floor(x);
	}

	private void Simulate(float dt)
	{
		Array.Clear(bucketStart);
		for (int i = 0; i < 700; i++)
		{
			Vector3 vector = position[i] * (5f / 6f);
			int num = Bucket(Floor(vector.X), Floor(vector.Y), Floor(vector.Z));
			fishBucket[i] = num;
			bucketStart[num + 1]++;
		}
		for (int j = 0; j < 4096; j++)
		{
			bucketStart[j + 1] += bucketStart[j];
		}
		Array.Copy(bucketStart, fill, 4097);
		for (int k = 0; k < 700; k++)
		{
			sorted[fill[fishBucket[k]]++] = k;
		}
		Vector3 vector2 = Lead(clock);
		float num2 = 0.75f * (1f + 0.5f * middle * base.Reaction);
		float num3 = (float)Math.Sin(clock * 1.3);
		float num4 = (float)Math.Cos(clock * 1.3);
		float num5 = (float)Math.Sin(clock * 1.7);
		float num6 = (float)Math.Cos(clock * 1.7);
		float num7 = (float)Math.Sin(clock * 1.1);
		float num8 = (float)Math.Cos(clock * 1.1);
		Vector3 vector3 = new Vector3(wave.X, wave.Y, wave.Z);
		float num9 = wave.W * 5.5f;
		for (int l = 0; l < 700; l++)
		{
			Vector3 vector4 = position[l];
			Vector3 vector5 = velocity[l];
			float num10 = vector5.Length();
			Vector3 zero = Vector3.Zero;
			Vector3 zero2 = Vector3.Zero;
			Vector3 zero3 = Vector3.Zero;
			int num11 = 0;
			int num12 = 0;
			Vector3 vector6 = vector4 * (5f / 6f);
			int num13 = Floor(vector6.X);
			int num14 = Floor(vector6.Y);
			int num15 = Floor(vector6.Z);
			for (int m = -1; m <= 1; m++)
			{
				for (int n = -1; n <= 1; n++)
				{
					for (int num16 = -1; num16 <= 1; num16++)
					{
						int num17 = Bucket(num13 + m, num14 + n, num15 + num16);
						int num18 = bucketStart[num17];
						for (int num19 = bucketStart[num17 + 1]; num18 < num19; num18++)
						{
							int num20 = sorted[num18];
							if (num20 == l)
							{
								continue;
							}
							Vector3 vector7 = position[num20] - vector4;
							float num21 = vector7.LengthSquared();
							if (!(num21 > 1.44f) && !(Vector3.Dot(vector7, vector5) < -0.3f * MathF.Sqrt(num21) * num10))
							{
								num12++;
								zero2 += velocity[num20];
								zero3 += position[num20];
								if (num21 < 0.1936f)
								{
									zero -= vector7 / MathF.Max(num21, 0.004f);
									num11++;
								}
								if (num12 >= 24)
								{
									goto end_IL_03ab;
								}
							}
						}
					}
				}
				continue;
				end_IL_03ab:
				break;
			}
			Vector3 zero4 = Vector3.Zero;
			if (num12 > 0)
			{
				zero4 += (zero2 / num12 - vector5) * 2f;
				zero4 += (zero3 / num12 - vector4) * 1f;
			}
			if (num11 > 0)
			{
				zero4 += zero * 0.08f;
			}
			Vector3 vector8 = vector2 + lean[l] * 2.4f - vector4;
			zero4 += vector8 / MathF.Max(vector8.Length(), 0.5f) * 0.55f;
			float num22 = MathF.Max(0f - vector4.Z, 0.5f);
			float num23 = vector4.X / (num22 * 0.425f * aspect);
			float num24 = (vector4.Y / num22 - 0.08f) / 0.425f;
			zero4.X -= (MathF.Max(num23 - 0.78f, 0f) - MathF.Max(-0.78f - num23, 0f)) * num22 * 2.2f;
			zero4.Y -= (MathF.Max(num24 - 0.45f, 0f) - MathF.Max(-0.72f - num24, 0f)) * num22 * 2.2f;
			zero4.Z += MathF.Max(-9f - vector4.Z, 0f) * 1.5f - MathF.Max(vector4.Z + 4.6f, 0f) * 1.5f;
			if (reached[l] != waveNumber)
			{
				Vector3 vector9 = vector4 - vector3;
				float num25 = vector9.Length();
				if (num25 <= num9)
				{
					reached[l] = waveNumber;
					float num26 = waveStrength * MathF.Exp((0f - num25) * 0.15f);
					Vector3 vector10 = Vector3.Normalize(vector5);
					newVelocity[l] = vector5 + (vector9 / MathF.Max(num25, 0.2f) * 0.4f + vector10 * 0.9f) * num26;
					flash[l] = MathF.Max(flash[l], num26);
					rollWay[l] = 0f - rollWay[l];
					continue;
				}
			}
			float num27 = flash[l];
			int num28 = l * 6;
			Vector3 vector11 = new Vector3(num3 * wobble[num28 + 1] + num4 * wobble[num28], (num5 * wobble[num28 + 3] + num6 * wobble[num28 + 2]) * 0.4f, num8 * wobble[num28 + 5] - num7 * wobble[num28 + 4]);
			zero4 += vector11 * 0.25f;
			Vector3 vector12 = vector5 + zero4 * dt;
			float num29 = MathF.Sqrt(vector12.X * vector12.X + vector12.Z * vector12.Z);
			vector12.Y = Math.Clamp(vector12.Y, -0.3f * num29, 0.3f * num29) * (1f - 0.5f * dt);
			float num30 = vector12.Length();
			float num31 = num2 * (1f + 1.2f * num27);
			float num32 = MathF.Min(MathF.Max(num30, num2 * 0.7f), num31 * 1.3f);
			vector12 = vector12 / MathF.Max(num30, 0.0001f) * (num30 + (num32 - num30) * MathF.Min(1f, 3f * dt));
			newVelocity[l] = vector12;
			float num33 = Vector3.Cross(Vector3.Normalize(vector5), Vector3.Normalize(vector12)).Y / MathF.Max(dt, 0.0001f);
			bank[l] += (Math.Clamp((0f - num33) * 0.35f, -0.9f, 0.9f) - bank[l]) * MathF.Min(1f, 4f * dt);
		}
		Vector3[] array = newVelocity;
		Vector3[] array2 = velocity;
		velocity = array;
		newVelocity = array2;
		float num34 = MathF.Pow(0.03f, dt);
		for (int num35 = 0; num35 < 700; num35++)
		{
			position[num35] += velocity[num35] * dt;
			flash[num35] *= num34;
			phase[num35] = (phase[num35] + dt * (9f + 9f * velocity[num35].Length())) % ((float)Math.PI * 200f);
		}
	}

	public unsafe override void Draw(in LiveDraw d)
	{
		double num = clock;
		Vector3 vector = new Vector3((float)Math.Sin(num * 0.03) * 0.2f, (float)Math.Sin(num * 0.05) * 0.1f, 0f);
		Vector3 vector2 = Vector3.Normalize(new Vector3(0.02f, 0.08f, -1f));
		Vector3 vector3 = Vector3.Normalize(Vector3.Cross(vector2, Vector3.UnitY));
		Vector3 v = Vector3.Cross(vector3, vector2);
		float num2 = (float)Math.PI * 23f / 90f;
		Float4x4 float4x = Float4x4.Perspective(num2, d.Aspect, 0.1f, 100f);
		Float4x4 float4x2 = Float4x4.LookAt(vector, vector + vector2, Vector3.UnitY);
		aspect = d.Aspect;
		LiveGpu gpu = base.Gpu;
		ID3D11Buffer buffer = uniforms;
		Uniforms value = new Uniforms
		{
			ViewProjection = float4x * float4x2,
			Eye = LiveMath.V4(vector, 1f),
			Forward = LiveMath.V4(vector2, 0f),
			Right = LiveMath.V4(vector3, 0f),
			Up = LiveMath.V4(v, MathF.Tan(num2 / 2f)),
			A = new Vector4(d.Aspect, base.Time, 0f, 0f),
			B = new Vector4(flare * base.Reaction, middle * base.Reaction, top * base.Reaction, base.Reaction),
			Model = fishSpace
		};
		gpu.Set(buffer, in value);
		ID3D11DeviceContext context = d.Context;
		context.VSSetShader(waterVertex);
		context.PSSetShader(water);
		context.PSSetConstantBuffer(0u, uniforms);
		context.Draw(3u, 0u);
		if (fish != null)
		{
			Vector4* dataPointer = (Vector4*)context.Map(instances, MapMode.WriteDiscard).DataPointer;
			for (int i = 0; i < 700; i++)
			{
				dataPointer[i * 3] = LiveMath.V4(position[i], phase[i]);
				dataPointer[i * 3 + 1] = LiveMath.V4(velocity[i], size[i]);
				dataPointer[i * 3 + 2] = new Vector4(bank[i] + flash[i] * rollWay[i] * 1.1f, flash[i], 0f, 0f);
			}
			context.Unmap(instances, 0u);
			context.OMSetDepthStencilState(base.Gpu.DepthLess);
			context.VSSetShader(fishVertex);
			context.VSSetConstantBuffer(0u, uniforms);
			context.VSSetShaderResource(0u, fish.Vertices);
			context.VSSetShaderResource(1u, instanceView);
			context.PSSetShader(fishPixel);
			context.PSSetSampler(0u, base.Gpu.Mip);
			context.IASetIndexBuffer(fish.Indices, Format.R32_UInt, 0u);
			IReadOnlyList<LiveModel.Part> parts = fish.Parts;
			for (int j = 0; j < parts.Count; j++)
			{
				context.PSSetShaderResource(2u, parts[j].Texture ?? base.Gpu.White);
				context.DrawIndexedInstanced((uint)parts[j].Count, 700u, (uint)parts[j].Offset, 0, 0u);
			}
		}
	}

	public override void Dispose()
	{
		instanceView.Dispose();
		instances.Dispose();
		uniforms.Dispose();
		base.Dispose();
	}
}
