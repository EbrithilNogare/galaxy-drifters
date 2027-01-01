// The star inside a fuel cell (Core/View/CellStar.cs): plasma drawn on the ball itself. Two slow flows of noise bend each other, bright threads run where they meet, and the whole star drifts
// from cyan through violet to gold and back. No texture, two noises of two octaves: cheap enough for a phone, the ball is small.
Shader "GD/CellStar"
{
    Properties
    {
        _Gain ("Brightness", Float) = 0.8
        _Scale ("Size of the cells of gas, in balls", Float) = 2.6
        _Speed ("Speed of the flow", Float) = 0.35
        _Drift ("Seconds of one turn of the colours", Float) = 14
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Star"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Gain, _Scale, _Speed, _Drift;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float3 ball : TEXCOORD0; float3 normal : TEXCOORD1; float3 eye : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(i.pos);
                o.clip = TransformWorldToHClip(world);
                o.ball = i.pos;
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.eye = GetWorldSpaceViewDir(world);
                return o;
            }

            float hash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }

            float noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1, 0, 0)), f.x), lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x), lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float gas(float3 p) { return noise(p) * 0.65 + noise(p * 2.1 + 9.7) * 0.35; }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float3 p = i.ball * (_Scale / 0.33);                                    // the ball of the model has a radius of 0.33
                float bend = gas(p + float3(0.0, 0.0, t));
                float flow = gas(p * 1.3 + float3(bend * 2.2 - t, bend * 1.6, t * 0.7));
                float thread = pow(saturate(1.0 - abs(flow * 2.0 - 1.0) * 2.6), 3.0);   // where the two flows meet
                float turn = 6.2831853 * _Time.y / _Drift + bend * 2.4;
                float3 cool = float3(0.03, 0.30, 0.62), warm = float3(0.50, 0.10, 0.62), gold = float3(0.95, 0.42, 0.06);
                float3 colour = lerp(cool, warm, 0.5 + 0.5 * sin(turn));
                colour = lerp(colour, gold, saturate(sin(turn * 0.5 + 1.0) * 1.4 - 0.7));
                float rim = 1.0 - saturate(dot(normalize(i.normal), normalize(i.eye)));
                float beat = 1.0 + 0.10 * sin(_Time.y * 2.1) + 0.06 * sin(_Time.y * 5.3);
                float3 light = colour * (0.25 + 1.1 * flow * flow) + (colour * 1.7 + 0.22) * thread * 1.3 + (colour + float3(0.1, 0.25, 0.3)) * rim * rim * 0.7;
                return half4(light * _Gain * beat, 1.0);
            }
            ENDHLSL
        }
        Pass   // the picture's camera may draw depth first
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Gain, _Scale, _Speed, _Drift;
            CBUFFER_END
            float4 vert(float3 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
