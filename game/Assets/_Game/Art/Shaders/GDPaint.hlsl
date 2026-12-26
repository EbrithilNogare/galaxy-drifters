// The painted light of everything solid (docs/design/06-art-style.md → Camera and light): four soft steps from the deep of the baked shade to the key, a brush grain, light edges, calm lightness.
// GD/Model calls GDPaint; the materials (Materials/GDCommon.hlsl) and the wreck call its parts: GDStrokeOf (the brush and the edge here), GDCoat (the colour as painted), GDLight (the light on it).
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
TEXTURE2D_ARRAY(_GDPictures); SAMPLER(sampler_GDPictures);   // tone and wear of whole families of materials (art/matpics.py); .5 leaves the colour as it is
float4 _GDPicture[8];   // each picture: tiles a unit, strength on the colour, strength on the shine, tiles a cell of the model's UVs (0: laid on by position)
float4 _GDFrame;        // the metal round a solar panel: its colour, how wide it is
float4 _GDKeyDir, _GDKey, _GDMid, _GDShadow, _GDDeep, _GDRimDir, _GDRim, _GDEdge, _GDSpec, _GDAir;   // colours are linear and hold their strength
float4 _GDGrain;   // brush, warm to cool, chips, lighter with height
float4 _GDLine;    // edge width in units, edge strength, calm, how much glass and glows keep of their brightness
float4 _GDGloss;   // paint, metal, how bright a metal's own colour is in its shine
float4 _GDDim;     // a room lit by its own lamps: shares of the ambient and of the key light (x, y)

#include "GDStage.hlsl"

struct GDPainting
{
    float3 albedo, emission;
    float3 gloss;           // the colour and strength of its shine (GDGloss)
    float sharp;            // how small the shine is: 28 for the models
    float calm;             // how far its lightness moves to a middle grey (GDCalm)
    float chips;            // paint chipped off along the edges: 0 none, 1 as data/light.json says
    int kind;
    int picture;            // the material picture it carries, 0 none
    float2 uv;              // solar cells: the place on its panel, counted in cells
    float4 sides;           // and how far the panel's four sides are
    float3 positionWS, normalWS, viewWS;
    float3 pattern, face;   // the place and the normal on the model itself, so the brush turns with it
    float height;           // units above the model's own origin
    float shade;            // baked: 1 = open
    float3 marks;           // art/edges.py: 0 along a sharp edge, 1 at the corner opposite
    float2 screen;
};

// What the brush does at this place.
struct GDStroke
{
    float4 brush;
    float stroke;   // the strokes of paint, or the grain of stone
    float tone;     // what the strokes, or the material picture in their place, add to the colour
    float wear;     // how much of the shine is left
    float width;    // of a light edge, in units, never under a pixel
    float edge;     // units to the nearest sharp edge
};

bool GDStone(int kind) { return kind == GD_ROCK || kind == GD_PLANET; }

// The calm and the shine of a model's material of this kind.
float GDCalm(int kind) { return kind >= GD_PLANET ? 0.0 : _GDLine.z; }
float3 GDGloss(float3 albedo, float metal, int kind) { return GDStone(kind) ? 0.0 : metal > 0.5 ? _GDGloss.y * saturate(albedo * _GDGloss.z) : _GDGloss.x; }

float4 GDBrushAt(float3 p, float3 n)
{
    float3 a = abs(n);
    float2 q = a.y > 0.5 ? p.xz : a.x > a.z ? p.zy : p.xy;
    return SAMPLE_TEXTURE2D(_GDBrush, sampler_GDBrush, float2(0.966 * q.x - 0.259 * q.y, 0.259 * q.x + 0.966 * q.y) * 0.125);
}

// The material picture, upright on the model: up the picture runs toward the nose, on a wall across the ship up the wall (art/kit.py _picture does the same).
// Solar cells lie where the model says (art/edges.py), along the edges of each panel.
float GDPictureAt(float3 p, float3 n, float2 uv, int picture)
{
    float3 a = abs(n);
    float2 q = a.y > 0.5 ? -p.xz : a.x > a.z ? float2(p.y, -p.z) : float2(-p.x, p.y);
    float4 how = _GDPicture[picture - 1];
    return SAMPLE_TEXTURE2D_ARRAY(_GDPictures, sampler_GDPictures, how.w > 0.0 ? uv * how.w : q * how.x, picture - 1).r - 0.5;
}

