using System;
using System.Collections.Generic;
using System.Numerics;
using Melora.Live;
using Vortice.Direct3D11;

namespace Melora.Rendering.Live.Scenes;

public sealed class Silk : LiveScene
{
	private struct Uniforms
	{
		public Vector4 Eye;

		public Vector4 Forward;

		public Vector4 Right;

		public Vector4 Up;

		public Vector4 A;

		public Vector4 B;

		public Vector4 View;

		public Vector4 SwellAge;

		public Vector4 SwellPower;
	}

	private double clock;

	private double flow;

	private const double Period = 5120.0;

	private float bass;

	private float bassAverage;

	private float middle;

	private float top;

	private float flare;

	private int beats;

	private readonly List<Vector2> swells = new List<Vector2>();

	private float sinceSwell = 10f;

	private readonly ID3D11VertexShader vertex;

	private readonly ID3D11PixelShader pixel;

	private readonly ID3D11Buffer uniforms;

	private const string Source = "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct SilkU {\r\n    float4 eye, forward, right, up;\r\n    float4 a;   // aspect, time, flow, flare\r\n    float4 b;   // middle, top, reaction\r\n    float4 view;  // the view's shift\r\n    float4 swellAge, swellPower;\r\n};\r\ncbuffer SilkB : register(b0) { SilkU u; };\r\n\r\nstatic const float SILK_R = 0.05;        // the lip's radius\r\nstatic const int SILK_PERIOD = 512;      // the flow wraps round this many noise cells\r\n\r\n// value noise with an integer hash; its first coordinate repeats every SILK_PERIOD cells, so the flow can\r\n// wrap round without a jump. (The Mac's ((x % 512) + 512) % 512 is x & 511 for a power of two: HLSL's %\r\n// on a negative int isn't defined.)\r\nfloat silkHash(int2 c) {\r\n    c.x = c.x & (SILK_PERIOD - 1);\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat silkNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(silkHash(c), silkHash(c + int2(1, 0)), w.x),\r\n                lerp(silkHash(c + int2(0, 1)), silkHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\n\r\n// where along the flow (metres past the start of the lip; negative upstream) a point of the sheet is\r\nfloat silkAlong(float3 p) {\r\n    if (p.x < -SILK_R) return p.x + SILK_R;\r\n    if (p.y < -SILK_R) return SILK_R * 1.5707963 + (-SILK_R - p.y);\r\n    return SILK_R * atan2(p.x + SILK_R, p.y + SILK_R);\r\n}\r\n// the ray's first meeting with the block's top, lip or face (1e9: it misses)\r\nfloat silkHit(float3 ro, float3 rd, inout float3 n) {\r\n    float best = 1e9;\r\n    if (rd.y < 0.0) {\r\n        float t = -ro.y / rd.y;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.x <= -SILK_R && t < best) { best = t; n = float3(0, 1, 0); }\r\n    }\r\n    if (rd.x < 0.0) {\r\n        float t = -ro.x / rd.x;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.y <= -SILK_R && t < best) { best = t; n = float3(1, 0, 0); }\r\n    }\r\n    float2 o = ro.xy + SILK_R, d = rd.xy;\r\n    float a = dot(d, d), b = dot(o, d), c = dot(o, o) - SILK_R * SILK_R;\r\n    float h = b * b - a * c;\r\n    if (h > 0.0 && a > 1e-8) {\r\n        float t = (-b - sqrt(h)) / a;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.x >= -SILK_R && p.y >= -SILK_R && t < best) {\r\n            best = t;\r\n            n = float3(normalize(p.xy + SILK_R), 0.0);\r\n        }\r\n    }\r\n    return best;\r\n}\r\n\r\n// how far a thread is pushed sideways at (along, across): calm upstream, wavering more towards the lip and\r\n// more again as it falls; the kicks' swells bulge it as they pass\r\nfloat silkWaver(float along, float across, float flow, out float swell) {\r\n    float calm = smoothstep(-2.5, 0.0, along);\r\n    float wild = smoothstep(-0.1, 0.5, along);\r\n    float2 p = float2(along * 1.6 - flow * 1.6, across * 0.9);\r\n    float slow = silkNoise(p) - 0.5;\r\n    float quick = silkNoise(float2(along * 4.5 - flow * 4.5, across * 2.3 + 7.0)) - 0.5;\r\n    float ripple = silkNoise(float2(along * 11.0 - flow * 9.0, across * 4.0 + 3.0)) - 0.5;\r\n    swell = 0.0;\r\n    [unroll] for (int i = 0; i < 4; i++) {\r\n        float age = u.swellAge[i];\r\n        float at = -2.6 + age * 2.2;\r\n        float x = (along - at) / 0.45;\r\n        swell += exp(-x * x) * u.swellPower[i] * exp(-age * 0.45);\r\n    }\r\n    return 0.02 * slow + calm * (0.06 * slow + 0.035 * quick + 0.012 * ripple)\r\n         + wild * (0.06 * slow + 0.05 * quick + 0.035 * ripple)\r\n         + swell * 0.05 * sin(across * 9.0);\r\n}\r\n\r\nfloat4 silk_fragment(FilmOut pin) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + ((pin.uv.x * 2.0 - 1.0) * aspect * tanH + u.view.x) * u.right.xyz\r\n                                        + ((1.0 - pin.uv.y * 2.0) * tanH + u.view.y) * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float3 n = float3(0, 1, 0);\r\n    float t = silkHit(ro, rd, n);\r\n    // (Windows: the Mac returns black here at once; a ray that misses is followed on to a stand-in point\r\n    // instead and blacked out at the end, so its neighbours' ddx/ddy below never read a pixel that has\r\n    // stopped — every ray of this camera meets the block anyway)\r\n    bool missed = t > 1e8;\r\n    if (missed) t = 1.0;\r\n    float3 p = ro + rd * t;\r\n    float along = silkAlong(p);\r\n    float flow = u.a.z, flare = u.a.w;\r\n\r\n    // the threads: lines of the sheet a fixed distance apart across the flow, each pushed about\r\n    float spacing = 0.07;\r\n    float swell;\r\n    float across = p.z + silkWaver(along, p.z, flow, swell);\r\n    float q = across / spacing;\r\n    float k = floor(q + 0.5);\r\n    float fw = max(fwidth(q), 1e-4);\r\n    float dist = abs(q - k);\r\n    // each thread a few millimetres wide, never thinner than a pixel; where threads crowd closer than a\r\n    // couple of pixels apart they melt into a faint grey\r\n    float lineHalf = max(0.05, fw * 0.55);\r\n    float stroke = (1.0 - smoothstep(lineHalf - fw * 0.6, lineHalf + fw * 0.6, dist)) * min(1.0, 0.05 / lineHalf * 1.6);\r\n    float crowd = smoothstep(0.35, 0.9, fw);\r\n    stroke = lerp(stroke, 0.12, crowd);\r\n\r\n    // light: a soft light from above and in front, so the top is lit evenly, the lip catches it and the\r\n    // face is dimmer; along each thread, glints that ride the flow, brightest where the thread bends\r\n    float3 L = normalize(float3(0.6, 0.8, 0.45));\r\n    float facing = 0.7 + 0.3 * saturate(dot(n, L));\r\n    float3 h = normalize(L - rd);\r\n    float spec = pow(saturate(dot(n, h)), 30.0);\r\n    // (how fast the push changes along the flow, from how both change across the screen)\r\n    float pushed = across - p.z;\r\n    float2 gp = float2(ddx(pushed), ddy(pushed)), ga = float2(ddx(along), ddy(along));\r\n    float bend = min(abs(dot(gp, ga)) / max(dot(ga, ga), 1e-8), 1.0) * smoothstep(0.6, 0.2, fw);\r\n    float ride = silkNoise(float2(along * 3.5 - flow * 3.8, k * 0.61 + 11.0));\r\n    float glint = smoothstep(0.5, 0.9, ride) * (0.4 + 2.4 * smoothstep(0.05, 0.5, bend))\r\n                * (0.6 + 0.8 * exp(-along * along * 4.0));\r\n    float sparkle = 1.0 + u.b.y * 0.8 * (silkNoise(float2(along * 9.0 - flow * 9.0, k * 1.3 + u.a.y * 6.0)) - 0.4);\r\n    float bright = facing * (0.75 + 0.35 * smoothstep(-2.0, 0.0, along)) + spec * 1.2 + glint * sparkle * 1.4;\r\n    bright *= 1.0 + swell * 1.6 + flare * 0.25;\r\n\r\n    // as it falls the sheet frays: threads break into lengths, then into drops, and fade into mist below\r\n    float fall = smoothstep(2.2, 5.5, along);\r\n    float pieces = silkNoise(float2(along * (3.0 + 5.0 * fall) - flow * 5.5, k * 1.7 + 3.0));\r\n    stroke *= lerp(1.0, smoothstep(0.35, 0.5, pieces), fall * 0.85);\r\n    float3 colour = float3(0.93, 0.96, 1.0) * stroke * bright;\r\n    // drops thrown off the falling sheet: small sparks between the threads, falling with it\r\n    {\r\n        float dq = q + 0.5;\r\n        float dk = floor(dq);\r\n        float2 cell = float2(along * 5.0 - flow * 6.5, dk);\r\n        int2 ic = int2(floor(cell));\r\n        float lucky = silkHash(ic + int2(0, 977));\r\n        float at = silkHash(ic + int2(0, 31)) * 0.8 + 0.1;\r\n        float da = (frac(cell.x) - at) * 0.2;\r\n        float dx = (frac(dq) - 0.5) * spacing;\r\n        float drop = exp(-(da * da + dx * dx) / (0.00012 + fw * fw * spacing * spacing * 0.3));\r\n        float many = 0.93 - 0.06 * u.b.y - 0.05 * flare;\r\n        colour += float3(0.9, 0.95, 1.0) * drop * step(many, lucky) * smoothstep(0.15, 0.8, along) * (1.0 - crowd) * 1.3;\r\n    }\r\n    float mist = smoothstep(4.0, 9.0, along);\r\n    colour = lerp(colour, float3(0.1, 0.11, 0.13) * (0.5 + silkNoise(float2(p.z * 3.0, along * 1.5 - flow * 3.0))), mist * 0.6);\r\n    // far away, into the dark\r\n    colour *= exp(-max(t - 5.0, 0.0) * 0.07);\r\n    return missed ? float4(0.0, 0.0, 0.0, 1.0) : float4(colour, 1.0);\r\n}";

