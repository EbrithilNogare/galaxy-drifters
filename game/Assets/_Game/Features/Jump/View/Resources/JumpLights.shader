// All the lights of the flight between two systems (Features/Jump/View/JumpLights.cs), drawn after its dark (JumpDark), one mesh and one draw call: stars that stretch into lines with the speed, suns that pass far below, the ship's trail and the point it is
// from up there. Every light is a strip or a square placed here from the way flown, so nothing moves on the processor. Kind (position.z): 0 star, 1 sun, 2 the ship's glow, 3 its trail.
Shader "GD/JumpLights"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+200" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Lights"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Centre;   // what the camera looks at; w: the way flown
            float4 _Ship;     // the ship's middle; w: half its length
            float4 _Dir;      // the way it flies (x, z of the plane); z: the speed, w: how far the camera has risen
            float4 _Star;     // the lines' length, their brightness, the share of the stars shown, their width
            float4 _Span;     // the stars' box: along, half across; z: the camera's distance the widths are made for; w: the trail's length
            CBUFFER_END

            struct Attributes { float3 at : POSITION; float4 a : TEXCOORD0; float wide : TEXCOORD1; float4 color : COLOR; };
            struct Varyings { float4 clip : SV_POSITION; float3 uv : TEXCOORD0; float3 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 dir = float3(_Dir.x, 0, _Dir.y), side = float3(_Dir.y, 0, -_Dir.x), p;
                float kind = i.at.z, light = 1.0, rise = _Dir.w, speed = _Dir.z;
                if (kind < 0.5)
                {
                    float k = max(0.35, (_Span.z + i.a.z) / _Span.z), box = _Span.x * k;   // the deeper, the wider the box: the screen is always as full
                    float s0 = (frac(i.a.y - _Centre.w / box) - 0.5) * box, w = i.wide * _Star.w * k * lerp(0.062, 0.046, smoothstep(0.0, 6.0, _Star.x));
                    p = _Centre.xyz + dir * (s0 + (i.at.x - 0.5) * max(w, _Star.x * (0.35 + 0.8 * i.a.w + 0.3 * i.wide))) + side * i.a.x * _Span.y * k - float3(0, i.a.z, 0);
                    p += normalize(cross(dir, _WorldSpaceCameraPos - p)) * i.at.y * w;
                    light = _Star.y * (1.0 - smoothstep(0.36, 0.5, abs(s0 / box))) * step(i.a.w, _Star.z);
                }
                else if (kind < 1.5 || kind < 2.5)
                {
                    float size = kind < 1.5 ? i.wide * (0.4 + 0.6 * rise) : 1.0 + 26.0 * rise;
                    p = kind < 1.5 ? _Centre.xyz + dir * (i.a.x - _Centre.w) + side * i.a.y - float3(0, i.a.z, 0) : _Ship.xyz;
                    light = rise;
                    if (kind > 1.5) p += normalize(_WorldSpaceCameraPos - p) * 12.0 * rise;   // from far up the ship is a point of light: its glow lies over it
                    p += mul((float3x3)UNITY_MATRIX_I_V, float3(i.at.x - 0.5, i.at.y, 0) * size);
                }
                else
                {
                    float w = _Ship.w * (0.34 + 0.25 * speed) + 7.0 * rise;
                    p = _Ship.xyz - dir * (_Ship.w * 0.86 + (1.0 - i.at.x) * _Span.w);
                    p += normalize(cross(dir, _WorldSpaceCameraPos - p)) * i.at.y * w;
                    light = smoothstep(0.0, 0.2, speed) * 1.5;
                }
                o.clip = TransformWorldToHClip(p);
                o.uv = float3(i.at.x, i.at.y, kind);
                o.color = i.color.rgb * light;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y * 2.0, kind = i.uv.z;
                if (kind < 0.5) return half4(i.color * smoothstep(0.0, 0.7, x) * smoothstep(1.0, 0.94, x) * (1.0 - y * y) * 1.3, 1);
                if (kind > 2.5)
                {
                    float core = exp(-y * y * 9.0);
                    return half4((i.color * exp(-y * y * 2.5) + core * core * 1.2) * x * x * smoothstep(1.0, 0.985, x) * (1.0 - y * y), 1);
                }
                float r = length(float2(x * 2.0 - 1.0, y)), glow = pow(saturate(1.0 - r), 3.0);
                if (kind > 1.5) return half4(i.color * (glow + 1.5 * pow(saturate(1.0 - r * 2.2), 3.0)), 1);
                float disc = smoothstep(0.2, 0.12, r);   // a whole sun: a hot disc in its own light
                return half4(i.color * (0.5 * glow + 0.7 * exp(-r * 9.0)) + disc * lerp(i.color * i.color, float3(1, 1, 1), saturate(1.0 - r * 7.0)) * 0.9, 1);
            }
            ENDHLSL
        }
    }
}
