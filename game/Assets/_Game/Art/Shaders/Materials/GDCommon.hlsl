// The shared part of the material shaders "GD/Mat/*" (docs/design/06-art-style.md → Materials): input, surface, procedural patterns, bump, and the painted light of GDPaint.hlsl.
// Written for WebGL 2, Android (GLES 3 / Vulkan), iOS (Metal) and Windows (D3D11) alike, so every shader of the family follows these rules:
//  - No texture of its own: every pattern is arithmetic. The one picture is the brush that GDPaint.hlsl shares with every model.
//  - Pattern coordinates are `float` (never `half`): half is 16 bit on phones, and noise on large coordinates breaks there. Only the final light colour is half, as in GD/Model.
//  - No sin() of a large number (phone GPUs lose precision): hashes use frac and multiplications only (Dave Hoskins' "hash without sine"). The only sin/cos are of time or of small angles.
//  - Branches only on material properties (the same for the whole draw). Loops have fixed counts and are unrolled. No discard, no dynamic indexing, no arrays.
//  - Derivatives (ddx/ddy) are used for bump and for fading out detail that is finer than a pixel; they are always taken in plain code, never inside a branch that depends on the pixel.
//  - Fine detail fades out by its size on screen (GDDetail): no shimmering when a model turns or the screen is small.
//  - Patterns sit in "pattern space": the object's own position times its scale, so a pattern turns with the object and is the same size in the world on every object.
// The light is GD/Model's (its steps, brush, light edges, calm, star tint and lamps), so a material sits beside the models; its own are the size of its shine and what its polish mirrors.
#ifndef GD_COMMON_INCLUDED
#define GD_COMMON_INCLUDED

#include "Assets/_Game/Art/Shaders/GDPaint.hlsl"

struct GDInput
{
    float3 pat;      // pattern space: object position times the object's scale (units of the world, turning with the object)
    float3 nrm;      // the object-space unit normal: a flat face keeps one, so it names the face
    float3 posWS;
    float3 nrmWS;    // facing the camera (a back face is turned round)
    float3 viewWS;   // from the surface to the eye
    float  shade;    // baked occlusion of the mesh (vertex colour r; 1 = open, white when the mesh has none)
    float  fw;       // how far the pattern moves from one pixel to the next: the size of a pixel in pattern units
    float3 marks;    // the edge marks of the mesh (GDPaint.hlsl)
    float  height;   // units above the object's own origin
    float2 screen;   // normalised screen position, for the lamps' clusters
};

struct GDSurface
{
    float3 albedo;
    float  metallic;
    float  smoothness;
    float3 emission;   // after the light, never dimmed by the shade
    float3 normalWS;
    float  alpha;
    float  mirror;     // how much its polish shows of the light round it (-1: by metal and smoothness)
    float3 rim;        // light added at the silhouette (cloth, glass)
    float  calm;       // share of the models' calm (0: a black thing stays black)
    float  chips;      // paint that chips along the edges, as on the models
    float  body;       // 0: energy, no surface for the light to fall on
    int    kind;       // GD_PAINTED, or GD_ROCK: grain instead of strokes, fainter edges and rim
};

GDSurface GDNew(GDInput i)
{
    GDSurface s;
    s.albedo = 0.5; s.metallic = 0; s.smoothness = 0.4; s.emission = 0;
    s.normalWS = i.nrmWS; s.alpha = 1; s.mirror = -1; s.rim = 0;
    s.calm = 1; s.chips = 0; s.body = 1; s.kind = GD_PAINTED;
    return s;
}

