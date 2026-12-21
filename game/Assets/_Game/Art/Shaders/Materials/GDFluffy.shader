// Wool and fur without extra geometry: clumps of fibre (three scales of noise, the finest fading out by its size on screen), a soft uneven surface, no shine at all, and fuzz that catches the light at the silhouette and toward the sun.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures, float patterns, no sin of large numbers, fading detail) and the light of GD/Model.
Shader "GD/Mat/Fluffy"
{
    Properties
    {
        _Color ("Wool", Color) = (0.6, 0.55, 0.46, 1)
        [HDR] _Fuzz ("Fuzz at the edge", Color) = (0.6, 0.57, 0.5, 1)
        _Scale ("Clumps per unit", Float) = 3.5
        _Relief ("Relief", Range(0, 3)) = 1.2
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Fuzz;
            float _Scale;
            float _Relief;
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
                float clump = GDNoise(i.pat * _Scale);
                float tuft = GDNoise(i.pat * _Scale * 3.1 + 4.0);
                float hair = GDNoise(i.pat * _Scale * 9.0 + 9.0) * GDDetail(i, _Scale * 9.0);
                float curl = clump * 0.5 + tuft * 0.35 + hair * 0.3;
                Light sun = GetMainLight();
                float lit = saturate(dot(i.nrmWS, sun.direction) * 0.5 + 0.5);
                s.albedo = _Color.rgb * (0.78 + 0.4 * curl);
                s.smoothness = 0.04;
                s.rim = _Fuzz.rgb * (0.4 + 0.6 * lit) * 1.6;
                s.normalWS = GDBump(i, curl * 0.1 * _Relief);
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
