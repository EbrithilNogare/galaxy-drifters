// The sun (Features/Sol/View/SunDisc.cs, a look of data/sun.json): a square facing the camera that draws the ball and its light in one pass, so no
// post-processing is needed (cheap on phones and the web). uv runs over the square in disc radii. The disc has limb darkening, granulation, spots and
// optional flat facets (cells on the ball, like the low-poly models); outside it a corona with streamers, a wide halo (the bloom), optional spikes
// and a ring, a pulsar's two turning beams. Everything is tone mapped here (1 - e^-x), so the core burns white and the rim keeps its colour. The disc covers the stars behind it.
Shader "GD/Sun"
{
    Properties
    {
        _Core ("Core", Color) = (1, 0.97, 0.88, 1)
        _Edge ("Edge", Color) = (1, 0.6, 0.2, 1)
        _Corona ("Corona", Color) = (1, 0.8, 0.45, 1)
        _Limb ("Limb darkening", Float) = 0.6
        _Grain ("Granulation", Float) = 0.2
        _GrainScale ("Granulation scale", Float) = 14
        _Spots ("Spots", Float) = 0
        _Facets ("Facets", Float) = 0
        _CoronaSize ("Corona size", Float) = 0.25
        _CoronaStrength ("Corona strength", Float) = 1
        _Streamers ("Streamers", Float) = 0
        _HaloSize ("Halo size", Float) = 1
        _HaloStrength ("Halo strength", Float) = 0.3
        _Spikes ("Spikes", Float) = 0
        _SpikeStrength ("Spike strength", Float) = 0
        _Ring ("Ring", Float) = 0
        _RingRadius ("Ring radius", Float) = 2.5
        _Shells ("Shells", Float) = 0
        _Loops ("Arches", Float) = 0
        _LoopHeight ("Arch height", Float) = 1
        _Beams ("Beams", Float) = 0
        _BeamSeconds ("Seconds of one turn of the beams", Float) = 8
        _Steps ("Glow steps", Float) = 0
        _Reach ("Reach", Float) = 4
        _Exposure ("Exposure", Float) = 1.6
        _Seed ("Seed", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Sun"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Core, _Edge, _Corona;
            float _Limb, _Grain, _GrainScale, _Spots, _Facets;
            float _CoronaSize, _CoronaStrength, _Streamers, _HaloSize, _HaloStrength;
            float _Spikes, _SpikeStrength, _Ring, _RingRadius, _Shells, _Loops, _LoopHeight, _Beams, _BeamSeconds, _Steps, _Reach, _Exposure, _Seed;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float2 pole : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv * _Reach;   // the mesh's uv is -1 to 1 across the square
                float s, c; sincos(6.2831853 * frac(_Time.y / _BeamSeconds), s, c);
                float3 across = float3(0.94, 0.34, 0.0), up = float3(-0.255, 0.705, 0.661);   // the plane the poles turn in, tipped away from the eye: a beam grows shorter as it swings toward it, never to nothing
                o.pole = (across * c + up * s).xy;
                return o;
            }

            /// The two beams of a pulsar: one straight line of light through both poles, white in a blue sheath, sharp on the side it turns to and with a faint trail in the dust behind it. Its light never changes, only where it points.
            float2 beams(float2 p, float2 pole, float r)
            {
                float seen = length(pole);
                float2 way = pole / seen;
                float along = dot(p, way), side = (way.x * p.y - way.y * p.x) * sign(along);   // side > 0: where the beam goes next
                float far = saturate(r / (_Reach * 0.98 * seen)), fade = (1.0 - far) * (1.0 - far * far);
                float core = 0.09 + 0.012 * r, sheath = 0.26 + 0.05 * r, trail = side > 0.0 ? sheath : 0.3 + 0.3 * r;
                return _Beams * fade * float2(exp(-side * side / (core * core)), 0.34 * exp(-side * side / (sheath * sheath)) + 0.12 * exp(-abs(side) / trail) * smoothstep(0.0, 1.5, abs(along)));
            }

            float3 hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float noise3(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = hash33(i).x, n100 = hash33(i + float3(1, 0, 0)).x, n010 = hash33(i + float3(0, 1, 0)).x, n110 = hash33(i + float3(1, 1, 0)).x;
                float n001 = hash33(i + float3(0, 0, 1)).x, n101 = hash33(i + float3(1, 0, 1)).x, n011 = hash33(i + float3(0, 1, 1)).x, n111 = hash33(i + float3(1, 1, 1)).x;
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y), lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float fbm(float3 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++) { v += a * noise3(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return v / 0.9375;
            }

            /// The normal of the flat facet a point of the ball lies on: the nearest of jittered cell centres (Voronoi on the ball).
            float3 facet(float3 n, float cells)
            {
                float3 q = n * cells, base = floor(q), best = n;
                float bestD = 1e9;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    float3 c = base + float3(x, y, z);
                    float3 at = c + 0.15 + 0.7 * hash33(c + _Seed);
                    float3 d = q - at;
                    float dd = dot(d, d);
                    if (dd < bestD) { bestD = dd; best = at; }
                }
                return normalize(best);
            }

            /// Arches of gas on the rim, in groups of three over one restless place, small ones inside big ones; each a bundle of thin threads from one foot to the other with light running along them.
            float arches(float2 p)
            {
                float v = 0.0;
                for (int k = 0; k < 9; k++)
                {
                    if (k >= _Loops) break;
                    int group = k / 3, within = k - group * 3;
                    float3 g = hash33(float3(group + 1.0, _Seed, 7.0)), h = hash33(float3(k + 1.0, _Seed, 3.0));
                    float s, c; sincos(0.6 + group * 2.25 + (g.x - 0.5) * 0.5 + (h.x - 0.5) * 0.3, s, c);
                    float tall = _LoopHeight * (1.0 - 0.28 * group) * (1.0 - 0.31 * within) * (0.85 + 0.3 * h.y), wide = min(tall * (0.5 + 0.16 * h.z), 0.78);
                    float base = sqrt(1.0 - wide * wide) - 0.04;                                   // both feet on the rim
                    float2 q = float2(dot(p, float2(-s, c)), dot(p, float2(c, s)) - base);          // along the rim, away from it
                    tall += 1.0 - base;
                    if (q.y < 0.0) continue;
                    q.x += (g.z - 0.5) * 0.5 * q.y * q.y / tall + 0.025 * sin(q.y * 6.0 + k + _Time.y * 0.2);
                    float l = length(float2(q.x / wide, q.y / tall)), way = atan2(q.y / tall, q.x / wide), w = min(wide, tall);
                    float foot = (0.6 + 0.9 * exp(-q.y * 5.0)) * smoothstep(0.0, 0.1, q.y);                                     // brightest where it stands on the star
                    for (int j = 0; j < 5; j++)
                    {
                        float at = 1.0 - j * (0.045 + 0.02 * h.x) + 0.014 * sin(way * 5.0 + j * 2.1);
                        float d = (l - at) * w;
                        v += exp(-d * d / (0.00007 + 0.00003 * j)) * (0.62 - 0.08 * j) * foot * (0.6 + 0.4 * sin(way * 3.0 - _Time.y * (0.35 + 0.25 * h.y) + j * 1.7 + k));
                    }
                    v += 0.16 * foot * exp(-abs(l - 0.9) * w * 9.0) + 0.05 * foot * (1.0 - smoothstep(0.6, 1.0, l));   // the haze round the bundle and under the arch
                }
                return v;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                float aa = max(fwidth(r), 1e-4);
                float disc = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, r);
                float3 col = 0;
                float t = 0;
                if (r < 1.0 + aa)
                {
                    float3 n = float3(p / max(r, 1.0), sqrt(saturate(1.0 - r * r)));
                    if (_Facets > 0.5) n = facet(n, _Facets);
                    float mu = saturate(n.z);
                    float heat = _Limb > 0.0 ? pow(mu, _Limb) : 1.0;                       // limb darkening
                    float3 s = n * _GrainScale + _Seed * 7.0 + float3(0, 0, _Time.x * 0.6);
                    float grain = (fbm(s) - 0.5) * 2.0 * _Grain;                             // granulation
                    float spot = smoothstep(0.64, 0.7, fbm(n * 2.6 + _Seed * 3.0)) * _Spots;   // sunspots
                    t = saturate(heat * (1.0 + grain) * (1.0 - 0.85 * spot));
                    col = lerp(_Edge.rgb, _Core.rgb, t) * (0.25 + 1.75 * t) * disc;
                }
                float d = max(r - 1.0, 0.0);
                float ang = atan2(p.y, p.x);
                float corona = _CoronaStrength * exp(-d / _CoronaSize);
                if (_Streamers > 0.0) corona *= lerp(1.0, saturate(fbm(float3(cos(ang) * 3.0, sin(ang) * 3.0, _Seed + d * 0.35)) * 2.4 - 0.55) * 2.2, _Streamers);
                float halo = _HaloStrength * (0.65 * exp(-d / _HaloSize) + 0.35 * exp(-d / (_HaloSize * 0.25)));   // a soft bloom: a wide and a tight fall-off
                float spikes = _Spikes > 0.5 ? _SpikeStrength * pow(abs(cos(ang * _Spikes * 0.5)), 160.0) * exp(-d / (_Reach * 0.35)) : 0.0;
                float ring = _Ring * exp(-pow((r - _RingRadius) / 0.12, 2.0));
                float shells = 0.0;
                if (_Shells > 0.0)
                {
                    float q = r * (1.0 + 0.4 * (fbm(float3(cos(ang) * 2.0, sin(ang) * 2.0, 9.0 + _Time.x * 0.3)) - 0.5)), wisp = 0.45 + 1.1 * fbm(float3(p * 1.7, 4.0));
                    shells = _Shells * wisp * (0.35 * exp(-pow((q - 2.1) / 0.13, 2.0)) + 0.2 * exp(-pow((q - 2.65) / 0.09, 2.0)) + 0.06 * smoothstep(1.2, 2.1, q) * (1.0 - smoothstep(2.1, 2.7, q)));
                }
                float glow = corona + halo + spikes + ring + shells;
                glow *= 1.0 - smoothstep(_Reach * 0.55, _Reach, r);                          // fades out before the square's edge
                if (_Steps > 0.5) glow = floor(glow * _Steps + 0.5) / _Steps;               // flat steps, like the pixel art
                col += _Corona.rgb * glow * (1.0 - 0.6 * disc);
                if (_Loops > 0.5) col += lerp(_Corona.rgb, _Core.rgb, 0.12) * 1.5 * arches(p) * (1.0 - 0.85 * disc) * (1.0 - smoothstep(_Reach * 0.7, _Reach, r));
                if (_Beams > 0.0)
                {
                    float2 b = beams(p, i.pole, r) * (1.0 - disc);
                    col += _Core.rgb * b.x + _Corona.rgb * b.y;
                }
                col = 1.0 - exp(-col * _Exposure);                                           // tone mapped: the core burns white
                return half4(col, disc);
            }
            ENDHLSL
        }
    }
}