// ---- patterns ----
float GDHash(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float GDHash2(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float GDNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(GDHash(i), GDHash(i + float3(1, 0, 0)), f.x), lerp(GDHash(i + float3(0, 1, 0)), GDHash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(GDHash(i + float3(0, 0, 1)), GDHash(i + float3(1, 0, 1)), f.x), lerp(GDHash(i + float3(0, 1, 1)), GDHash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}

float GDNoise2(float2 x)
{
    float2 i = floor(x);
    float2 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(GDHash2(i), GDHash2(i + float2(1, 0)), f.x), lerp(GDHash2(i + float2(0, 1)), GDHash2(i + float2(1, 1)), f.x), f.y);
}

// Three octaves of value noise, 0..1 around 0.5. Cheap enough for a phone; the finer octave is left out of the callers that fade by GDDetail.
float GDFbm(float3 p)
{
    float sum = 0.0, amp = 0.5;
    [unroll] for (int k = 0; k < 3; k++) { sum += amp * GDNoise(p); p = p * 2.03 + 17.1; amp *= 0.5; }
    return sum / 0.875;
}

float3 GDPalette(float t) { return 0.5 + 0.5 * cos(6.28318 * (t + float3(0.0, 0.33, 0.67))); }

// The two pattern coordinates on the plane a surface faces most (on a flat face the same for the whole face), and which plane it is.
float2 GDPlane(float3 p, float3 n)
{
    float3 a = abs(n);
    return (a.x >= a.y && a.x >= a.z) ? p.zy : (a.y >= a.z ? p.xz : p.xy);
}

float GDAxis(float3 n)
{
    float3 a = abs(n);
    return (a.x >= a.y && a.x >= a.z) ? 1.0 : (a.y >= a.z ? 2.0 : 3.0);
}

// 1 when a pattern of `freq` cycles per unit is bigger than a pixel, 0 when it is finer than about two: multiply the fine detail by it.
float GDDetail(GDInput i, float freq) { return 1.0 - smoothstep(0.25, 0.7, i.fw * freq); }

// Bump without tangents (Mikkelsen): the normal tilted by how a height (in pattern units) changes over the screen. Needs the derivatives, so call it in plain code.
float3 GDBump(GDInput i, float height)
{
    float3 dpdx = ddx(i.posWS), dpdy = ddy(i.posWS);
    float dhdx = ddx(height), dhdy = ddy(height);
    float3 r1 = cross(dpdy, i.nrmWS), r2 = cross(i.nrmWS, dpdx);
    float det = dot(dpdx, r1);
    float3 grad = sign(det) * (dhdx * r1 + dhdy * r2);
    return normalize(abs(det) * i.nrmWS - grad * 0.6);   // the painted light comes from one side: it shows a relief more than a sky would
}

// ---- light: the painted light of GDPaint.hlsl, and the shine and the mirror of the surface ----

// What polish shows: the painted light itself, seen along the reflection in the same soft steps (there is no picture of a sky).
float3 GDMirrored(float3 way, float smoothness, float patch)
{
    float k = dot(way, _GDKeyDir.xyz) * 0.5 + 0.5 + (patch - 0.5) * 0.12, soft = lerp(0.32, 0.05, smoothness);
    float3 c = lerp(_GDDeep.rgb, _GDMid.rgb, smoothstep(0.42 - soft, 0.42 + soft, k)) * _GDDim.x;
    return lerp(c, _GDKey.rgb * _GDDim.y, smoothstep(0.78 - soft, 0.78 + soft, k));
}

GDPainting GDPaintingOf(GDSurface s, GDInput i)
{
    GDPainting p;
    float metal = smoothstep(0.3, 0.7, s.metallic);
    p.albedo = s.albedo;
    p.emission = 0.0;
    p.gloss = lerp(_GDGloss.x, _GDGloss.y * saturate(s.albedo * _GDGloss.z), metal) * (smoothstep(0.05, 0.5, s.smoothness) + 3.0 * smoothstep(0.6, 1.0, s.smoothness));
    p.sharp = exp2(2.5 + 4.5 * s.smoothness);   // 28 at the smoothness of the models' paint
    p.calm = _GDLine.z * s.calm;
    p.chips = s.chips;
    p.kind = s.kind;
    p.picture = 0;
    p.uv = 0.0;
    p.sides = 0.0;
    p.positionWS = i.posWS; p.normalWS = s.normalWS; p.viewWS = i.viewWS;
    p.pattern = i.pat; p.face = i.nrm;
    p.height = i.height; p.shade = i.shade; p.marks = i.marks; p.screen = i.screen;
    return p;
}

half3 GDLit(GDSurface s, GDInput i)
{
    GDPainting p = GDPaintingOf(s, i);
    GDStroke t = GDStrokeOf(p);
    float metal = smoothstep(0.3, 0.7, s.metallic), away = 1.0 - saturate(dot(s.normalWS, i.viewWS));
    float3 coat = GDCoat(p, t) * (1.0 - 0.2 * metal);   // polish holds less light than paint of its colour
    float3 color = GDLight(p, t, coat);
    float mirror = s.mirror >= 0.0 ? s.mirror : metal * smoothstep(0.4, 0.9, s.smoothness);
    float3 mirrored = GDMirrored(reflect(-i.viewWS, s.normalWS), s.smoothness, t.brush.r) * GDOpen(p);
    color = lerp(color, mirrored * coat, mirror * metal * 0.8) + mirrored * (mirror * (1.0 - metal) * (0.04 + 0.2 * away * away * away));
    float3 glow = s.emission * (1.0 + (t.brush.r - 0.5) * _GDGrain.x);
    color *= s.body * (1.0 - 0.7 * saturate(max(glow.r, max(glow.g, glow.b))));   // where it glows the surface steps back, as on a model
    return color + s.rim * (away * away * away) + glow;
}

#endif
