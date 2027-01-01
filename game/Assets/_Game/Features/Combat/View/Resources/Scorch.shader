// The damage on a ship that still flies (Features/Combat/View/Scorch.cs): soot and glowing cracks laid over its own hull, which keeps its paint, lamps and windows under it.
// The pattern is the wreck's (WreckHull.shader): worked out from where a point is on the whole ship, so it runs on over its parts.
Shader "GD/Scorch"
{
    Properties
    {
        _Burn ("Burnt", Range(0, 1)) = 0.4
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "AlphaTest+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Burn, _Seed;
            float4x4 _Rest;   // object to ship (a property block's)

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            struct Varyings { float4 positionCS : SV_POSITION; float3 ship : TEXCOORD0; };

            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings o;
                o.ship = mul(_Rest, float4(positionOS, 1)).xyz;
                o.positionCS = TransformObjectToHClip(positionOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.ship;
                float grain = Noise(p * 34.0 + _Seed), cloud = Noise(p * 5.0 + _Seed + 9.0) * 0.6 + Noise(p * 13.0 + _Seed) * 0.4;
                float burnt = saturate((_Burn - cloud) * 4.0 + (grain - 0.5) * 0.5);
                float spark = Noise(p * 70.0 + _Seed);
                float vein = 1.0 - smoothstep(0.0, 0.032, abs(Noise(p * 15.0 + _Seed + 3.0) - 0.5));
                float fire = saturate(vein * burnt * smoothstep(0.25, 0.65, spark) * 0.95 * (0.8 + 0.3 * sin(_Time.y * 2.3 + grain * 9.0)));
                float3 glow = lerp(float3(0.5, 0.03, 0.0), float3(3.0, 1.1, 0.25), fire) * fire;
                float soot = burnt * 0.8;
                return half4((0.008 + 0.016 * grain) * soot + glow, soot);
            }
            ENDHLSL
        }
    }
}
