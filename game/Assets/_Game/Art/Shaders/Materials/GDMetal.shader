// Bare metal: brushing (fine streaks along one direction that dull the shine), the light in soft steps in the polish, and optionally a thin-film colour that shifts with the angle (iridescence).
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Metal"
{
    Properties
    {
        _Color ("Metal", Color) = (0.77, 0.78, 0.8, 1)
        _Metal ("Metal", Range(0, 1)) = 1
        _Smooth ("Smoothness", Range(0, 1)) = 0.8
        _Brush ("Brushing", Range(0, 1)) = 1
        _BrushScale ("Streaks per unit", Float) = 14
        _Iri ("Iridescence", Range(0, 1)) = 0
        _IriScale ("Iridescence bands", Float) = 1.4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Metal;
            float _Smooth;
            float _Brush;
            float _BrushScale;
            float _Iri;
            float _IriScale;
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
                float2 uv = GDPlane(i.pat, i.nrm);
                float k = _Brush * GDDetail(i, _BrushScale * 2.6);
                float streak = GDNoise2(float2(uv.x * 0.07, uv.y * _BrushScale)) * 0.6 + GDNoise2(float2(uv.x * 0.25 + 9.0, uv.y * _BrushScale * 2.6)) * 0.4;
                float3 col = _Color.rgb * (1.0 + (streak - 0.5) * 1.1 * k);
                float t = 1.0 - saturate(dot(i.nrmWS, i.viewWS));
                col = lerp(col, GDPalette(t * _IriScale * 0.6 + 0.55 + streak * 0.15) * 0.8, _Iri);
                s.albedo = col;
                s.metallic = _Metal;
                s.smoothness = _Smooth - streak * 0.2 * k;
                s.normalWS = GDBump(i, streak * 0.008 * k);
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
