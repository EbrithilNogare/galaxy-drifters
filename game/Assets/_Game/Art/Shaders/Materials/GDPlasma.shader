// Energy that moves: streaks of light flowing along a direction (the beam's length), brighter in the middle of the tube than at its edge, added to what is behind it (no shade, no shadow, no light of its own).
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Plasma"
{
    Properties
    {
        [HDR] _Inner ("Core", Color) = (1.1, 1.5, 1.9, 1)
        [HDR] _Outer ("Edge", Color) = (0.05, 0.35, 1.3, 1)
        _Dir ("Flow direction (object)", Vector) = (0, 0, 1, 0)
        _Scale ("Streaks per unit", Float) = 1.3
        _Speed ("Speed", Float) = 1.5
        _Core ("Core tightness", Range(0.2, 4)) = 1.2
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 1
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Inner;
            float4 _Outer;
            float4 _Dir;
            float _Scale;
            float _Speed;
            float _Core;
            float _SrcBlend;
            float _DstBlend;
            float _ZWrite;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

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
                float3 dir = normalize(_Dir.xyz + float3(0.0001, 0.0001, 0.0001));
                float along = dot(i.pat, dir);
                float3 across = i.pat - dir * along;
                float n = GDNoise(across * _Scale + dir * (along * _Scale * 0.35 - t)) * 0.65 + GDNoise(across * _Scale * 2.3 + dir * (along * _Scale * 0.8 - t * 1.7)) * 0.35;
                float streak = pow(saturate(n * 1.4 - 0.1), 2.0);
                float core = pow(saturate(dot(i.nrmWS, i.viewWS)), _Core);
                float turn = frac(t * 0.159155) * 6.28318;
                s.albedo = 0.0;
                s.smoothness = 0.0;
                s.body = 0.0;
                s.emission = lerp(_Outer.rgb, _Inner.rgb, core) * (0.1 + 0.6 * streak) + _Inner.rgb * core * (0.1 + 0.04 * sin(turn));
                return s;
            }

            #include "Assets/_Game/Art/Shaders/Materials/GDPass.hlsl"
            ENDHLSL
        }
    }
}
