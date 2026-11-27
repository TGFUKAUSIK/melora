using System;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using Melora.Glow;
using Vortice.DXGI;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.Mathematics;

namespace Melora.Rendering.Glow;

public sealed class GlowShader : IDisposable
{
	private struct Uniforms
	{
		public float SizeX;

		public float SizeY;

		public float Corner;

		public float Stroke;

		public float NotchX;

		public float NotchY;

		public float NotchRound;

		public float Reach;

		public float Power;

		public float Phase;

		public float Arc;

		public float Time;

		public float FirstR;

		public float FirstG;

		public float FirstB;

		public float FirstA;

		public float SecondR;

		public float SecondG;

		public float SecondB;

		public float SecondA;

		public float Style;

		public float Wash;

		public float Depth;

		public float Strength;

		public float Scale;

		public float Join;

		public float Pad1;

		public float Pad2;
	}

	[ComImport]
	[Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface ID3DBlob
	{
		[PreserveSig]
		nint GetBufferPointer();

		[PreserveSig]
		nuint GetBufferSize();
	}

	private readonly ID3D11Device device;

	private readonly ID3D11VertexShader vs;

	private readonly ID3D11PixelShader ps;

	private readonly ID3D11Buffer constants;

	private readonly ID3D11BlendState blend;

	private const string Source = "struct Out { float4 pos : SV_Position; };\r\n\r\nOut rim_v(uint id : SV_VertexID)\r\n{\r\n    float2 p = float2((id << 1) & 2, id & 2);\r\n    Out o;\r\n    o.pos = float4(p * float2(2, -2) + float2(-1, 1), 0, 1);\r\n    return o;\r\n}\r\n\r\ncbuffer U : register(b0)\r\n{\r\n    float2 size; float corner; float stroke;\r\n    float2 notch; float notchRound; float reach;\r\n    float power; float phase; float arc; float time;\r\n    float4 first; float4 second;\r\n    float style; float wash; float depth; float strength;\r\n    float scale; float join; float2 pad;\r\n};\r\n\r\nstatic const float TAU = 6.28318;\r\n\r\nfloat box(float2 p, float2 half_, float r)\r\n{\r\n    float2 q = abs(p) - half_ + r;\r\n    return length(max(q, float2(0, 0))) + min(max(q.x, q.y), 0.0) - r;\r\n}\r\n\r\nfloat softMin(float a, float b, float k)\r\n{\r\n    float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0);\r\n    return lerp(b, a, h) - k * h * (1 - h);\r\n}\r\n\r\n// Metal's fract: always 0…1, also for negative numbers\r\nfloat fract_(float x) { return x - floor(x); }\r\n\r\n// GlowRim.swift rim_f, unchanged but for the language\r\nfloat4 rim(float2 p)\r\n{\r\n    float screen = box(p, size * 0.5, corner);\r\n    float inside = -screen;\r\n    float2 edges = size * 0.5 - abs(p);\r\n    float k = max(reach, 1.0);\r\n    float soft = softMin(edges.x, edges.y, k);\r\n    if (notch.x > 0)\r\n    {\r\n        float r = notchRound;\r\n        float2 middle = float2(0, -size.y * 0.5 + (notch.y - r) * 0.5);\r\n        float n = box(p - middle, float2(notch.x * 0.5, (notch.y + r) * 0.5), r);\r\n        // the Mac's join is r × 1.3; it's the island's flare's here (GlowNotch)\r\n        float h = clamp(0.5 + 0.5 * (screen + n) / join, 0.0, 1.0);\r\n        inside = -(lerp(-n, screen, h) + join * h * (1 - h));\r\n        soft = softMin(soft, n, max(reach * 0.6, 1.0));\r\n    }\r\n    if (inside < -1) return float4(0, 0, 0, 0);\r\n\r\n    float W = size.x * 0.5, H = size.y * 0.5;\r\n    float fromLeft = p.x + W, fromRight = W - p.x, fromTop = p.y + H, fromBottom = H - p.y;\r\n    float nearest = min(min(fromLeft, fromRight), min(fromTop, fromBottom));\r\n    float along;\r\n    if (nearest == fromTop) along = fromLeft;\r\n    else if (nearest == fromRight) along = 2 * W + fromTop;\r\n    else if (nearest == fromBottom) along = 2 * W + 2 * H + fromRight;\r\n    else along = 4 * W + 2 * H + fromBottom;\r\n    along /= 4 * (W + H);\r\n\r\n    float taper = 1, blend;\r\n    if (arc < 1)\r\n    {\r\n        float x = fract_(along - phase);\r\n        float tip = 0.1;\r\n        taper = smoothstep(0.0, tip, x) * (1 - smoothstep(arc - tip, arc, x));\r\n        if (x > arc) taper = 0;\r\n        taper = pow(max(taper, 0.0), 0.7);\r\n        blend = smoothstep(0.15, 0.85, x / arc);\r\n    }\r\n    else\r\n    {\r\n        blend = smoothstep(0.3, 0.72, 0.5 + 0.5 * cos(atan2(p.y, p.x) + phase * TAU));\r\n    }\r\n    float3 colour = lerp(first.rgb, second.rgb, blend);\r\n\r\n    float T = time, turn = along * TAU;\r\n    float waves = 0.5 * sin(turn * 3.0 + T * 2.3) + 0.3 * sin(turn * 7.0 - T * 3.4 + 1.3) + 0.2 * sin(turn * 13.0 + T * 5.1 + 4.0);\r\n    float width = stroke * taper * (0.62 + 0.5 * waves);\r\n\r\n    float line_ = 1 - smoothstep(width - 0.9, width + 0.9, inside);\r\n    if (taper <= 0) line_ = 0;\r\n    float near_ = exp(-max(soft - width, 0.0) / (reach * 0.22));\r\n    float far_ = exp(-max(soft - width, 0.0) / reach);\r\n    float a = saturate(line_ * 0.96 + (near_ * 0.5 + far_ * 0.2) * saturate(taper * 1.4)) * power;\r\n    float3 rgb = lerp(colour, float3(1, 1, 1), line_ * 0.2);\r\n    return float4(rgb * a, a);\r\n}\r\n\r\n// a CAGradientLayer's alpha along its axis: four stops (location, alpha), clamped at both ends\r\nfloat ramp(float t, float4 at, float4 alpha)\r\n{\r\n    t = saturate(t);\r\n    if (t <= at.y) return lerp(alpha.x, alpha.y, (t - at.x) / (at.y - at.x));\r\n    if (t <= at.z) return lerp(alpha.y, alpha.z, (t - at.y) / (at.z - at.y));\r\n    return lerp(alpha.z, alpha.w, (t - at.z) / (at.w - at.z));\r\n}\r\n\r\nfloat4 over(float4 top, float4 under) { return top + under * (1 - top.a); }\r\nfloat4 ink(float3 c, float a) { return float4(c * a, a); }\r\n\r\n// EdgeGlow's bands, top-left origin, `d` = how far the light reaches in (pixels)\r\nfloat4 edgesStyle(float2 q)\r\n{\r\n    float4 at = float4(0, 0.18, 0.45, 1), alpha = float4(1, 0.55, 0.2, 0);\r\n    float d = depth;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    // top and bottom in the first colour, the sides in the second; drawn top, bottom, left, right\r\n    if (q.y < d) c = over(ink(first.rgb, ramp(q.y / d, at, alpha)), c);\r\n    if (size.y - q.y < d) c = over(ink(first.rgb, ramp((size.y - q.y) / d, at, alpha)), c);\r\n    if (q.x < d) c = over(ink(second.rgb, ramp(q.x / d, at, alpha)), c);\r\n    if (size.x - q.x < d) c = over(ink(second.rgb, ramp((size.x - q.x) / d, at, alpha)), c);\r\n    return c * wash;\r\n}\r\n\r\n// round glows out of each corner, reaching 2.6 times as far, each a quarter in its r×r square\r\nfloat4 cornersStyle(float2 q)\r\n{\r\n    float4 at = float4(0, 0.22, 0.52, 1), alpha = float4(1, 0.72, 0.38, 0);\r\n    float r = depth * 2.6;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    float2 pts[4] = { float2(0, 0), float2(size.x, 0), float2(0, size.y), size };\r\n    [unroll] for (int i = 0; i < 4; i++)\r\n    {\r\n        float2 v = abs(q - pts[i]);\r\n        if (v.x < r && v.y < r)\r\n        {\r\n            float3 colour = (i == 0 || i == 3) ? first.rgb : second.rgb;\r\n            c = over(ink(colour, ramp(length(v) / r, at, alpha)), c);\r\n        }\r\n    }\r\n    return c * wash;\r\n}\r\n\r\n// a line of light down each side: a soft glow inward and the line itself, near white at its heart;\r\n// longer the stronger the beat, fading out towards both ends\r\nfloat4 sidesStyle(float2 q)\r\n{\r\n    float len = size.y * (0.5 + 0.48 * strength);\r\n    float deep = depth * 0.8;\r\n    float top = (size.y - len) * 0.5;\r\n    float v = (q.y - top) / len;\r\n    if (v < 0 || v > 1) return float4(0, 0, 0, 0);\r\n    float ends = v < 0.3 ? v / 0.3 : v > 0.7 ? (1 - v) / 0.3 : 1;\r\n    float lineW = 7 * scale;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    [unroll] for (int i = 0; i < 2; i++)\r\n    {\r\n        float x = i == 0 ? q.x : size.x - q.x;\r\n        if (x >= deep) continue;\r\n        float3 colour = i == 0 ? first.rgb : second.rgb;\r\n        float4 glow = ink(colour, ramp(x / deep, float4(0, 0.18, 0.5, 1), float4(0.9, 0.42, 0.14, 0)));\r\n        float4 side = glow;\r\n        if (x < lineW)\r\n        {\r\n            float t = x / lineW;\r\n            float3 heart = lerp(colour, float3(1, 1, 1), 0.45);\r\n            float4 l = t < 0.45 ? lerp(float4(heart, 1), float4(colour, 0.85), t / 0.45)\r\n                                : lerp(float4(colour, 0.85), float4(colour, 0), (t - 0.45) / 0.55);\r\n            side = over(ink(l.rgb, l.a), glow);\r\n        }\r\n        c = over(side * ends, c);\r\n    }\r\n    return c * wash;\r\n}\r\n\r\nfloat4 rim_f(Out i) : SV_Target\r\n{\r\n    float2 q = i.pos.xy;\r\n    if (style < 0.5) return rim(q - size * 0.5);\r\n    if (style < 1.5) return edgesStyle(q);\r\n    if (style < 2.5) return cornersStyle(q);\r\n    return sidesStyle(q);\r\n}";

	public GlowShader(ID3D11Device device)
	{
		this.device = device;
		byte[] shaderBytecode = Compile("struct Out { float4 pos : SV_Position; };\r\n\r\nOut rim_v(uint id : SV_VertexID)\r\n{\r\n    float2 p = float2((id << 1) & 2, id & 2);\r\n    Out o;\r\n    o.pos = float4(p * float2(2, -2) + float2(-1, 1), 0, 1);\r\n    return o;\r\n}\r\n\r\ncbuffer U : register(b0)\r\n{\r\n    float2 size; float corner; float stroke;\r\n    float2 notch; float notchRound; float reach;\r\n    float power; float phase; float arc; float time;\r\n    float4 first; float4 second;\r\n    float style; float wash; float depth; float strength;\r\n    float scale; float join; float2 pad;\r\n};\r\n\r\nstatic const float TAU = 6.28318;\r\n\r\nfloat box(float2 p, float2 half_, float r)\r\n{\r\n    float2 q = abs(p) - half_ + r;\r\n    return length(max(q, float2(0, 0))) + min(max(q.x, q.y), 0.0) - r;\r\n}\r\n\r\nfloat softMin(float a, float b, float k)\r\n{\r\n    float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0);\r\n    return lerp(b, a, h) - k * h * (1 - h);\r\n}\r\n\r\n// Metal's fract: always 0…1, also for negative numbers\r\nfloat fract_(float x) { return x - floor(x); }\r\n\r\n// GlowRim.swift rim_f, unchanged but for the language\r\nfloat4 rim(float2 p)\r\n{\r\n    float screen = box(p, size * 0.5, corner);\r\n    float inside = -screen;\r\n    float2 edges = size * 0.5 - abs(p);\r\n    float k = max(reach, 1.0);\r\n    float soft = softMin(edges.x, edges.y, k);\r\n    if (notch.x > 0)\r\n    {\r\n        float r = notchRound;\r\n        float2 middle = float2(0, -size.y * 0.5 + (notch.y - r) * 0.5);\r\n        float n = box(p - middle, float2(notch.x * 0.5, (notch.y + r) * 0.5), r);\r\n        // the Mac's join is r × 1.3; it's the island's flare's here (GlowNotch)\r\n        float h = clamp(0.5 + 0.5 * (screen + n) / join, 0.0, 1.0);\r\n        inside = -(lerp(-n, screen, h) + join * h * (1 - h));\r\n        soft = softMin(soft, n, max(reach * 0.6, 1.0));\r\n    }\r\n    if (inside < -1) return float4(0, 0, 0, 0);\r\n\r\n    float W = size.x * 0.5, H = size.y * 0.5;\r\n    float fromLeft = p.x + W, fromRight = W - p.x, fromTop = p.y + H, fromBottom = H - p.y;\r\n    float nearest = min(min(fromLeft, fromRight), min(fromTop, fromBottom));\r\n    float along;\r\n    if (nearest == fromTop) along = fromLeft;\r\n    else if (nearest == fromRight) along = 2 * W + fromTop;\r\n    else if (nearest == fromBottom) along = 2 * W + 2 * H + fromRight;\r\n    else along = 4 * W + 2 * H + fromBottom;\r\n    along /= 4 * (W + H);\r\n\r\n    float taper = 1, blend;\r\n    if (arc < 1)\r\n    {\r\n        float x = fract_(along - phase);\r\n        float tip = 0.1;\r\n        taper = smoothstep(0.0, tip, x) * (1 - smoothstep(arc - tip, arc, x));\r\n        if (x > arc) taper = 0;\r\n        taper = pow(max(taper, 0.0), 0.7);\r\n        blend = smoothstep(0.15, 0.85, x / arc);\r\n    }\r\n    else\r\n    {\r\n        blend = smoothstep(0.3, 0.72, 0.5 + 0.5 * cos(atan2(p.y, p.x) + phase * TAU));\r\n    }\r\n    float3 colour = lerp(first.rgb, second.rgb, blend);\r\n\r\n    float T = time, turn = along * TAU;\r\n    float waves = 0.5 * sin(turn * 3.0 + T * 2.3) + 0.3 * sin(turn * 7.0 - T * 3.4 + 1.3) + 0.2 * sin(turn * 13.0 + T * 5.1 + 4.0);\r\n    float width = stroke * taper * (0.62 + 0.5 * waves);\r\n\r\n    float line_ = 1 - smoothstep(width - 0.9, width + 0.9, inside);\r\n    if (taper <= 0) line_ = 0;\r\n    float near_ = exp(-max(soft - width, 0.0) / (reach * 0.22));\r\n    float far_ = exp(-max(soft - width, 0.0) / reach);\r\n    float a = saturate(line_ * 0.96 + (near_ * 0.5 + far_ * 0.2) * saturate(taper * 1.4)) * power;\r\n    float3 rgb = lerp(colour, float3(1, 1, 1), line_ * 0.2);\r\n    return float4(rgb * a, a);\r\n}\r\n\r\n// a CAGradientLayer's alpha along its axis: four stops (location, alpha), clamped at both ends\r\nfloat ramp(float t, float4 at, float4 alpha)\r\n{\r\n    t = saturate(t);\r\n    if (t <= at.y) return lerp(alpha.x, alpha.y, (t - at.x) / (at.y - at.x));\r\n    if (t <= at.z) return lerp(alpha.y, alpha.z, (t - at.y) / (at.z - at.y));\r\n    return lerp(alpha.z, alpha.w, (t - at.z) / (at.w - at.z));\r\n}\r\n\r\nfloat4 over(float4 top, float4 under) { return top + under * (1 - top.a); }\r\nfloat4 ink(float3 c, float a) { return float4(c * a, a); }\r\n\r\n// EdgeGlow's bands, top-left origin, `d` = how far the light reaches in (pixels)\r\nfloat4 edgesStyle(float2 q)\r\n{\r\n    float4 at = float4(0, 0.18, 0.45, 1), alpha = float4(1, 0.55, 0.2, 0);\r\n    float d = depth;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    // top and bottom in the first colour, the sides in the second; drawn top, bottom, left, right\r\n    if (q.y < d) c = over(ink(first.rgb, ramp(q.y / d, at, alpha)), c);\r\n    if (size.y - q.y < d) c = over(ink(first.rgb, ramp((size.y - q.y) / d, at, alpha)), c);\r\n    if (q.x < d) c = over(ink(second.rgb, ramp(q.x / d, at, alpha)), c);\r\n    if (size.x - q.x < d) c = over(ink(second.rgb, ramp((size.x - q.x) / d, at, alpha)), c);\r\n    return c * wash;\r\n}\r\n\r\n// round glows out of each corner, reaching 2.6 times as far, each a quarter in its r×r square\r\nfloat4 cornersStyle(float2 q)\r\n{\r\n    float4 at = float4(0, 0.22, 0.52, 1), alpha = float4(1, 0.72, 0.38, 0);\r\n    float r = depth * 2.6;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    float2 pts[4] = { float2(0, 0), float2(size.x, 0), float2(0, size.y), size };\r\n    [unroll] for (int i = 0; i < 4; i++)\r\n    {\r\n        float2 v = abs(q - pts[i]);\r\n        if (v.x < r && v.y < r)\r\n        {\r\n            float3 colour = (i == 0 || i == 3) ? first.rgb : second.rgb;\r\n            c = over(ink(colour, ramp(length(v) / r, at, alpha)), c);\r\n        }\r\n    }\r\n    return c * wash;\r\n}\r\n\r\n// a line of light down each side: a soft glow inward and the line itself, near white at its heart;\r\n// longer the stronger the beat, fading out towards both ends\r\nfloat4 sidesStyle(float2 q)\r\n{\r\n    float len = size.y * (0.5 + 0.48 * strength);\r\n    float deep = depth * 0.8;\r\n    float top = (size.y - len) * 0.5;\r\n    float v = (q.y - top) / len;\r\n    if (v < 0 || v > 1) return float4(0, 0, 0, 0);\r\n    float ends = v < 0.3 ? v / 0.3 : v > 0.7 ? (1 - v) / 0.3 : 1;\r\n    float lineW = 7 * scale;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    [unroll] for (int i = 0; i < 2; i++)\r\n    {\r\n        float x = i == 0 ? q.x : size.x - q.x;\r\n        if (x >= deep) continue;\r\n        float3 colour = i == 0 ? first.rgb : second.rgb;\r\n        float4 glow = ink(colour, ramp(x / deep, float4(0, 0.18, 0.5, 1), float4(0.9, 0.42, 0.14, 0)));\r\n        float4 side = glow;\r\n        if (x < lineW)\r\n        {\r\n            float t = x / lineW;\r\n            float3 heart = lerp(colour, float3(1, 1, 1), 0.45);\r\n            float4 l = t < 0.45 ? lerp(float4(heart, 1), float4(colour, 0.85), t / 0.45)\r\n                                : lerp(float4(colour, 0.85), float4(colour, 0), (t - 0.45) / 0.55);\r\n            side = over(ink(l.rgb, l.a), glow);\r\n        }\r\n        c = over(side * ends, c);\r\n    }\r\n    return c * wash;\r\n}\r\n\r\nfloat4 rim_f(Out i) : SV_Target\r\n{\r\n    float2 q = i.pos.xy;\r\n    if (style < 0.5) return rim(q - size * 0.5);\r\n    if (style < 1.5) return edgesStyle(q);\r\n    if (style < 2.5) return cornersStyle(q);\r\n    return sidesStyle(q);\r\n}", "rim_v", "vs_4_0");
		byte[] shaderBytecode2 = Compile("struct Out { float4 pos : SV_Position; };\r\n\r\nOut rim_v(uint id : SV_VertexID)\r\n{\r\n    float2 p = float2((id << 1) & 2, id & 2);\r\n    Out o;\r\n    o.pos = float4(p * float2(2, -2) + float2(-1, 1), 0, 1);\r\n    return o;\r\n}\r\n\r\ncbuffer U : register(b0)\r\n{\r\n    float2 size; float corner; float stroke;\r\n    float2 notch; float notchRound; float reach;\r\n    float power; float phase; float arc; float time;\r\n    float4 first; float4 second;\r\n    float style; float wash; float depth; float strength;\r\n    float scale; float join; float2 pad;\r\n};\r\n\r\nstatic const float TAU = 6.28318;\r\n\r\nfloat box(float2 p, float2 half_, float r)\r\n{\r\n    float2 q = abs(p) - half_ + r;\r\n    return length(max(q, float2(0, 0))) + min(max(q.x, q.y), 0.0) - r;\r\n}\r\n\r\nfloat softMin(float a, float b, float k)\r\n{\r\n    float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0);\r\n    return lerp(b, a, h) - k * h * (1 - h);\r\n}\r\n\r\n// Metal's fract: always 0…1, also for negative numbers\r\nfloat fract_(float x) { return x - floor(x); }\r\n\r\n// GlowRim.swift rim_f, unchanged but for the language\r\nfloat4 rim(float2 p)\r\n{\r\n    float screen = box(p, size * 0.5, corner);\r\n    float inside = -screen;\r\n    float2 edges = size * 0.5 - abs(p);\r\n    float k = max(reach, 1.0);\r\n    float soft = softMin(edges.x, edges.y, k);\r\n    if (notch.x > 0)\r\n    {\r\n        float r = notchRound;\r\n        float2 middle = float2(0, -size.y * 0.5 + (notch.y - r) * 0.5);\r\n        float n = box(p - middle, float2(notch.x * 0.5, (notch.y + r) * 0.5), r);\r\n        // the Mac's join is r × 1.3; it's the island's flare's here (GlowNotch)\r\n        float h = clamp(0.5 + 0.5 * (screen + n) / join, 0.0, 1.0);\r\n        inside = -(lerp(-n, screen, h) + join * h * (1 - h));\r\n        soft = softMin(soft, n, max(reach * 0.6, 1.0));\r\n    }\r\n    if (inside < -1) return float4(0, 0, 0, 0);\r\n\r\n    float W = size.x * 0.5, H = size.y * 0.5;\r\n    float fromLeft = p.x + W, fromRight = W - p.x, fromTop = p.y + H, fromBottom = H - p.y;\r\n    float nearest = min(min(fromLeft, fromRight), min(fromTop, fromBottom));\r\n    float along;\r\n    if (nearest == fromTop) along = fromLeft;\r\n    else if (nearest == fromRight) along = 2 * W + fromTop;\r\n    else if (nearest == fromBottom) along = 2 * W + 2 * H + fromRight;\r\n    else along = 4 * W + 2 * H + fromBottom;\r\n    along /= 4 * (W + H);\r\n\r\n    float taper = 1, blend;\r\n    if (arc < 1)\r\n    {\r\n        float x = fract_(along - phase);\r\n        float tip = 0.1;\r\n        taper = smoothstep(0.0, tip, x) * (1 - smoothstep(arc - tip, arc, x));\r\n        if (x > arc) taper = 0;\r\n        taper = pow(max(taper, 0.0), 0.7);\r\n        blend = smoothstep(0.15, 0.85, x / arc);\r\n    }\r\n    else\r\n    {\r\n        blend = smoothstep(0.3, 0.72, 0.5 + 0.5 * cos(atan2(p.y, p.x) + phase * TAU));\r\n    }\r\n    float3 colour = lerp(first.rgb, second.rgb, blend);\r\n\r\n    float T = time, turn = along * TAU;\r\n    float waves = 0.5 * sin(turn * 3.0 + T * 2.3) + 0.3 * sin(turn * 7.0 - T * 3.4 + 1.3) + 0.2 * sin(turn * 13.0 + T * 5.1 + 4.0);\r\n    float width = stroke * taper * (0.62 + 0.5 * waves);\r\n\r\n    float line_ = 1 - smoothstep(width - 0.9, width + 0.9, inside);\r\n    if (taper <= 0) line_ = 0;\r\n    float near_ = exp(-max(soft - width, 0.0) / (reach * 0.22));\r\n    float far_ = exp(-max(soft - width, 0.0) / reach);\r\n    float a = saturate(line_ * 0.96 + (near_ * 0.5 + far_ * 0.2) * saturate(taper * 1.4)) * power;\r\n    float3 rgb = lerp(colour, float3(1, 1, 1), line_ * 0.2);\r\n    return float4(rgb * a, a);\r\n}\r\n\r\n// a CAGradientLayer's alpha along its axis: four stops (location, alpha), clamped at both ends\r\nfloat ramp(float t, float4 at, float4 alpha)\r\n{\r\n    t = saturate(t);\r\n    if (t <= at.y) return lerp(alpha.x, alpha.y, (t - at.x) / (at.y - at.x));\r\n    if (t <= at.z) return lerp(alpha.y, alpha.z, (t - at.y) / (at.z - at.y));\r\n    return lerp(alpha.z, alpha.w, (t - at.z) / (at.w - at.z));\r\n}\r\n\r\nfloat4 over(float4 top, float4 under) { return top + under * (1 - top.a); }\r\nfloat4 ink(float3 c, float a) { return float4(c * a, a); }\r\n\r\n// EdgeGlow's bands, top-left origin, `d` = how far the light reaches in (pixels)\r\nfloat4 edgesStyle(float2 q)\r\n{\r\n    float4 at = float4(0, 0.18, 0.45, 1), alpha = float4(1, 0.55, 0.2, 0);\r\n    float d = depth;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    // top and bottom in the first colour, the sides in the second; drawn top, bottom, left, right\r\n    if (q.y < d) c = over(ink(first.rgb, ramp(q.y / d, at, alpha)), c);\r\n    if (size.y - q.y < d) c = over(ink(first.rgb, ramp((size.y - q.y) / d, at, alpha)), c);\r\n    if (q.x < d) c = over(ink(second.rgb, ramp(q.x / d, at, alpha)), c);\r\n    if (size.x - q.x < d) c = over(ink(second.rgb, ramp((size.x - q.x) / d, at, alpha)), c);\r\n    return c * wash;\r\n}\r\n\r\n// round glows out of each corner, reaching 2.6 times as far, each a quarter in its r×r square\r\nfloat4 cornersStyle(float2 q)\r\n{\r\n    float4 at = float4(0, 0.22, 0.52, 1), alpha = float4(1, 0.72, 0.38, 0);\r\n    float r = depth * 2.6;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    float2 pts[4] = { float2(0, 0), float2(size.x, 0), float2(0, size.y), size };\r\n    [unroll] for (int i = 0; i < 4; i++)\r\n    {\r\n        float2 v = abs(q - pts[i]);\r\n        if (v.x < r && v.y < r)\r\n        {\r\n            float3 colour = (i == 0 || i == 3) ? first.rgb : second.rgb;\r\n            c = over(ink(colour, ramp(length(v) / r, at, alpha)), c);\r\n        }\r\n    }\r\n    return c * wash;\r\n}\r\n\r\n// a line of light down each side: a soft glow inward and the line itself, near white at its heart;\r\n// longer the stronger the beat, fading out towards both ends\r\nfloat4 sidesStyle(float2 q)\r\n{\r\n    float len = size.y * (0.5 + 0.48 * strength);\r\n    float deep = depth * 0.8;\r\n    float top = (size.y - len) * 0.5;\r\n    float v = (q.y - top) / len;\r\n    if (v < 0 || v > 1) return float4(0, 0, 0, 0);\r\n    float ends = v < 0.3 ? v / 0.3 : v > 0.7 ? (1 - v) / 0.3 : 1;\r\n    float lineW = 7 * scale;\r\n    float4 c = float4(0, 0, 0, 0);\r\n    [unroll] for (int i = 0; i < 2; i++)\r\n    {\r\n        float x = i == 0 ? q.x : size.x - q.x;\r\n        if (x >= deep) continue;\r\n        float3 colour = i == 0 ? first.rgb : second.rgb;\r\n        float4 glow = ink(colour, ramp(x / deep, float4(0, 0.18, 0.5, 1), float4(0.9, 0.42, 0.14, 0)));\r\n        float4 side = glow;\r\n        if (x < lineW)\r\n        {\r\n            float t = x / lineW;\r\n            float3 heart = lerp(colour, float3(1, 1, 1), 0.45);\r\n            float4 l = t < 0.45 ? lerp(float4(heart, 1), float4(colour, 0.85), t / 0.45)\r\n                                : lerp(float4(colour, 0.85), float4(colour, 0), (t - 0.45) / 0.55);\r\n            side = over(ink(l.rgb, l.a), glow);\r\n        }\r\n        c = over(side * ends, c);\r\n    }\r\n    return c * wash;\r\n}\r\n\r\nfloat4 rim_f(Out i) : SV_Target\r\n{\r\n    float2 q = i.pos.xy;\r\n    if (style < 0.5) return rim(q - size * 0.5);\r\n    if (style < 1.5) return edgesStyle(q);\r\n    if (style < 2.5) return cornersStyle(q);\r\n    return sidesStyle(q);\r\n}", "rim_f", "ps_4_0");
		vs = device.CreateVertexShader(shaderBytecode);
		ps = device.CreatePixelShader(shaderBytecode2);
		constants = device.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<Uniforms>(), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
		BlendDescription blendStateDesc = default(BlendDescription);
		blendStateDesc.RenderTarget[0] = new RenderTargetBlendDescription
		{
			BlendEnable = false,
			RenderTargetWriteMask = ColorWriteEnable.All
		};
		blend = device.CreateBlendState(blendStateDesc);
	}

	public void Draw(ID3D11RenderTargetView target, int width, int height, GlowFrame f, double scale)
	{
		ID3D11DeviceContext immediateContext = device.ImmediateContext;
		GlowRimLook rim = f.Rim;
		float num = (float)scale;
		Marshal.StructureToPtr(new Uniforms
		{
			SizeX = width,
			SizeY = height,
			Corner = (float)rim.Corner * num,
			Stroke = (float)rim.Stroke * num,
			NotchX = (float)rim.NotchWidth * num,
			NotchY = (float)rim.NotchHeight * num,
			NotchRound = (float)rim.NotchRound * num,
			Reach = (float)rim.Reach * num,
			Power = (float)rim.Power,
			Phase = (float)rim.Phase,
			Arc = (float)rim.Arc,
			Time = (float)rim.Time,
			FirstR = (float)f.First.R,
			FirstG = (float)f.First.G,
			FirstB = (float)f.First.B,
			FirstA = 1f,
			SecondR = (float)f.Second.R,
			SecondG = (float)f.Second.G,
			SecondB = (float)f.Second.B,
			SecondA = 1f,
			Style = (float)f.Style,
			Wash = (float)f.Wash,
			Depth = (float)f.Reach * num,
			Strength = (float)f.Strength,
			Scale = num,
			Join = (float)Math.Max(rim.NotchJoin, 0.5) * num
		}, immediateContext.Map(constants, 0u, MapMode.WriteDiscard).DataPointer, fDeleteOld: false);
		immediateContext.Unmap(constants, 0u);
		immediateContext.OMSetRenderTargets(target);
		immediateContext.ClearRenderTargetView(target, new Color4(0f, 0f, 0f, 0f));
		immediateContext.OMSetBlendState(blend);
		immediateContext.RSSetViewport(0f, 0f, width, height);
		immediateContext.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
		immediateContext.IASetInputLayout(null);
		immediateContext.VSSetShader(vs);
		immediateContext.PSSetShader(ps);
		immediateContext.PSSetConstantBuffer(0u, constants);
		immediateContext.Draw(3u, 0u);
	}

	public byte[] Picture(int width, int height, GlowFrame f, double scale)
	{
		Texture2DDescription description = new Texture2DDescription
		{
			Width = (uint)width,
			Height = (uint)height,
			MipLevels = 1u,
			ArraySize = 1u,
			Format = Format.B8G8R8A8_UNorm,
			SampleDescription = new SampleDescription(1u, 0u),
			Usage = ResourceUsage.Default,
			BindFlags = BindFlags.RenderTarget
		};
		using ID3D11Texture2D iD3D11Texture2D = device.CreateTexture2D(in description);
		using ID3D11RenderTargetView target = device.CreateRenderTargetView(iD3D11Texture2D);
		Draw(target, width, height, f, scale);
		description.Usage = ResourceUsage.Staging;
		description.BindFlags = BindFlags.None;
		description.CPUAccessFlags = CpuAccessFlags.Read;
		using ID3D11Texture2D iD3D11Texture2D2 = device.CreateTexture2D(in description);
		ID3D11DeviceContext immediateContext = device.ImmediateContext;
		immediateContext.CopyResource(iD3D11Texture2D2, iD3D11Texture2D);
		MappedSubresource mappedSubresource = immediateContext.Map(iD3D11Texture2D2, 0u);
		try
		{
			byte[] array = new byte[width * height * 4];
			for (int i = 0; i < height; i++)
			{
				Marshal.Copy(mappedSubresource.DataPointer + (nint)(i * mappedSubresource.RowPitch), array, i * width * 4, width * 4);
			}
			return array;
		}
		finally
		{
			immediateContext.Unmap(iD3D11Texture2D2, 0u);
		}
	}

	public void Dispose()
	{
		blend.Dispose();
		constants.Dispose();
		ps.Dispose();
		vs.Dispose();
	}

	[SkipLocalsInit]
	private unsafe static int D3DCompile(nint src, nuint size, string? name, nint defines, nint include, string entry, string target, uint flags1, uint flags2, out nint code, out nint errors)
	{
		code = 0;
		errors = 0;
		byte* ptr = default(byte*);
		byte* ptr2 = default(byte*);
		byte* ptr3 = default(byte*);
		int num = 0;
		Utf8StringMarshaller.ManagedToUnmanagedIn managedToUnmanagedIn = default(Utf8StringMarshaller.ManagedToUnmanagedIn);
		Utf8StringMarshaller.ManagedToUnmanagedIn managedToUnmanagedIn2 = default(Utf8StringMarshaller.ManagedToUnmanagedIn);
		Utf8StringMarshaller.ManagedToUnmanagedIn managedToUnmanagedIn3 = default(Utf8StringMarshaller.ManagedToUnmanagedIn);
		try
		{
			string managed = target;
			Span<byte> buffer = stackalloc byte[Utf8StringMarshaller.ManagedToUnmanagedIn.BufferSize];
			managedToUnmanagedIn.FromManaged(managed, buffer);
			managed = entry;
			buffer = stackalloc byte[Utf8StringMarshaller.ManagedToUnmanagedIn.BufferSize];
			managedToUnmanagedIn2.FromManaged(managed, buffer);
			managed = name;
			buffer = stackalloc byte[Utf8StringMarshaller.ManagedToUnmanagedIn.BufferSize];
			managedToUnmanagedIn3.FromManaged(managed, buffer);
			fixed (nint* _errors_native = &errors)
			{
				fixed (nint* _code_native = &code)
				{
					ptr3 = managedToUnmanagedIn.ToUnmanaged();
					ptr2 = managedToUnmanagedIn2.ToUnmanaged();
					ptr = managedToUnmanagedIn3.ToUnmanaged();
					return __PInvoke(src, size, ptr, defines, include, ptr2, ptr3, flags1, flags2, _code_native, _errors_native);
				}
			}
		}
		finally
		{
			managedToUnmanagedIn.Free();
			managedToUnmanagedIn2.Free();
			managedToUnmanagedIn3.Free();
		}
		[DllImport("d3dcompiler_47.dll", EntryPoint = "D3DCompile", ExactSpelling = true)]
		static extern unsafe int __PInvoke(nint __src_native, nuint __size_native, byte* __name_native, nint __defines_native, nint __include_native, byte* __entry_native, byte* __target_native, uint __flags1_native, uint __flags2_native, nint* __code_native, nint* __errors_native);
	}

	private static byte[] Compile(string source, string entry, string target)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(source);
		GCHandle gCHandle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
		try
		{
			nint code;
			nint errors;
			int num = D3DCompile(gCHandle.AddrOfPinnedObject(), (nuint)bytes.Length, "glow.hlsl", 0, 0, entry, target, 2048u, 0u, out code, out errors);
			string text = null;
			if (errors != 0)
			{
				ID3DBlob iD3DBlob = (ID3DBlob)Marshal.GetObjectForIUnknown(errors);
				text = Marshal.PtrToStringAnsi(iD3DBlob.GetBufferPointer(), (int)iD3DBlob.GetBufferSize());
				Marshal.Release(errors);
			}
			if (num < 0 || code == 0)
			{
				throw new InvalidOperationException("the glow shader didn't compile: " + text);
			}
			ID3DBlob obj = (ID3DBlob)Marshal.GetObjectForIUnknown(code);
			byte[] array = new byte[(uint)obj.GetBufferSize()];
			Marshal.Copy(obj.GetBufferPointer(), array, 0, array.Length);
			Marshal.Release(code);
			return array;
		}
		finally
		{
			gCHandle.Free();
		}
	}
}