	public override FilmLook Look => new FilmLook(0.6f, 0.5f, 0.06f, 0.45f, 0.018f, 1f, 1f);

	public override bool UsesMultisampling => false;

	public Silk(LiveGpu gpu)
		: base(gpu)
	{
		vertex = gpu.Vertex("silk", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct SilkU {\r\n    float4 eye, forward, right, up;\r\n    float4 a;   // aspect, time, flow, flare\r\n    float4 b;   // middle, top, reaction\r\n    float4 view;  // the view's shift\r\n    float4 swellAge, swellPower;\r\n};\r\ncbuffer SilkB : register(b0) { SilkU u; };\r\n\r\nstatic const float SILK_R = 0.05;        // the lip's radius\r\nstatic const int SILK_PERIOD = 512;      // the flow wraps round this many noise cells\r\n\r\n// value noise with an integer hash; its first coordinate repeats every SILK_PERIOD cells, so the flow can\r\n// wrap round without a jump. (The Mac's ((x % 512) + 512) % 512 is x & 511 for a power of two: HLSL's %\r\n// on a negative int isn't defined.)\r\nfloat silkHash(int2 c) {\r\n    c.x = c.x & (SILK_PERIOD - 1);\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat silkNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(silkHash(c), silkHash(c + int2(1, 0)), w.x),\r\n                lerp(silkHash(c + int2(0, 1)), silkHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\n\r\n// where along the flow (metres past the start of the lip; negative upstream) a point of the sheet is\r\nfloat silkAlong(float3 p) {\r\n    if (p.x < -SILK_R) return p.x + SILK_R;\r\n    if (p.y < -SILK_R) return SILK_R * 1.5707963 + (-SILK_R - p.y);\r\n    return SILK_R * atan2(p.x + SILK_R, p.y + SILK_R);\r\n}\r\n// the ray's first meeting with the block's top, lip or face (1e9: it misses)\r\nfloat silkHit(float3 ro, float3 rd, inout float3 n) {\r\n    float best = 1e9;\r\n    if (rd.y < 0.0) {\r\n        float t = -ro.y / rd.y;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.x <= -SILK_R && t < best) { best = t; n = float3(0, 1, 0); }\r\n    }\r\n    if (rd.x < 0.0) {\r\n        float t = -ro.x / rd.x;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.y <= -SILK_R && t < best) { best = t; n = float3(1, 0, 0); }\r\n    }\r\n    float2 o = ro.xy + SILK_R, d = rd.xy;\r\n    float a = dot(d, d), b = dot(o, d), c = dot(o, o) - SILK_R * SILK_R;\r\n    float h = b * b - a * c;\r\n    if (h > 0.0 && a > 1e-8) {\r\n        float t = (-b - sqrt(h)) / a;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.x >= -SILK_R && p.y >= -SILK_R && t < best) {\r\n            best = t;\r\n            n = float3(normalize(p.xy + SILK_R), 0.0);\r\n        }\r\n    }\r\n    return best;\r\n}\r\n\r\n// how far a thread is pushed sideways at (along, across): calm upstream, wavering more towards the lip and\r\n// more again as it falls; the kicks' swells bulge it as they pass\r\nfloat silkWaver(float along, float across, float flow, out float swell) {\r\n    float calm = smoothstep(-2.5, 0.0, along);\r\n    float wild = smoothstep(-0.1, 0.5, along);\r\n    float2 p = float2(along * 1.6 - flow * 1.6, across * 0.9);\r\n    float slow = silkNoise(p) - 0.5;\r\n    float quick = silkNoise(float2(along * 4.5 - flow * 4.5, across * 2.3 + 7.0)) - 0.5;\r\n    float ripple = silkNoise(float2(along * 11.0 - flow * 9.0, across * 4.0 + 3.0)) - 0.5;\r\n    swell = 0.0;\r\n    [unroll] for (int i = 0; i < 4; i++) {\r\n        float age = u.swellAge[i];\r\n        float at = -2.6 + age * 2.2;\r\n        float x = (along - at) / 0.45;\r\n        swell += exp(-x * x) * u.swellPower[i] * exp(-age * 0.45);\r\n    }\r\n    return 0.02 * slow + calm * (0.06 * slow + 0.035 * quick + 0.012 * ripple)\r\n         + wild * (0.06 * slow + 0.05 * quick + 0.035 * ripple)\r\n         + swell * 0.05 * sin(across * 9.0);\r\n}\r\n\r\nfloat4 silk_fragment(FilmOut pin) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + ((pin.uv.x * 2.0 - 1.0) * aspect * tanH + u.view.x) * u.right.xyz\r\n                                        + ((1.0 - pin.uv.y * 2.0) * tanH + u.view.y) * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float3 n = float3(0, 1, 0);\r\n    float t = silkHit(ro, rd, n);\r\n    // (Windows: the Mac returns black here at once; a ray that misses is followed on to a stand-in point\r\n    // instead and blacked out at the end, so its neighbours' ddx/ddy below never read a pixel that has\r\n    // stopped — every ray of this camera meets the block anyway)\r\n    bool missed = t > 1e8;\r\n    if (missed) t = 1.0;\r\n    float3 p = ro + rd * t;\r\n    float along = silkAlong(p);\r\n    float flow = u.a.z, flare = u.a.w;\r\n\r\n    // the threads: lines of the sheet a fixed distance apart across the flow, each pushed about\r\n    float spacing = 0.07;\r\n    float swell;\r\n    float across = p.z + silkWaver(along, p.z, flow, swell);\r\n    float q = across / spacing;\r\n    float k = floor(q + 0.5);\r\n    float fw = max(fwidth(q), 1e-4);\r\n    float dist = abs(q - k);\r\n    // each thread a few millimetres wide, never thinner than a pixel; where threads crowd closer than a\r\n    // couple of pixels apart they melt into a faint grey\r\n    float lineHalf = max(0.05, fw * 0.55);\r\n    float stroke = (1.0 - smoothstep(lineHalf - fw * 0.6, lineHalf + fw * 0.6, dist)) * min(1.0, 0.05 / lineHalf * 1.6);\r\n    float crowd = smoothstep(0.35, 0.9, fw);\r\n    stroke = lerp(stroke, 0.12, crowd);\r\n\r\n    // light: a soft light from above and in front, so the top is lit evenly, the lip catches it and the\r\n    // face is dimmer; along each thread, glints that ride the flow, brightest where the thread bends\r\n    float3 L = normalize(float3(0.6, 0.8, 0.45));\r\n    float facing = 0.7 + 0.3 * saturate(dot(n, L));\r\n    float3 h = normalize(L - rd);\r\n    float spec = pow(saturate(dot(n, h)), 30.0);\r\n    // (how fast the push changes along the flow, from how both change across the screen)\r\n    float pushed = across - p.z;\r\n    float2 gp = float2(ddx(pushed), ddy(pushed)), ga = float2(ddx(along), ddy(along));\r\n    float bend = min(abs(dot(gp, ga)) / max(dot(ga, ga), 1e-8), 1.0) * smoothstep(0.6, 0.2, fw);\r\n    float ride = silkNoise(float2(along * 3.5 - flow * 3.8, k * 0.61 + 11.0));\r\n    float glint = smoothstep(0.5, 0.9, ride) * (0.4 + 2.4 * smoothstep(0.05, 0.5, bend))\r\n                * (0.6 + 0.8 * exp(-along * along * 4.0));\r\n    float sparkle = 1.0 + u.b.y * 0.8 * (silkNoise(float2(along * 9.0 - flow * 9.0, k * 1.3 + u.a.y * 6.0)) - 0.4);\r\n    float bright = facing * (0.75 + 0.35 * smoothstep(-2.0, 0.0, along)) + spec * 1.2 + glint * sparkle * 1.4;\r\n    bright *= 1.0 + swell * 1.6 + flare * 0.25;\r\n\r\n    // as it falls the sheet frays: threads break into lengths, then into drops, and fade into mist below\r\n    float fall = smoothstep(2.2, 5.5, along);\r\n    float pieces = silkNoise(float2(along * (3.0 + 5.0 * fall) - flow * 5.5, k * 1.7 + 3.0));\r\n    stroke *= lerp(1.0, smoothstep(0.35, 0.5, pieces), fall * 0.85);\r\n    float3 colour = float3(0.93, 0.96, 1.0) * stroke * bright;\r\n    // drops thrown off the falling sheet: small sparks between the threads, falling with it\r\n    {\r\n        float dq = q + 0.5;\r\n        float dk = floor(dq);\r\n        float2 cell = float2(along * 5.0 - flow * 6.5, dk);\r\n        int2 ic = int2(floor(cell));\r\n        float lucky = silkHash(ic + int2(0, 977));\r\n        float at = silkHash(ic + int2(0, 31)) * 0.8 + 0.1;\r\n        float da = (frac(cell.x) - at) * 0.2;\r\n        float dx = (frac(dq) - 0.5) * spacing;\r\n        float drop = exp(-(da * da + dx * dx) / (0.00012 + fw * fw * spacing * spacing * 0.3));\r\n        float many = 0.93 - 0.06 * u.b.y - 0.05 * flare;\r\n        colour += float3(0.9, 0.95, 1.0) * drop * step(many, lucky) * smoothstep(0.15, 0.8, along) * (1.0 - crowd) * 1.3;\r\n    }\r\n    float mist = smoothstep(4.0, 9.0, along);\r\n    colour = lerp(colour, float3(0.1, 0.11, 0.13) * (0.5 + silkNoise(float2(p.z * 3.0, along * 1.5 - flow * 3.0))), mist * 0.6);\r\n    // far away, into the dark\r\n    colour *= exp(-max(t - 5.0, 0.0) * 0.07);\r\n    return missed ? float4(0.0, 0.0, 0.0, 1.0) : float4(colour, 1.0);\r\n}", "film_fullscreen");
		pixel = gpu.Pixel("silk", "struct FilmOut { float4 position : SV_Position; float2 uv : TEXCOORD0; };\r\n\r\nFilmOut film_fullscreen(uint vid : SV_VertexID) {\r\n    float2 p = float2((vid << 1) & 2, vid & 2);\r\n    FilmOut o;\r\n    o.position = float4(p * 2.0 - 1.0, 0.0, 1.0);\r\n    o.uv = float2(p.x, 1.0 - p.y);\r\n    return o;\r\n}\r\nstruct SilkU {\r\n    float4 eye, forward, right, up;\r\n    float4 a;   // aspect, time, flow, flare\r\n    float4 b;   // middle, top, reaction\r\n    float4 view;  // the view's shift\r\n    float4 swellAge, swellPower;\r\n};\r\ncbuffer SilkB : register(b0) { SilkU u; };\r\n\r\nstatic const float SILK_R = 0.05;        // the lip's radius\r\nstatic const int SILK_PERIOD = 512;      // the flow wraps round this many noise cells\r\n\r\n// value noise with an integer hash; its first coordinate repeats every SILK_PERIOD cells, so the flow can\r\n// wrap round without a jump. (The Mac's ((x % 512) + 512) % 512 is x & 511 for a power of two: HLSL's %\r\n// on a negative int isn't defined.)\r\nfloat silkHash(int2 c) {\r\n    c.x = c.x & (SILK_PERIOD - 1);\r\n    uint2 q = asuint(c) * uint2(1597334673u, 3812015801u);\r\n    uint n = (q.x ^ q.y) * 1597334673u;\r\n    return float(n) * (1.0 / 4294967295.0);\r\n}\r\nfloat silkNoise(float2 p) {\r\n    float2 i = floor(p), f = p - i;\r\n    int2 c = int2(i);\r\n    float2 w = f * f * (3.0 - 2.0 * f);\r\n    return lerp(lerp(silkHash(c), silkHash(c + int2(1, 0)), w.x),\r\n                lerp(silkHash(c + int2(0, 1)), silkHash(c + int2(1, 1)), w.x), w.y);\r\n}\r\n\r\n// where along the flow (metres past the start of the lip; negative upstream) a point of the sheet is\r\nfloat silkAlong(float3 p) {\r\n    if (p.x < -SILK_R) return p.x + SILK_R;\r\n    if (p.y < -SILK_R) return SILK_R * 1.5707963 + (-SILK_R - p.y);\r\n    return SILK_R * atan2(p.x + SILK_R, p.y + SILK_R);\r\n}\r\n// the ray's first meeting with the block's top, lip or face (1e9: it misses)\r\nfloat silkHit(float3 ro, float3 rd, inout float3 n) {\r\n    float best = 1e9;\r\n    if (rd.y < 0.0) {\r\n        float t = -ro.y / rd.y;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.x <= -SILK_R && t < best) { best = t; n = float3(0, 1, 0); }\r\n    }\r\n    if (rd.x < 0.0) {\r\n        float t = -ro.x / rd.x;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.y <= -SILK_R && t < best) { best = t; n = float3(1, 0, 0); }\r\n    }\r\n    float2 o = ro.xy + SILK_R, d = rd.xy;\r\n    float a = dot(d, d), b = dot(o, d), c = dot(o, o) - SILK_R * SILK_R;\r\n    float h = b * b - a * c;\r\n    if (h > 0.0 && a > 1e-8) {\r\n        float t = (-b - sqrt(h)) / a;\r\n        float3 p = ro + rd * t;\r\n        if (t > 0.0 && p.x >= -SILK_R && p.y >= -SILK_R && t < best) {\r\n            best = t;\r\n            n = float3(normalize(p.xy + SILK_R), 0.0);\r\n        }\r\n    }\r\n    return best;\r\n}\r\n\r\n// how far a thread is pushed sideways at (along, across): calm upstream, wavering more towards the lip and\r\n// more again as it falls; the kicks' swells bulge it as they pass\r\nfloat silkWaver(float along, float across, float flow, out float swell) {\r\n    float calm = smoothstep(-2.5, 0.0, along);\r\n    float wild = smoothstep(-0.1, 0.5, along);\r\n    float2 p = float2(along * 1.6 - flow * 1.6, across * 0.9);\r\n    float slow = silkNoise(p) - 0.5;\r\n    float quick = silkNoise(float2(along * 4.5 - flow * 4.5, across * 2.3 + 7.0)) - 0.5;\r\n    float ripple = silkNoise(float2(along * 11.0 - flow * 9.0, across * 4.0 + 3.0)) - 0.5;\r\n    swell = 0.0;\r\n    [unroll] for (int i = 0; i < 4; i++) {\r\n        float age = u.swellAge[i];\r\n        float at = -2.6 + age * 2.2;\r\n        float x = (along - at) / 0.45;\r\n        swell += exp(-x * x) * u.swellPower[i] * exp(-age * 0.45);\r\n    }\r\n    return 0.02 * slow + calm * (0.06 * slow + 0.035 * quick + 0.012 * ripple)\r\n         + wild * (0.06 * slow + 0.05 * quick + 0.035 * ripple)\r\n         + swell * 0.05 * sin(across * 9.0);\r\n}\r\n\r\nfloat4 silk_fragment(FilmOut pin) : SV_Target {\r\n    float aspect = u.a.x, tanH = u.up.w;\r\n    float3 rd = normalize(u.forward.xyz + ((pin.uv.x * 2.0 - 1.0) * aspect * tanH + u.view.x) * u.right.xyz\r\n                                        + ((1.0 - pin.uv.y * 2.0) * tanH + u.view.y) * u.up.xyz);\r\n    float3 ro = u.eye.xyz;\r\n    float3 n = float3(0, 1, 0);\r\n    float t = silkHit(ro, rd, n);\r\n    // (Windows: the Mac returns black here at once; a ray that misses is followed on to a stand-in point\r\n    // instead and blacked out at the end, so its neighbours' ddx/ddy below never read a pixel that has\r\n    // stopped — every ray of this camera meets the block anyway)\r\n    bool missed = t > 1e8;\r\n    if (missed) t = 1.0;\r\n    float3 p = ro + rd * t;\r\n    float along = silkAlong(p);\r\n    float flow = u.a.z, flare = u.a.w;\r\n\r\n    // the threads: lines of the sheet a fixed distance apart across the flow, each pushed about\r\n    float spacing = 0.07;\r\n    float swell;\r\n    float across = p.z + silkWaver(along, p.z, flow, swell);\r\n    float q = across / spacing;\r\n    float k = floor(q + 0.5);\r\n    float fw = max(fwidth(q), 1e-4);\r\n    float dist = abs(q - k);\r\n    // each thread a few millimetres wide, never thinner than a pixel; where threads crowd closer than a\r\n    // couple of pixels apart they melt into a faint grey\r\n    float lineHalf = max(0.05, fw * 0.55);\r\n    float stroke = (1.0 - smoothstep(lineHalf - fw * 0.6, lineHalf + fw * 0.6, dist)) * min(1.0, 0.05 / lineHalf * 1.6);\r\n    float crowd = smoothstep(0.35, 0.9, fw);\r\n    stroke = lerp(stroke, 0.12, crowd);\r\n\r\n    // light: a soft light from above and in front, so the top is lit evenly, the lip catches it and the\r\n    // face is dimmer; along each thread, glints that ride the flow, brightest where the thread bends\r\n    float3 L = normalize(float3(0.6, 0.8, 0.45));\r\n    float facing = 0.7 + 0.3 * saturate(dot(n, L));\r\n    float3 h = normalize(L - rd);\r\n    float spec = pow(saturate(dot(n, h)), 30.0);\r\n    // (how fast the push changes along the flow, from how both change across the screen)\r\n    float pushed = across - p.z;\r\n    float2 gp = float2(ddx(pushed), ddy(pushed)), ga = float2(ddx(along), ddy(along));\r\n    float bend = min(abs(dot(gp, ga)) / max(dot(ga, ga), 1e-8), 1.0) * smoothstep(0.6, 0.2, fw);\r\n    float ride = silkNoise(float2(along * 3.5 - flow * 3.8, k * 0.61 + 11.0));\r\n    float glint = smoothstep(0.5, 0.9, ride) * (0.4 + 2.4 * smoothstep(0.05, 0.5, bend))\r\n                * (0.6 + 0.8 * exp(-along * along * 4.0));\r\n    float sparkle = 1.0 + u.b.y * 0.8 * (silkNoise(float2(along * 9.0 - flow * 9.0, k * 1.3 + u.a.y * 6.0)) - 0.4);\r\n    float bright = facing * (0.75 + 0.35 * smoothstep(-2.0, 0.0, along)) + spec * 1.2 + glint * sparkle * 1.4;\r\n    bright *= 1.0 + swell * 1.6 + flare * 0.25;\r\n\r\n    // as it falls the sheet frays: threads break into lengths, then into drops, and fade into mist below\r\n    float fall = smoothstep(2.2, 5.5, along);\r\n    float pieces = silkNoise(float2(along * (3.0 + 5.0 * fall) - flow * 5.5, k * 1.7 + 3.0));\r\n    stroke *= lerp(1.0, smoothstep(0.35, 0.5, pieces), fall * 0.85);\r\n    float3 colour = float3(0.93, 0.96, 1.0) * stroke * bright;\r\n    // drops thrown off the falling sheet: small sparks between the threads, falling with it\r\n    {\r\n        float dq = q + 0.5;\r\n        float dk = floor(dq);\r\n        float2 cell = float2(along * 5.0 - flow * 6.5, dk);\r\n        int2 ic = int2(floor(cell));\r\n        float lucky = silkHash(ic + int2(0, 977));\r\n        float at = silkHash(ic + int2(0, 31)) * 0.8 + 0.1;\r\n        float da = (frac(cell.x) - at) * 0.2;\r\n        float dx = (frac(dq) - 0.5) * spacing;\r\n        float drop = exp(-(da * da + dx * dx) / (0.00012 + fw * fw * spacing * spacing * 0.3));\r\n        float many = 0.93 - 0.06 * u.b.y - 0.05 * flare;\r\n        colour += float3(0.9, 0.95, 1.0) * drop * step(many, lucky) * smoothstep(0.15, 0.8, along) * (1.0 - crowd) * 1.3;\r\n    }\r\n    float mist = smoothstep(4.0, 9.0, along);\r\n    colour = lerp(colour, float3(0.1, 0.11, 0.13) * (0.5 + silkNoise(float2(p.z * 3.0, along * 1.5 - flow * 3.0))), mist * 0.6);\r\n    // far away, into the dark\r\n    colour *= exp(-max(t - 5.0, 0.0) * 0.07);\r\n    return missed ? float4(0.0, 0.0, 0.0, 1.0) : float4(colour, 1.0);\r\n}", "silk_fragment");
		uniforms = gpu.Constants<Uniforms>();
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
		flare = MathF.Max(flare * MathF.Pow(0.88f, num), y);
		sinceSwell += dt;
		if (flare * base.Reaction > 0.3f && num3 * base.Reaction <= 0.3f && sinceSwell > 0.25f)
		{
			swells.Add(new Vector2(0f, flare));
			if (swells.Count > 4)
			{
				swells.RemoveAt(0);
			}
			sinceSwell = 0f;
		}
		else if (sinceSwell < 0.12f && swells.Count > 0)
		{
			List<Vector2> list = swells;
			Vector2 vector = list[list.Count - 1];
			List<Vector2> list2 = swells;
			int index = list2.Count - 1;
			Vector2 value = vector;
			value.Y = MathF.Max(vector.Y, flare);
			list2[index] = value;
		}
		for (int i = 0; i < swells.Count; i++)
		{
			swells[i] += new Vector2(dt * base.Speed, 0f);
		}
		swells.RemoveAll((Vector2 s) => s.X > 6f);
		clock += dt * base.Speed;
		base.Time = (float)(clock % 4096.0);
		flow = (flow + (double)(dt * base.Speed * (0.55f + 0.45f * middle * base.Reaction + 0.5f * flare * base.Reaction))) % 5120.0;
	}

	public override void Draw(in LiveDraw d)
	{
		double num = clock % 100000.0;
		Vector3 v = new Vector3(0.85f + (float)Math.Sin(num * 0.05) * 0.04f, 0.56f + (float)Math.Sin(num * 0.07 + 1.0) * 0.03f, 0f);
		Vector3 v2 = new Vector3((float)Math.Sin(num * 0.04) * 0.01f, 0f, -1f);
		float num2 = MathF.Tan((float)Math.PI * 23f / 180f);
		Vector4 swellAge = new Vector4(99f);
		Vector4 zero = Vector4.Zero;
		int num3 = Math.Max(0, swells.Count - 4);
		for (int i = num3; i < swells.Count; i++)
		{
			swellAge[i - num3] = swells[i].X;
			zero[i - num3] = swells[i].Y * base.Reaction;
		}
		LiveGpu gpu = base.Gpu;
		ID3D11Buffer buffer = uniforms;
		Uniforms value = new Uniforms
		{
			Eye = LiveMath.V4(v, 1f),
			Forward = LiveMath.V4(v2, 0f),
			Right = Vector4.UnitX,
			Up = new Vector4(0f, 1f, 0f, num2),
			A = new Vector4(d.Aspect, base.Time, (float)flow, flare * base.Reaction),
			B = new Vector4(middle * base.Reaction, top * base.Reaction, base.Reaction, 0f),
			View = new Vector4((0f - d.Aspect) * num2 * 1.22f, (0f - num2) * 1.3f, 0f, 0f),
			SwellAge = swellAge,
			SwellPower = zero
		};
		gpu.Set(buffer, in value);
		ID3D11DeviceContext context = d.Context;
		context.VSSetShader(vertex);
		context.PSSetShader(pixel);
		context.PSSetConstantBuffer(0u, uniforms);
		context.Draw(3u, 0u);
	}

	public override void Dispose()
	{
		uniforms.Dispose();
		base.Dispose();
	}
}
