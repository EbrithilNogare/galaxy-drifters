// Quartz and smoky glass: each facet its own shade and clarity, milky veils inside, the studio sky in the polish, a flash when a face mirrors the sun, and an edge that turns opaque and bright. Clearer than GD/Mat/Crystal; see-through.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures, float patterns, no sin of large numbers, fading detail) and the light of GD/Model.
Shader "GD/Mat/Quartz"
{
    Properties
    {
        _Tint ("Tint (alpha: how clear)", Color) = (0.72, 0.68, 0.8, 0.3)
        _Milky ("Milky veils", Color) = (0.92, 0.92, 0.96, 1)
        _Milk ("Amount of veils", Range(0, 1)) = 0.55
        _Cloudy ("Veil size", Float) = 1.1
        _Facets ("Facets", Float) = 2.5
        _Fres ("Fresnel power", Float) = 2.5
        _Smooth ("Smoothness", Range(0, 1)) = 0.92
        [HDR] _Glint ("Glint", Color) = (1.6, 1.6, 1.8, 1)
        [HDR] _Rim ("Rim light", Color) = (0.1, 0.1, 0.14, 1)
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float4 _Milky;
            float _Milk;
            float _Cloudy;
            float _Facets;
            float _Fres;
            float _Smooth;
            float4 _Glint;
            float4 _Rim;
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
                float3 q = floor(i.nrm * _Facets + 0.5);                          // a flat face is one facet
                float fh = GDHash(q + 5.1);
                float ndv = saturate(dot(i.nrmWS, i.viewWS));
                float fres = pow(1.0 - ndv, _Fres);
                float cloud = smoothstep(0.35, 0.8, GDFbm(i.pat * _Cloudy)) * _Milk;   // milky veils inside
                float3 tint = lerp(_Tint.rgb, _Milky.rgb, cloud) * (0.85 + 0.3 * fh);
                Light sun = GetMainLight();
                float spark = pow(saturate(dot(reflect(-i.viewWS, i.nrmWS), sun.direction)), 30.0);
                s.albedo = tint;
                s.smoothness = _Smooth;
                s.mirror = 1.0;
                s.alpha = saturate(lerp(_Tint.a, 1.0, fres) + cloud * 0.5 + fh * 0.08);
                s.emission = _Glint.rgb * (spark * 2.0) + _Rim.rgb * fres;
                return s;
            }

            #include "Assets/_Game/Art/Shaders/Materials/GDPass.hlsl"
            ENDHLSL
        }
    }
}