// The size of a pixel at this place, in world units.
float GDPixel(float3 positionWS)
{
    float depth = unity_OrthoParams.w > 0.5 ? 1.0 : -TransformWorldToView(positionWS).z;
    return 2.0 * depth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
}

GDStroke GDStrokeOf(GDPainting i)
{
    GDStroke t;
    t.brush = GDBrushAt(i.pattern, i.face);
    t.stroke = GDStone(i.kind) ? t.brush.a : t.brush.g;
    t.tone = (t.stroke - 0.5) * _GDGrain.x;
    t.wear = 1.0;
    UNITY_BRANCH if (i.picture > 0)
    {
        float tone = GDPictureAt(i.pattern, i.face, i.uv, i.picture);
        t.tone = tone * _GDPicture[i.picture - 1].y;
        t.wear = max(0.0, 1.0 + tone * _GDPicture[i.picture - 1].z);
    }
    float px = GDPixel(i.positionWS);
    float3 way = i.marks / max(sqrt(ddx(i.marks) * ddx(i.marks) + ddy(i.marks) * ddy(i.marks)), 1e-5);
    t.edge = min(way.x, min(way.y, way.z)) * px;
    t.width = max(_GDLine.x, px * 1.1);
    return t;
}

// The colour as painted: calm, brushed, lighter with height and along its edges.
float3 GDCoat(GDPainting i, GDStroke t)
{
    float3 base = i.albedo;
    float4 brush = t.brush;
    float light = max(dot(base, float3(0.2126, 0.7152, 0.0722)), 1e-4), quiet = lerp(sqrt(light), 0.4, i.calm);
    base *= min(quiet * quiet / light, 6.0);
    float3 albedo = base * (1.0 + (brush.r - 0.5) * _GDGrain.x * 1.5 + t.tone);
    albedo *= lerp(float3(1.0 - _GDGrain.y * 0.7, 1.0, 1.0 + _GDGrain.y), float3(1.0 + _GDGrain.y, 1.0, 1.0 - _GDGrain.y), smoothstep(0.3, 0.7, brush.b));
    albedo *= 1.0 + _GDGrain.w * ((i.kind == GD_PLANET ? -0.6 : clamp(i.height * 0.45, -0.6, 1.0)) - 0.35);

    float high = (1.0 - smoothstep(t.width * 0.35, t.width, t.edge)) * (i.kind == GD_GLASS ? 0.0 : GDStone(i.kind) ? 0.4 : 1.0);
    if (i.chips > 0.0) albedo = lerp(albedo, float3(0.62, 0.54, 0.42), smoothstep(0.56, 0.68, brush.a) * (1.0 - smoothstep(0.0, t.width * 3.0, t.edge)) * _GDGrain.z * i.chips * 0.85);
    return lerp(albedo, albedo * 1.6 + _GDEdge.rgb * 0.11, high * _GDLine.y);
}

float GDOpen(GDPainting i) { return lerp(smoothstep(0.12, 1.0, i.shade), 1.0, i.calm * 0.5); }

