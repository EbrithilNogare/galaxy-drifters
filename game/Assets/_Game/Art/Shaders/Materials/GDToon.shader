// Stylised light, not physical: the sun and the baked shade are cut into a few flat bands from a shadow colour to the paint colour, a hard little highlight, and a rim. Colour comes from the material, so a few of them draw a whole scene.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures, float patterns, no sin of large numbers, fading detail) and the light of GD/Model.
Shader "GD/Mat/Toon"
{
    Properties
    {
        _Color ("Colour", Color) = (0.26, 0.45, 0.5, 1)
        _Shadow ("Shadow", Color) = (0.05, 0.08, 0.16, 1)
        [HDR] _Spec ("Highlight", Color) = (0.5, 0.5, 0.5, 1)
        [HDR] _Rim ("Rim", Color) = (0.3, 0.25, 0.1, 1)
        _Bands ("Bands", Range(1, 6)) = 3
        _Soft ("Edge softness", Range(0.005, 0.5)) = 0.03
        _Gain ("Brightness", Range(0.2, 2)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Shadow;
            float4 _Spec;
            float4 _Rim;
            float _Bands;
            float _Soft;
            float _Gain;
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
            #define GD_CUSTOM_LIGHT
            #include "Assets/_Game/Art/Shaders/Materials/GDCommon.hlsl"


            half3 GDCustomLight(GDSurface s, GDInput i)
            {
                Light sun = GetMainLight();
                float steps = max(_Bands, 1.0);
                float x = (dot(s.normalWS, sun.direction) * 0.5 + 0.5) * steps;
                float band = (floor(x) + smoothstep(0.5 - _Soft, 0.5 + _Soft, frac(x))) / steps;
                float3 tint = sun.color / max(max(sun.color.r, sun.color.g), max(sun.color.b, 0.001));
                float3 col = lerp(_Shadow.rgb, s.albedo, saturate(band)) * tint * _Gain;
                float3 hv = normalize(sun.direction + i.viewWS);
                col += _Spec.rgb * smoothstep(0.965, 0.97, dot(s.normalWS, hv));
                float rim = smoothstep(0.55, 0.6, 1.0 - saturate(dot(s.normalWS, i.viewWS)));
                return col + _Rim.rgb * rim * saturate(band + 0.2);
            }

            GDSurface GDSurf(GDInput i)
            {
                GDSurface s = GDNew(i);
                s.albedo = _Color.rgb;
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
