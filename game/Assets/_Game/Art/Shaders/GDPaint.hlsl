// The painted light of every model (docs/design/06-art-style.md → Camera and light): four soft steps from the deep of the baked shade to the key, a brush grain, light edges, calm lightness.
// Every number is a global that Core.View's WorldLook sets from data/light.json → paint; none is written here.
#ifndef GD_PAINT_INCLUDED
#define GD_PAINT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// What a material is made of (WorldLook.FinishInto writes it into `kind`).
#define GD_PAINTED 0
#define GD_GLASS 1
#define GD_ROCK 2
#define GD_PLANET 3
#define GD_VEIN 4

TEXTURE2D(_GDBrush); SAMPLER(sampler_GDBrush);   // r broad patches, g strokes, b warm to cool drift, a fine grain; 8 units a tile, made once
float4 _GDKeyDir, _GDKey, _GDMid, _GDShadow, _GDDeep, _GDRimDir, _GDRim, _GDEdge, _GDSpec, _GDAir;   // colours are linear and hold their strength
float4 _GDGrain;   // brush, warm to cool, chips, lighter with height
float4 _GDLine;    // edge width in units, edge strength, calm, how much glass and glows keep of their brightness
float4 _GDGloss;   // paint, metal, how bright a metal's own colour is in its shine
float4 _GDDim;     // a room lit by its own lamps: shares of the ambient and of the key light (x, y)

struct GDPainting
{
    float3 albedo, emission;
    float metal;
    int kind;
    float3 positionWS, normalWS, viewWS;
    float3 pattern, face;   // the place and the normal on the model itself, so the brush turns with it
    float height;           // units above the model's own origin
    float shade;            // baked: 1 = open
    float3 marks;           // art/edges.py: 0 along a sharp edge, 1 at the corner opposite
    float2 screen;
};

float4 GDBrushAt(float3 p, float3 n)
{
    float3 a = abs(n);
    float2 q = a.y > 0.5 ? p.xz : a.x > a.z ? p.zy : p.xy;
    return SAMPLE_TEXTURE2D(_GDBrush, sampler_GDBrush, float2(0.966 * q.x - 0.259 * q.y, 0.259 * q.x + 0.966 * q.y) * 0.125);
}

// The size of a pixel at this place, in world units.
float GDPixel(float3 positionWS)
{
    float depth = unity_OrthoParams.w > 0.5 ? 1.0 : -TransformWorldToView(positionWS).z;
    return 2.0 * depth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
}

half3 GDPaint(GDPainting i)
{
    float3 n = i.normalWS, base = i.albedo;
    float calm = i.kind >= GD_PLANET ? 0.0 : _GDLine.z;
    bool stone = i.kind == GD_ROCK || i.kind == GD_PLANET;

    float4 brush = GDBrushAt(i.pattern, i.face);
    float stroke = stone ? brush.a : brush.g;
    float px = GDPixel(i.positionWS);
    float3 way = i.marks / max(sqrt(ddx(i.marks) * ddx(i.marks) + ddy(i.marks) * ddy(i.marks)), 1e-5);
    float edge = min(way.x, min(way.y, way.z)) * px;   // how far the nearest sharp edge is

    float light = max(dot(base, float3(0.2126, 0.7152, 0.0722)), 1e-4), quiet = lerp(sqrt(light), 0.4, calm);
    base *= min(quiet * quiet / light, 6.0);
    float3 albedo = base * (1.0 + (brush.r - 0.5) * _GDGrain.x * 1.5 + (stroke - 0.5) * _GDGrain.x);
    albedo *= lerp(float3(1.0 - _GDGrain.y * 0.7, 1.0, 1.0 + _GDGrain.y), float3(1.0 + _GDGrain.y, 1.0, 1.0 - _GDGrain.y), smoothstep(0.3, 0.7, brush.b));
    albedo *= 1.0 + _GDGrain.w * ((i.kind == GD_PLANET ? -0.6 : clamp(i.height * 0.45, -0.6, 1.0)) - 0.35);

    float width = max(_GDLine.x, px * 1.1);
    float high = (1.0 - smoothstep(width * 0.35, width, edge)) * (i.kind == GD_GLASS ? 0.0 : stone ? 0.4 : 1.0);
    if (i.kind == GD_PAINTED) albedo = lerp(albedo, float3(0.62, 0.54, 0.42), smoothstep(0.56, 0.68, brush.a) * (1.0 - smoothstep(0.0, width * 3.0, edge)) * _GDGrain.z * 0.85);
    albedo = lerp(albedo, albedo * 1.6 + _GDEdge.rgb * 0.11, high * _GDLine.y);

    float turned = pow(saturate(dot(n, _GDKeyDir.xyz) * 0.5 + 0.5), 1.7);
    float3 lit = lerp(_GDShadow.rgb, _GDMid.rgb, smoothstep(0.0, 0.34 + calm * 0.2, turned)) * _GDDim.x;
    lit = lerp(lit, _GDKey.rgb * _GDDim.y, smoothstep(0.3 - calm * 0.2, 0.9 + calm * 0.1, turned + (brush.r - 0.5) * 0.12));
    float open = lerp(smoothstep(0.12, 1.0, i.shade), 1.0, calm * 0.5);
    float3 color = albedo * lerp(_GDDeep.rgb * _GDDim.x, lit, open);

    float grazing = 1.0 - saturate(dot(n, i.viewWS));
    color += _GDRim.rgb * (smoothstep(0.2, 0.9, grazing + 0.2) * saturate(dot(n, _GDRimDir.xyz)) * open * (stone ? 0.25 : 0.7) * _GDDim.x);
    float shine = saturate(dot(n, normalize(_GDKeyDir.xyz + i.viewWS)));
    if (!stone) color += _GDSpec.rgb * (pow(shine, 28.0) * open * _GDDim.y) * (i.metal > 0.5 ? _GDGloss.y * saturate(i.albedo * _GDGloss.z) : _GDGloss.x);
    if (i.kind == GD_GLASS)
        color = (lerp(float3(0.004, 0.012, 0.034), float3(0.11, 0.5, 0.66), smoothstep(0.25, 0.9, saturate(n.z * 0.9 + n.x * 0.4 + 0.55 + (stroke - 0.5) * 0.2)))
            + 0.9 * smoothstep(0.9, 0.96, shine) * (1.0 - calm)) * lerp(_GDDim.x, 1.0, 0.3);
    if (i.kind == GD_PLANET) color += _GDAir.rgb * pow(grazing, 2.5);

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;   // the name LIGHT_LOOP_BEGIN reads
    inputData.positionWS = i.positionWS;
    inputData.normalizedScreenSpaceUV = i.screen;
    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())   // Forward+: the lamps of this pixel's cluster (none in flight)
        Light lamp = GetAdditionalLight(lightIndex, i.positionWS);
        color += albedo * lamp.color * (lamp.distanceAttenuation * (0.25 + 0.75 * saturate(dot(n, lamp.direction))) * 0.55);
    LIGHT_LOOP_END
#endif
    if (dot(i.emission, 1.0) > 0.0) color = i.emission * (i.kind == GD_VEIN ? 1.0 : _GDLine.w) + albedo * 0.3;
    return color;
}

#endif
