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
float4 _GDStageAt;       // the room's origin on its floor; 1 / the room's width
float4 _GDStageRight, _GDStageBack;   // the room's axes; how many tubes hang in it; how many wall seams its width holds (0: none of them)
float4 _GDTube;          // the tubes, in shares of the room's width: height, front end, back end, how far their soft light reaches
float4 _GDTubeAcross, _GDTubeColour;   // where each tube hangs; their colour, and their streak's strength against the soft light
float4 _GDSeam;          // the seams, in steps from one to the next: the side walls, the back wall, the walls' height; how bright the walls stay
float4 _GDSeamColour[3]; // of the room's left, middle and right third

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

float3 GDStageWay(float3 way) { return float3(dot(way, _GDStageRight.xyz), way.y, dot(way, _GDStageBack.xyz)); }
float3 GDStagePlace(float3 positionWS) { return GDStageWay(positionWS - _GDStageAt.xyz) * _GDStageAt.w; }   // from the room's origin, in shares of its width: right, up, back

// The long tubes under the ceiling: soft light on what is painted, a streak in what shines.
float3 GDStageTubes(float3 p, float3 n, float3 v, float3 albedo, float3 gloss, float sharp)
{
    float3 r = reflect(-v, n), sum = 0.0;
    float len = _GDTube.z - _GDTube.y;
    [unroll] for (int k = 0; k < 4; k++)
    {
        float3 to = float3(_GDTubeAcross[k], _GDTube.x, _GDTube.y) - p;   // toward its front end; it runs straight back from there
        float3 near = to + float3(0.0, 0.0, clamp(-to.z, 0.0, len));
        float d = max(length(near), 1e-4);
        float soft = saturate(dot(n, near / d) * 0.85 + 0.15) * _GDTube.w * _GDTube.w / (_GDTube.w * _GDTube.w + d * d);
        float3 seen = to + float3(0.0, 0.0, clamp((dot(r, to) * r.z - to.z) / max(1.0 - r.z * r.z, 1e-4), 0.0, len));   // the point of the tube the mirrored view passes closest to
        sum += (albedo * soft + gloss * pow(saturate(dot(normalize(seen), r)), sharp)) * step(k + 0.5, _GDStageRight.w);
    }
    return sum * _GDTubeColour.rgb;
}

// The lit seams of the walls: the light each third of the room gets from its own. The walls and the floor themselves (albedo) grow darker, so the lines stand out.
float3 GDStageSeams(float3 place, float3 n, float pixel, inout float3 albedo)
{
    float3 p = place * _GDStageBack.w, glow = _GDSeamColour[p.x < -2.0 ? 0 : p.x < 2.0 ? 1 : 2].rgb;
    if (abs(p.y) > 0.03 && p.z < _GDSeam.y - 0.13 && abs(p.x) < _GDSeam.x - 0.13)   // what stands in the room takes the glow on its lower and back faces
        return glow * albedo * ((0.55 * saturate(0.35 - n.y) + 0.45 * saturate(n.z)) * exp(-0.86 * p.y));
    albedo *= _GDSeam.w;
    if (abs(n.y) > 0.6) return glow * (exp(-3.1 * min(abs(p.z - _GDSeam.y), abs(_GDSeam.x - abs(p.x)))) * 0.5 * (0.06 + albedo * 3.0));
    float along = abs(n.x) > abs(n.z) ? p.z : p.x, px = pixel * _GDStageAt.w * _GDStageBack.w;   // a seam is never thinner than a pixel
    float off = abs(frac(along + 0.5) - 0.5), high = p.y / _GDSeam.z;
    float fade = smoothstep(0.02, 0.26, high) * (1.0 - smoothstep(0.57, 0.93, high));
    float seam = 1.0 - smoothstep(max(0.0077, px * 0.5), max(0.0153, px * 1.5), off);
    return glow * ((seam * 1.7 + exp(-7.8 * off) * 0.13) * fade + exp(-4.1 * abs(p.y)) * 0.42 * (0.06 + albedo * 3.0));
}

#endif
