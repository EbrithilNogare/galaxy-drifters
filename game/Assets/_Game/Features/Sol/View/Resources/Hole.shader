// A black hole (Features/Sol/View/HoleDisc.cs): a square on the play plane, uv in Schwarzschild radii. Light bends round it as it really does: how far a ray is from the
// hole after it has turned by an angle depends only on how far off the middle it was aimed, so HoleDisc works those paths out once into a table (_Paths) and each pixel
// only looks up where its ray crosses the glowing disc: once in front, once more for the far side seen over and under the shadow, and the light
// that went right round lies in one thin ring at the shadow's rim. The side that turns toward you is brighter (Doppler). Nothing is modelled: the arches and the ring come out of the table.
Shader "GD/Hole"
{
    Properties
    {
        [NoScaleOffset] _Paths ("Paths", 2D) = "black" {}
        _Hot ("Hot", Color) = (1, 0.93, 0.8, 1)
        _Mid ("Mid", Color) = (1, 0.55, 0.16, 1)
        _Cold ("Cold", Color) = (0.42, 0.07, 0.02, 1)
        _Reach ("Reach", Float) = 10.5
        _Inner ("Disc from", Float) = 2.7
        _Outer ("Disc to", Float) = 9
        _Lean ("Lean of the disc, radians", Float) = 1.28
        _Turn ("Turn of the disc, radians", Float) = -0.32
        _Spin ("Spin", Float) = 0.9
        _Exposure ("Exposure", Float) = 1.7
        _Critical ("Critical aim", Float) = 2.598
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Hole"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Paths); SAMPLER(sampler_Paths);
            CBUFFER_START(UnityPerMaterial)
            half4 _Hot, _Mid, _Cold;
            float _Reach, _Inner, _Outer, _Lean, _Turn, _Spin, _Exposure, _Critical;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv * _Reach;
                return o;
            }

            float hash21(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

            /// Value noise that closes round the circle: y counts cells of the turn, `round` of them.
            float noiseRound(float2 p, float round)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float y0 = i.y - round * floor(i.y / round), y1 = i.y + 1.0 - round * floor((i.y + 1.0) / round);
                return lerp(lerp(hash21(float2(i.x, y0)), hash21(float2(i.x + 1.0, y0)), f.x), lerp(hash21(float2(i.x, y1)), hash21(float2(i.x + 1.0, y1)), f.x), f.y);
            }

            /// Gas drawn out into long streaks round the hole, faster further in. Two copies take turns, so the streaks never wind up for good.
            float gas(float r, float turn)
            {
                float speed = _Spin * pow(3.0 / r, 1.5), v = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    float phase = frac(_Time.y / 24.0 + 0.5 * k), a = turn / TWO_PI + 0.5 - speed * (phase - 0.5) * 24.0 / TWO_PI;
                    float n = 0.55 * noiseRound(float2(r * 2.3 + 31.0 * k, a * 7.0), 7.0) + 0.3 * noiseRound(float2(r * 6.5, a * 13.0), 13.0) + 0.15 * noiseRound(float2(r * 17.0, a * 19.0), 19.0);
                    v += n * (1.0 - abs(2.0 * phase - 1.0));
                }
                return v;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float s0, c0; sincos(_Turn, s0, c0);
                float2 p = float2(c0 * i.uv.x + s0 * i.uv.y, c0 * i.uv.y - s0 * i.uv.x);
                float b = max(length(p), 1e-3);
                float2 e = p / b;
                float sl, cl; sincos(_Lean, sl, cl);
                float side = b < _Critical ? -1.0 : 1.0;
                float x = 0.5 + 0.5 * side * pow(saturate(abs(b - _Critical) / (side < 0.0 ? _Critical : _Reach * 1.42 - _Critical)), 0.4);   // the table is finest at the critical aim
                float first = atan2(cl, -e.y * sl);                    // the turn at which the ray's plane meets the disc's
                float3 col = 0; float cover = 0;
                float blur = fwidth(b) * 1.5;
                for (int k = 0; k < 2; k++)
                {
                    float turn = first + k * PI;
                    float u = SAMPLE_TEXTURE2D_LOD(_Paths, sampler_Paths, float2(x, turn / (3.0 * PI)), 0).r;
                    float r = 1.0 / max(u, 1e-3);
                    if (r < _Inner * 0.9 || r > _Outer) continue;
                    float st, ct; sincos(turn, st, ct);
                    float3 at = float3(st * e, ct);                    // the unit way from the hole to the crossing; z looks at you
                    float round = atan2(at.y * cl - at.z * sl, at.x);
                    float toward = -at.x * sl;                         // how much of the gas's way there points at you
                    float v = sqrt(0.5 / (r - 1.0));
                    float boost = pow(sqrt(saturate(1.0 - 1.5 / r)) / (1.0 - v * toward), 2.6);
                    float edge = smoothstep(_Inner * 0.92, _Inner * 1.12 + blur, r) * (1.0 - smoothstep(_Outer * 0.55, _Outer, r));
                    float streak = gas(r, round);
                    float heat = edge * pow(_Inner / r, 1.35) * (0.35 + 1.5 * streak * streak * 2.0) * boost * 2.0;
                    float3 c = lerp(_Cold.rgb, _Mid.rgb, saturate(heat * 1.6)); c = lerp(c, _Hot.rgb, saturate(heat * 0.8 - 0.25));
                    float a = saturate(edge * (0.45 + 1.1 * streak));
                    col += (1.0 - cover) * c * heat;
                    cover += (1.0 - cover) * a;
                }
                float thin = 0.035 + blur * 0.5, round1 = (b - _Critical * 1.012) / thin;
                col += (1.0 - cover) * lerp(_Mid.rgb, _Hot.rgb, 0.6) * exp(-round1 * round1) * (0.9 - 0.5 * e.x) * 0.05 / thin;   // light that went round the hole
                float shadow = 1.0 - smoothstep(_Critical - blur, _Critical + blur, b);
                col += _Mid.rgb * 0.05 * exp(-max(b - _Critical, 0.0) * 0.5) * (1.0 - shadow) * (1.0 - smoothstep(_Reach * 0.6, _Reach, b));
                return half4(1.0 - exp(-col * _Exposure), saturate(max(cover, shadow)));
            }
            ENDHLSL
        }
    }
}
