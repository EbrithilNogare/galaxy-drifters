// The Showroom of the menus' 3D pictures (Core.View Showroom, data/light.json → paint.stage; docs/design/06-art-style.md → Camera and light): one big lamp that throws soft shadows and a round pool of light, and a floor that
// mirrors the room. Only while such a picture is drawn is _GDStage.x above 0; in flight everything here is one test of a number.
#ifndef GD_STAGE_INCLUDED
#define GD_STAGE_INCLUDED

TEXTURE2D_FLOAT(_GDStageMap); SAMPLER(sampler_GDStageMap);   // how far the lamp sees, its own depth picture
TEXTURE2D(_GDStageMirror); SAMPLER(sampler_GDStageMirror);   // the room seen from under the floor
float4x4 _GDStageLamp;   // world to the lamp's picture: x, y and depth, 0 to 1
float4 _GDStage;         // on, how much of the room's own lamps is left, the floor's height, how far from it a face still is the floor
float4 _GDStageShade;    // the shadow's blur in the lamp's picture, its bias in depth, how bright shadow stays, how far a place is lifted off its own face, in units of .05
float4 _GDStagePool;     // the pool's middle in the lamp's picture, its size there, how soft its rim is
float4 _GDStageFloor;    // how strongly it mirrors, how blurred, the floor's own tone, how bright it is outside the pool

float2 GDStageDisc(int i, int n, float turn)
{
    float a = i * 2.39996 + turn, r = sqrt((i + 0.5) / n);
    return float2(cos(a), sin(a)) * r;
}

float GDStageTurn(float2 pixel) { return frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715)))) * 6.2831853; }

float GDStageBlocked(float2 uv, float depth)
{
    float seen = SAMPLE_TEXTURE2D_LOD(_GDStageMap, sampler_GDStageMap, uv, 0).r;
#if UNITY_REVERSED_Z
    seen = 1.0 - seen;
#endif
    return step(seen, depth);
}

// How much of the big lamp reaches this place: 1 all of it.
float GDStageLit(float3 positionWS, float3 n, float2 pixel)
{
    float3 at = mul(_GDStageLamp, float4(positionWS + n * (dot(n, _GDKeyDir.xyz) < 0.0 ? -0.05 : 0.05) * _GDStageShade.w, 1.0)).xyz;
    float turn = GDStageTurn(pixel), blocked = 0.0;
    float facing = max(abs(dot(n, _GDKeyDir.xyz)), 0.2), slope = sqrt(1.0 - facing * facing) / facing;   // the blur reaches over the slanted face itself: that much it may be nearer to the lamp
    [unroll] for (int i = 0; i < 12; i++)
    {
        float2 to = GDStageDisc(i, 12, turn) * _GDStageShade.x;
        blocked += GDStageBlocked(at.xy + to, at.z - _GDStageShade.y - length(to) * slope);
    }
    float2 off = (at.xy - _GDStagePool.xy) / _GDStagePool.z;
    float pool = lerp(_GDStageFloor.w, 1.0, 1.0 - smoothstep(1.0 - _GDStagePool.w, 1.0, length(off)));
    return lerp(_GDStageShade.z, 1.0, 1.0 - blocked / 12.0) * pool;
}

bool GDStageIsFloor(float3 positionWS, float3 n) { return _GDStage.x > 0.0 && n.y > 0.9 && abs(positionWS.y - _GDStage.z) < _GDStage.w; }

// The room in the polished floor, more the flatter it is looked at; where it is worn (patch) it is duller.
float3 GDStageMirror(float3 color, float grazing, float patch, float2 screen, float2 pixel)
{
    float turn = GDStageTurn(pixel), worn = smoothstep(0.35, 0.75, patch);
    float3 seen = 0.0;
    [unroll] for (int i = 0; i < 12; i++) seen += min(SAMPLE_TEXTURE2D_LOD(_GDStageMirror, sampler_GDStageMirror, screen + GDStageDisc(i, 12, turn) * (_GDStageFloor.y * lerp(0.3, 1.0, worn)) * float2(0.6, 1.7), 0).rgb, 4.0);
    float share = (0.22 + 0.78 * grazing * grazing * grazing) * _GDStageFloor.x * lerp(1.0, 0.6, worn);
    return color * (1.0 - share * 0.5) + seen / 12.0 * share;
}

#endif
