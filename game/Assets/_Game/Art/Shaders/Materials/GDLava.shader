// Molten rock: a dark crust of noise cracked by glowing seams that drift and pulse, pools of heat between them. The glow is added after the light.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Lava"
{
    Properties
    {
        _Crust ("Crust", Color) = (0.05, 0.035, 0.03, 1)
        [HDR] _Hot ("Hot", Color) = (2.2, 0.45, 0.06, 1)
        [HDR] _Core ("Hottest", Color) = (3, 2, 0.8, 1)
        _Scale ("Noise per unit", Float) = 0.8
        _Width ("Crack width", Range(0.02, 0.5)) = 0.14
        _Pools ("Pools", Range(0, 1)) = 0.6
        _Speed ("Speed", Float) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Crust;
            float4 _Hot;
            float4 _Core;
            float _Scale;
            float _Width;
            float _Pools;
            float _Speed;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Assets/_Game/Art/Shaders/Materials/GDCommon.hlsl"


            GDSurface GDSurf(GDInput i)
            {
                GDSurface s = GDNew(i);
                float t = _Time.y * _Speed;
                float turn = frac(t * 0.159155) * 6.28318;    // an angle, so sin() never sees a large number
                float3 p = i.pat * _Scale;
                float big = GDFbm(p + float3(0.0, t * 0.15, 0.0));
                float crack = abs(GDNoise(p * 1.3 + float3(t * 0.05, 0.0, 3.1)) * 2.0 - 1.0);   // 0 along the cracks
                float flow = GDNoise(p * 3.1 + float3(0.0, -t * 0.6, t * 0.2));
                float heat = saturate(1.0 - crack / _Width) * (0.55 + 0.45 * flow);
                heat = max(heat, smoothstep(0.62, 0.8, big) * _Pools);
                float pulse = 0.85 + 0.15 * sin(turn * 2.0 + big * 6.0);
                s.albedo = _Crust.rgb * (0.6 + 0.8 * big);
                s.smoothness = 0.15;
                s.kind = GD_ROCK;
                s.calm = 0.4;
                s.emission = lerp(_Hot.rgb, _Core.rgb, smoothstep(0.55, 1.0, heat)) * (smoothstep(0.0, 0.5, heat) * pulse);
                s.normalWS = GDBump(i, big * 0.12 - heat * 0.04);
                return s;
            }

            #include "Assets/_Game/Art/Shaders/Materials/GDPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float3 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
