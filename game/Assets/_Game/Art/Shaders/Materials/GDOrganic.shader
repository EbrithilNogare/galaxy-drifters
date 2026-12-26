// Grown stone, as in a Gaudi tower: flutes that wander (the coordinates are warped by noise), lumps swelling between them, a dark groove, a stain of patina, soft warm light in the shade.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Organic"
{
    Properties
    {
        _Stone ("Stone", Color) = (0.78, 0.72, 0.6, 1)
        _Groove ("Groove", Color) = (0.2, 0.17, 0.13, 1)
        _Patina ("Patina (alpha: how much)", Color) = (0.36, 0.42, 0.34, 0.6)
        [HDR] _Warm ("Warm shade", Color) = (0.08, 0.05, 0.03, 1)
        _Scale ("Shape size per unit", Float) = 0.8
        _Ribs ("Flutes per shape", Float) = 2
        _Warp ("Wandering", Range(0, 4)) = 2.6
        _Smooth ("Smoothness", Range(0, 1)) = 0.22
        _Relief ("Relief", Range(0, 3)) = 1.6
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Stone;
            float4 _Groove;
            float4 _Patina;
            float4 _Warm;
            float _Scale;
            float _Ribs;
            float _Warp;
            float _Smooth;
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
                float3 p = i.pat * _Scale;
                float3 warp = float3(GDNoise(p * 0.7), GDNoise(p * 0.7 + 5.2), GDNoise(p * 0.7 + 9.1)) - 0.5;
                float3 q = p + warp * _Warp;
                float wave = abs(frac((q.x + q.z * 0.6) * _Ribs) * 2.0 - 1.0);     // a triangle wave across the flutes
                float rib = wave * wave * (3.0 - 2.0 * wave);
                float lump = GDFbm(q * 1.6);
                float fine = GDNoise(i.pat * 7.0) * GDDetail(i, 7.0);
                float3 col = lerp(_Groove.rgb, _Stone.rgb, saturate(0.5 + rib * 0.25 + lump * 0.35));
                col = lerp(col, _Patina.rgb, smoothstep(0.55, 0.85, GDFbm(p * 0.5 + 11.0)) * _Patina.a);
                s.albedo = col * (0.9 + 0.2 * fine);
                s.smoothness = _Smooth;
                s.kind = GD_ROCK;
                s.rim = _Warm.rgb;
                s.normalWS = GDBump(i, (rib * 0.35 + lump * 0.35 + fine * 0.02) * _Relief);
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