// The painted light on that colour, and the lamps.
half3 GDLight(GDPainting i, GDStroke t, float3 albedo)
{
    float3 n = i.normalWS;
    float calm = i.calm;
    bool stone = GDStone(i.kind);
    float turned = pow(saturate(dot(n, _GDKeyDir.xyz) * 0.5 + 0.5), 1.7);
    bool stage = _GDStage.x > 0.0, polished = GDStageIsFloor(i.positionWS, n);
    float2 pixel = i.screen * _ScreenParams.xy;
    float lamplit = 1.0;
    UNITY_BRANCH if (stage) lamplit = GDStageLit(i.positionWS, n, pixel);
    turned *= lamplit;
    if (polished) albedo *= _GDStageFloor.z;
    float3 added = 0.0;   // the room's tubes and lit seams
    UNITY_BRANCH if (stage && i.kind != GD_GLASS)
    {
        float3 place = GDStagePlace(i.positionWS), way = GDStageWay(n);
        if (_GDStageBack.w > 0.0) added = GDStageSeams(place, way, GDPixel(i.positionWS), albedo);
        if (_GDStageRight.w > 0.0)
        {
            float dark = lerp(0.45, 1.0, lamplit);
            added += GDStageTubes(place, way, GDStageWay(i.viewWS), albedo * dark, (polished ? 0.5 * dark : 0.18 + i.gloss * 2.1) * _GDTubeColour.w, polished ? 9000.0 : 160.0);
        }
    }
    float3 lit = lerp(_GDShadow.rgb, _GDMid.rgb, smoothstep(0.0, 0.34 + calm * 0.2, turned)) * _GDDim.x;
    lit = lerp(lit, _GDKey.rgb * _GDDim.y, smoothstep(0.3 - calm * 0.2, 0.9 + calm * 0.1, turned + (t.brush.r - 0.5) * 0.12));
    float open = GDOpen(i);
    float3 color = albedo * lerp(_GDDeep.rgb * _GDDim.x, lit, open);

    float grazing = 1.0 - saturate(dot(n, i.viewWS));
    color += _GDRim.rgb * ((polished ? 0.0 : stage ? smoothstep(0.45, 1.0, grazing) : smoothstep(0.2, 0.9, grazing + 0.2)) * saturate(dot(n, _GDRimDir.xyz)) * open * (stone ? 0.25 : 0.7) * _GDDim.x);
    float shine = saturate(dot(n, normalize(_GDKeyDir.xyz + i.viewWS)));
    color += _GDSpec.rgb * (pow(shine, i.sharp) * open * _GDDim.y * t.wear * lamplit) * i.gloss;
    if (i.kind == GD_GLASS)
        color = (lerp(float3(0.004, 0.012, 0.034), float3(0.11, 0.5, 0.66), smoothstep(0.25, 0.9, saturate(n.z * 0.9 + n.x * 0.4 + 0.55 + (t.stroke - 0.5) * 0.2)))
            + 0.9 * smoothstep(0.9, 0.96, shine) * (1.0 - calm)) * lerp(_GDDim.x, 1.0, 0.3);
    if (i.kind == GD_PLANET) color += _GDAir.rgb * pow(grazing, 2.5);

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;   // the name LIGHT_LOOP_BEGIN reads
    inputData.positionWS = i.positionWS;
    inputData.normalizedScreenSpaceUV = i.screen;
    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())   // Forward+: the lamps of this pixel's cluster (none in flight)
        Light lamp = GetAdditionalLight(lightIndex, i.positionWS);
        color += albedo * lamp.color * (lamp.distanceAttenuation * (0.25 + 0.75 * saturate(dot(n, lamp.direction))) * (stage ? 0.55 * _GDStage.y : 0.55));
    LIGHT_LOOP_END
#endif
    color += added * lerp(0.5, 1.0, open);
    UNITY_BRANCH if (polished && _GDStageFloor.x > 0.0) color = GDStageMirror(color, grazing, t.brush.r, i.screen, pixel);
    if (dot(i.emission, 1.0) > 0.0) color = i.emission * (i.kind == GD_VEIN ? 1.0 : _GDLine.w) + albedo * 0.3;
    return color;
}

half3 GDPaint(GDPainting i)
{
    bool panel = i.picture > 0 && _GDPicture[max(i.picture, 1) - 1].w > 0.0;
    if (panel) i.chips = 0.0;
    GDStroke t = GDStrokeOf(i);
    if (panel) t.edge = 1000.0;   // no light edge: the frame is there
    float3 coat = GDCoat(i, t);
    UNITY_BRANCH if (panel)
    {
        float side = min(min(i.sides.x, i.sides.y), min(i.sides.z, i.sides.w)), px = GDPixel(i.positionWS), wide = max(_GDFrame.w, px * 1.1);
        float seen = saturate(1.5 * _GDFrame.w / px);   // thinner than a pixel: fainter, not wider
        float frame = (1.0 - smoothstep(wide, wide + px, side)) * seen;
        coat *= lerp(1.0, lerp(0.55, 1.0, smoothstep(wide, wide * 1.5 + px, side)), seen);   // the cells lie a little deeper than the frame
        coat = lerp(coat, _GDFrame.rgb * (1.0 + (t.brush.r - 0.5) * _GDGrain.x), frame);
        i.gloss = lerp(i.gloss, _GDGloss.y * saturate(_GDFrame.rgb * _GDGloss.z), frame);
        t.wear = lerp(t.wear, 1.0, frame);
    }
    return GDLight(i, t, coat);
}

#endif
