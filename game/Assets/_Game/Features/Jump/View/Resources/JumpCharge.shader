// The countdown of a charging jump (Features/Jump/View/JumpCharge.cs), one mesh and one draw call. Kind (position.z): 0 a line of light that runs past the ship, 1 the drive's glow at the stern.
// Everything is placed here from a few numbers; nothing moves on the processor. Drawn after the dark of the flight (JumpDark), so it fades only by its own light.
Shader "GD/JumpCharge"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+190" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define LIGHT float3(0.37, 0.88, 1.0)
            #define HURT float3(1.0, 0.3, 0.16)

            CBUFFER_START(UnityPerMaterial)
            float4 _Centre;   // the ship's middle; w: half its length
            float4 _Dir;      // the way the jump leads (x, z of the plane), and where the ship's nose points
            float4 _Box;      // the lines' box: its middle along that way, its length, half its width; w: the light
            float4 _State;    // the charge grown (0 to 1), seconds since it was cancelled (below 0: not), the beat (0 to 1)
            float4 _Flow;     // the lines: phase, length, light
            CBUFFER_END

            struct Attributes { float3 at : POSITION; float4 a : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float4 uv : TEXCOORD0; float3 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 dir = float3(_Dir.x, 0, _Dir.y), side = float3(_Dir.y, 0, -_Dir.x), p, color = LIGHT;
                float kind = i.at.z, light, age = max(0.0, _State.y), cancelled = step(0.0, _State.y), grown = _State.x;
                if (kind < 0.5)
                {
                    float s = frac(i.a.y - _Flow.x) - 0.5;
                    p = _Centre.xyz + dir * (_Box.x + s * _Box.y + (i.at.x - 0.5) * _Flow.y * (0.5 + i.a.w)) + side * i.a.x * _Box.z * 2.2;
                    p.y -= 0.7 + 5.0 * i.a.z;   // under the ship: the hull hides them
                    p += normalize(cross(dir, _WorldSpaceCameraPos - p)) * i.at.y * (0.1 + 0.1 * i.a.w);
                    light = _Flow.z * (0.4 + 0.6 * i.a.w) * (1.0 - smoothstep(0.3, 0.5, abs(s)));
                    color = float3(0.8, 0.95, 1.0);
                }
                else
                {
                    float size = _Centre.w * (0.5 + grown + 0.5 * _State.z) * (1.0 + 2.5 * (1.0 - exp(-8.0 * age)));
                    p = _Centre.xyz - float3(_Dir.z, 0, _Dir.w) * _Centre.w * 0.95 + float3((i.at.x - 0.5) * size, -0.4, i.at.y * size);   // flat under the hull: a square turned to the camera would cut through it
                    light = (0.8 * grown * sqrt(grown) + 0.5 * _State.z * grown) * lerp(1.0, 2.4 * exp(-7.0 * age), cancelled);
                    color = lerp(LIGHT, HURT, saturate(age * 10.0) * cancelled);
                }
                light *= _Box.w;
                o.clip = light > 0.002 ? TransformWorldToHClip(p) : float4(0, 0, 0, 1);   // what is dark covers no pixel
                o.uv = float4(i.at.xy, kind, light);
                o.color = color * light;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y * 2.0;
                if (i.uv.z < 0.5) return half4(i.color * smoothstep(0.0, 0.7, x) * smoothstep(1.0, 0.94, x) * (1.0 - y * y), 1);
                float r = length(float2(x * 2.0 - 1.0, y)), soft = saturate(1.0 - r), hot = saturate(1.0 - r * 2.4);
                return half4(i.color * soft * soft * soft + i.uv.w * hot * hot * 0.8, 1);
            }
            ENDHLSL
        }
    }
}
