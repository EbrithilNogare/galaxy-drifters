// Gem and ice: each facet (a flat face, or a band of a smooth one) has its own depth of colour, the rim is bright, and a face flashes when it mirrors the key light or when the eye passes the right angle.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Crystal"
{
    Properties
    {
        _Light ("Light", Color) = (0.7, 0.9, 1, 1)
        _Deep ("Deep", Color) = (0.05, 0.25, 0.55, 1)
        [HDR] _Glint ("Glint", Color) = (1.5, 1.7, 2, 1)
        _Facets ("Facets", Float) = 3
        _Frost ("Frost", Range(0, 1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Light;
            float4 _Deep;
            float4 _Glint;
            float _Facets;
            float _Frost;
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
                float3 q = floor(i.nrm * _Facets + 0.5);                          // a flat face is one facet
                float fh = GDHash(q + 11.3);
                float ndv = saturate(dot(i.nrmWS, i.viewWS));
                float depth = pow(ndv, 0.7) * 0.75 + fh * 0.25;
                float frost = GDNoise(i.pat * 5.0) * GDDetail(i, 10.0);
                float3 col = lerp(_Light.rgb, _Deep.rgb, depth) * (1.0 - 0.3 * frost * _Frost);
                float3 refl = reflect(-i.viewWS, i.nrmWS);
                float spark = pow(saturate(dot(refl, _GDKeyDir.xyz)), 24.0);
                float twinkle = step(0.84, frac(fh * 7.0 + dot(i.viewWS, float3(1.7, 2.3, 1.1)) * 1.5));
                s.albedo = col;
                s.metallic = 0.1;
                s.smoothness = 0.88 - frost * _Frost * 0.3;
                s.mirror = 0.6;
                s.kind = GD_ROCK;   // a fainter rim: every facet keeps its colour
                s.rim = _Light.rgb * 1.1;
                s.emission = _Glint.rgb * (spark * 2.5 + twinkle * 0.3 * ndv) + col * 0.15;   // a little light comes through the gem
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
