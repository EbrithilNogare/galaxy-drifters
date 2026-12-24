// The launch rail of a charging jump (Features/Jump/View/JumpCharge.cs), one mesh and one draw call. Kind (position.z): 0 one half of a clamp, 1 a line of light that runs past the ship, 2 the drive's glow at the stern.
// A clamp is two corner brackets that meet in its middle, so when a charge is cancelled every clamp snaps in two there. Everything is placed here from a few numbers; nothing moves on the processor.
Shader "GD/JumpCharge"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Charge"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define PAIRS 10.0
            #define LOCK 0.4       // how long a pair takes to close, in pairs
            #define MARGIN 0.7     // the soft light round a clamp's line, in cells
            #define THICK 0.085    // half the line
            #define LIGHT float3(0.37, 0.88, 1.0)
            #define HURT float3(1.0, 0.3, 0.16)

            CBUFFER_START(UnityPerMaterial)
            float4 _Centre;   // the ship's middle; w: half its length
            float4 _Dir;      // the way the jump leads (x, z of the plane), and where the ship's nose points
            float4 _Rail;     // where it starts along that way, the step from pair to pair, half its width at the start, its light
            float4 _State;    // pairs grown (0 to 10), seconds since it broke (below 0: whole), the pair the pulse is at, the beat (0 to 1)
            float4 _Flow;     // the lines: phase, length, light; w: how far along the rail the leaving ship is
            CBUFFER_END

            struct Attributes { float3 at : POSITION; float4 a : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float4 uv : TEXCOORD0; float3 color : COLOR; };

            float Reach() { return _Rail.y * 0.36; }
            float Foot() { return _Rail.y * 0.2 + 0.15; }

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 dir = float3(_Dir.x, 0, _Dir.y), side = float3(_Dir.y, 0, -_Dir.x), p, color = LIGHT;
                float kind = i.at.z, light, age = max(0.0, _State.y), snapped = step(0.0, _State.y), grown = _State.x / PAIRS;
                float2 uv = i.at.xy;
                if (kind < 0.5)
                {
                    float n = i.a.x, r = i.a.w, r2 = frac(r * 17.31), r3 = frac(r * 43.7);
                    float t = _State.x - n, shut = saturate(t / LOCK), c = shut - 1.0, ease = 1.0 + 2.7 * c * c * c + 1.7 * c * c;   // it closes a little too far and springs back
                    float along = _Rail.x + (n + 0.5) * _Rail.y, across = _Rail.z * lerp(1.0, 0.5, n / (PAIRS - 1.0)) + (1.0 - ease) * _Rail.y * 1.5;
                    uv = float2(lerp(-MARGIN, Reach() + MARGIN, i.at.x), lerp(-Foot() - MARGIN, MARGIN, i.at.y + 0.5));
                    float b = max(0.0, age - n * 0.018), k = (1.0 - exp(-3.2 * b)) * snapped, sn, cs;   // it breaks from the ship outward
                    float2 mid = float2(Reach() * 0.5, -Foot() * 0.3), q = uv - mid;
                    sincos((r - 0.5) * 9.0 * k, sn, cs);
                    q = float2(q.x * cs - q.y * sn, q.x * sn + q.y * cs) + mid + float2((r2 - 0.35) * 1.6, 0.7 + 2.0 * r3) * _Rail.y * k;
                    p = _Centre.xyz + dir * (along + q.x * i.a.z) + side * i.a.y * (across + q.y);
                    p.y -= 0.6 + 3.0 * k * r2;
                    float wave = n - _State.z, ahead = along - _Flow.w;
                    float whole = smoothstep(0.0, 0.5, shut) * (0.55 + 0.35 * grown) + 1.6 * smoothstep(0.5, 1.0, shut) * exp(-5.0 * max(0.0, t - LOCK * 0.7))
                        + shut * (0.4 * _State.w + 1.5 * exp(-0.7 * wave * wave) + 2.2 * exp(-0.02 * ahead * ahead));
                    float torn = step(0.001, t) * (2.6 * exp(-16.0 * b) + 0.9 * (1.0 - smoothstep(0.12 + 0.35 * r2, 0.45 + 0.4 * r2, b)));
                    light = lerp(whole, torn, snapped);
                    color = lerp(LIGHT, HURT, saturate(b * 12.0) * snapped);
                }
                else if (kind < 1.5)
                {
                    float box = PAIRS * _Rail.y + 4.0 * _Rail.z, s = frac(i.a.y - _Flow.x) - 0.5;
                    p = _Centre.xyz + dir * (_Rail.x + 0.5 * PAIRS * _Rail.y + s * box + (i.at.x - 0.5) * _Flow.y * (0.5 + i.a.w)) + side * i.a.x * _Rail.z * 2.2;
                    p.y -= 0.7 + 5.0 * i.a.z;   // under the ship: the hull hides them
                    p += normalize(cross(dir, _WorldSpaceCameraPos - p)) * i.at.y * (0.1 + 0.1 * i.a.w);
                    light = _Flow.z * (0.4 + 0.6 * i.a.w) * (1.0 - smoothstep(0.3, 0.5, abs(s)));
                    color = float3(0.8, 0.95, 1.0);
                }
                else
                {
                    float size = _Centre.w * (0.5 + grown + 0.5 * _State.w) * (1.0 + 2.5 * (1.0 - exp(-8.0 * age)));
                    p = _Centre.xyz - float3(_Dir.z, 0, _Dir.w) * _Centre.w * 0.95 + float3((i.at.x - 0.5) * size, -0.4, i.at.y * size);   // flat under the hull: a square turned to the camera would cut through it
                    light = (0.8 * grown * sqrt(grown) + 0.5 * _State.w * grown) * lerp(1.0, 2.4 * exp(-7.0 * age), snapped);
                    color = lerp(LIGHT, HURT, saturate(age * 10.0) * snapped);
                }
                light *= _Rail.w;
                o.clip = light > 0.002 ? TransformWorldToHClip(p) : float4(0, 0, 0, 1);   // what is dark covers no pixel
                o.uv = float4(uv, kind, light);
                o.color = color * light;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float kind = i.uv.z;
                if (kind < 0.5)
                {
                    float2 q = i.uv.xy;
                    float bar = length(float2(q.x - clamp(q.x, 0.0, Reach()), q.y)), toe = length(float2(q.x - Reach(), q.y - clamp(q.y, -Foot(), 0.0)));
                    float d = min(bar, toe), aa = max(fwidth(q.x) + fwidth(q.y), 0.001) * 0.6;
                    float ink = 1.0 - smoothstep(THICK - aa, THICK + aa, d), glow = saturate(1.0 - d / MARGIN);
                    float mine = _State.y < 0.0 ? step(0.0, q.x) : 1.0;   // whole: each half draws its own side, and the two meet
                    return half4((i.color * (ink + 0.4 * glow * glow * glow) + ink * i.uv.w * 0.25) * mine, 1);
                }
                float x = i.uv.x, y = i.uv.y * 2.0;
                if (kind < 1.5) return half4(i.color * smoothstep(0.0, 0.7, x) * smoothstep(1.0, 0.94, x) * (1.0 - y * y), 1);
                float r = length(float2(x * 2.0 - 1.0, y)), soft = saturate(1.0 - r), hot = saturate(1.0 - r * 2.4);
                return half4(i.color * soft * soft * soft + i.uv.w * hot * hot * 0.8, 1);
            }
            ENDHLSL
        }
    }
}
