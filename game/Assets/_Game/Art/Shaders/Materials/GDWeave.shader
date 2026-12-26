// Woven thread: plain or twill, each thread round across and dipping where it goes under, two thread colours, a sheen at the silhouette. Carbon fibre (glossy) and cloth (matte) are two settings of it.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Weave"
{
    Properties
    {
        _ColorA ("Thread across", Color) = (0.03, 0.03, 0.035, 1)
        _ColorB ("Thread along", Color) = (0.05, 0.05, 0.055, 1)
        [HDR] _Sheen ("Sheen", Color) = (0, 0, 0, 1)
        _Scale ("Threads per unit", Float) = 14
        _Twill ("Twill", Range(0, 1)) = 1
        _Smooth ("Smoothness", Range(0, 1)) = 0.75
        _Gloss ("Clear coat", Range(0, 1)) = 0.5
        _Relief ("Relief", Range(0, 2)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _ColorA;
            float4 _ColorB;
            float4 _Sheen;
            float _Scale;
            float _Twill;
            float _Smooth;
            float _Gloss;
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
                float2 uv = GDPlane(i.pat, i.nrm) * _Scale;
                float2 cell = floor(uv);
                float2 c = 2.0 * frac(uv) - 1.0;
                float period = lerp(2.0, 4.0, _Twill);
                float top = step(frac((cell.x + cell.y) / period), 0.4999);       // 1: the thread across is on top in this cell
                float hh = sqrt(saturate(1.0 - c.y * c.y)) * (1.0 - 0.4 * pow(abs(c.x), 3.0));    // round across, dipping toward its ends
                float hv = sqrt(saturate(1.0 - c.x * c.x)) * (1.0 - 0.4 * pow(abs(c.y), 3.0));
                float h = lerp(hv, hh, top);
                float aa = GDDetail(i, _Scale * 1.5);
                float3 mean = (_ColorA.rgb + _ColorB.rgb) * 0.4;
                float3 col = lerp(_ColorB.rgb, _ColorA.rgb, top) * (0.4 + 0.6 * h);
                s.albedo = lerp(mean, col, aa);
                s.smoothness = _Smooth;
                s.mirror = _Gloss;
                s.calm = 0.5;
                s.rim = _Sheen.rgb;
                s.normalWS = GDBump(i, h * 0.35 / _Scale * _Relief * aa);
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
