// The shared part of the material shaders "GD/Mat/*" (docs/design/06-art-style.md → Materials): input, surface, procedural patterns, bump, and the light of GD/Model.
// Written for WebGL 2, Android (GLES 3 / Vulkan), iOS (Metal) and Windows (D3D11) alike, so every shader of the family follows these rules:
//  - No texture, no sampler: every pattern is arithmetic. Nothing to compress, nothing a browser or a driver can sample differently.
//  - Pattern coordinates are `float` (never `half`): half is 16 bit on phones, and noise on large coordinates breaks there. Only the final light colour is half, as in GD/Model.
//  - No sin() of a large number (phone GPUs lose precision): hashes use frac and multiplications only (Dave Hoskins' "hash without sine"). The only sin/cos are of time or of small angles.
//  - Branches only on material properties (the same for the whole draw). Loops have fixed counts and are unrolled. No discard, no dynamic indexing, no arrays.
//  - Derivatives (ddx/ddy) are used for bump and for fading out detail that is finer than a pixel; they are always taken in plain code, never inside a branch that depends on the pixel.
//  - Fine detail fades out by its size on screen (GDDetail): no shimmering when a model turns or the screen is small.
//  - Patterns sit in "pattern space": the object's own position times its scale, so a pattern turns with the object and is the same size in the world on every object.
// The light is GD/Model's (key light, the ambient probe, the studio sky on what reflects, the lamps through Forward+), so a material looks the same under the game's light data/light.json.
#ifndef GD_COMMON_INCLUDED
#define GD_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct GDInput
{
    float3 pat;      // pattern space: object position times the object's scale (units of the world, turning with the object)
    float3 nrm;      // the object-space unit normal: a flat face keeps one, so it names the face
    float3 posWS;
    float3 nrmWS;    // facing the camera (a back face is turned round)
    float3 viewWS;   // from the surface to the eye
    float  shade;    // baked occlusion of the mesh (vertex colour r; 1 = open, white when the mesh has none)
    float  fw;       // how far the pattern moves from one pixel to the next: the size of a pixel in pattern units
    float2 screen;   // normalised screen position, for the reflection probe lookup
};

struct GDSurface
{
    float3 albedo;
    float  metallic;
    float  smoothness;
    float3 emission;   // after the light, never dimmed
    float3 normalWS;
    float  alpha;
    float  mirror;     // how much of the studio sky shows (-1: by metal, as GD/Model: only metal mirrors)
    float3 rim;        // light added at the silhouette (cloth, glass)
};

GDSurface GDNew(GDInput i)
{
    GDSurface s;
    s.albedo = 0.5; s.metallic = 0; s.smoothness = 0.4; s.emission = 0;
    s.normalWS = i.nrmWS; s.alpha = 1; s.mirror = -1; s.rim = 0;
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
    return normalize(abs(det) * i.nrmWS - grad);
}

// ---- light: GD/Model's, with the mirror strength free ----
half3 GDLit(GDSurface s, GDInput i)
{
    float3 normal = s.normalWS;
    InputData inputData = (InputData)0;   // the name LIGHT_LOOP_BEGIN reads
    inputData.positionWS = i.posWS;
    inputData.normalWS = normal;
    inputData.viewDirectionWS = i.viewWS;
    inputData.shadowCoord = float4(0, 0, 0, 0);
    inputData.normalizedScreenSpaceUV = i.screen;
    inputData.bakedGI = SampleSHPixel(half3(0, 0, 0), normal);
    inputData.shadowMask = half4(1, 1, 1, 1);

    BRDFData brdf = InitializeBRDFData(s.albedo, s.metallic, half3(0, 0, 0), s.smoothness, 1.0h, false, false);
    half3 color = LightingPhysicallyBased(brdf, GetMainLight(), normal, inputData.viewDirectionWS, true, false);
    float mirror = s.mirror >= 0.0 ? s.mirror : step(0.5, s.metallic);
    if (mirror > 0.001)
    {
        half3 mirrored = GlossyEnvironmentReflection(reflect(-inputData.viewDirectionWS, normal), i.posWS, brdf.perceptualRoughness, 1.0h, inputData.normalizedScreenSpaceUV, true);
        color += EnvironmentBRDF(brdf, inputData.bakedGI, mirrored * mirror, Pow4(1.0 - saturate(dot(normal, inputData.viewDirectionWS))));
    }
    else color += inputData.bakedGI * brdf.diffuse;
#if defined(_ADDITIONAL_LIGHTS)
    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())   // Forward+: the lamps of this pixel's cluster
        color += LightingPhysicallyBased(brdf, GetAdditionalLight(lightIndex, i.posWS), normal, inputData.viewDirectionWS, true, false);
    LIGHT_LOOP_END
#endif
    float ndv = saturate(dot(normal, i.viewWS));
    return color + s.rim * pow(1.0 - ndv, 3.0) + s.emission;
}

#endif
