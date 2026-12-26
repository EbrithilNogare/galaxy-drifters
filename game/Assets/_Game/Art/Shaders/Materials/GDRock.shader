// Stone and corroded stuff: two colours mixed by layered noise, grit, relief, optional thin veins that may glow, and a different metal amount in each colour (rust: soft orange over hard steel).
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Rock"
{
    Properties
    {
        _ColorA ("Colour A", Color) = (0.2, 0.2, 0.22, 1)
        _ColorB ("Colour B", Color) = (0.1, 0.1, 0.12, 1)
        _MetalA ("Metal in A", Range(0, 1)) = 0
        _MetalB ("Metal in B", Range(0, 1)) = 0
        _Smooth ("Smoothness", Range(0, 1)) = 0.12
        _Scale ("Noise per unit", Float) = 0.9
        _Contrast ("Edge between A and B", Range(0.02, 0.5)) = 0.25
        _Bump ("Relief", Range(0, 3)) = 1
        _Accent ("Vein colour", Color) = (0.2, 0.9, 1, 1)
        _Vein ("Veins", Range(0, 1)) = 0
        _VeinW ("Vein width", Range(0.005, 0.2)) = 0.04
        _VeinGlow ("Vein glow", Range(0, 8)) = 0
        _VeinMetal ("Vein metal", Range(0, 1)) = 0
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
            float _MetalA;
            float _MetalB;
            float _Smooth;
            float _Scale;
            float _Contrast;
            float _Bump;
            float4 _Accent;
            float _Vein;
            float _VeinW;
            float _VeinGlow;
            float _VeinMetal;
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
                float3 p = i.pat * _Scale;
                float big = GDFbm(p);
                float fine = GDNoise(p * 6.0);
                float grit = GDNoise(p * 29.0) * GDDetail(i, _Scale * 29.0);
                float m = smoothstep(0.5 - _Contrast, 0.5 + _Contrast, big * 0.75 + fine * 0.25);
                float3 col = lerp(_ColorA.rgb, _ColorB.rgb, m) * (0.82 + 0.36 * fine) * (0.92 + 0.16 * grit);
                float r = 1.0 - abs(GDNoise(p * 0.7 + 3.3) * 2.0 - 1.0);       // 1 along thin lines
                float vein = smoothstep(1.0 - _VeinW, 1.0 - _VeinW * 0.35, r) * _Vein;
                col = lerp(col, _Accent.rgb, vein);
                s.albedo = col;
                s.kind = GD_ROCK;
                s.metallic = lerp(lerp(_MetalA, _MetalB, m), 0.85, vein * _VeinMetal);
                s.smoothness = _Smooth + vein * 0.2;
                s.emission = _Accent.rgb * (_VeinGlow * vein);
                s.normalWS = GDBump(i, (big * 0.2 + fine * 0.05 + grit * 0.012 - vein * 0.01) * _Bump);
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
