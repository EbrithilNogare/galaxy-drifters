// Plated hull: panels cut by seams, rivets at the corners, a brightness of its own on every panel, paint that chips off down to bare metal along the edges, or hazard stripes. Panels follow the plane a face looks at.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Panel"
{
    Properties
    {
        _Color ("Paint", Color) = (0.47, 0.49, 0.52, 1)
        _Under ("Metal under the paint", Color) = (0.55, 0.56, 0.58, 1)
        _Stripe ("Stripe colour", Color) = (0.03, 0.03, 0.035, 1)
        _Stripes ("Stripes", Range(0, 1)) = 0
        _Scale ("Panel size", Float) = 1.2
        _SeamW ("Seam width", Range(0.005, 0.2)) = 0.035
        _Seam ("Seam darkening", Range(0, 1)) = 0.55
        _Vary ("Panel variation", Range(0, 0.5)) = 0.1
        _Rivet ("Rivets", Range(0, 1)) = 0.6
        _RivetR ("Rivet size", Range(0.02, 0.15)) = 0.055
        _Scorch ("Scorch", Range(0, 1)) = 0
        _Wear ("Wear", Range(0, 1)) = 0
        _Metal ("Metal", Range(0, 1)) = 0.05
        _Smooth ("Smoothness", Range(0, 1)) = 0.5
        _Bump ("Relief", Range(0, 3)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Under;
            float4 _Stripe;
            float _Stripes;
            float _Scale;
            float _SeamW;
            float _Seam;
            float _Vary;
            float _Rivet;
            float _RivetR;
            float _Scorch;
            float _Wear;
            float _Metal;
            float _Smooth;
            float _Bump;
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
                float2 uv = GDPlane(i.pat, i.nrm) / _Scale;
                float2 cell = floor(uv);
                float2 e = min(frac(uv), 1.0 - frac(uv)) * _Scale;      // distance to the nearest edge on each side, in units
                float d = min(e.x, e.y);
                float seam = 1.0 - smoothstep(_SeamW * 0.35, _SeamW, d);
                float panel = GDHash(float3(cell, GDAxis(i.nrm)));
                float stripe = step(0.5, frac((uv.x + uv.y) * 2.0));
                float3 paint = lerp(_Color.rgb, _Stripe.rgb, stripe * _Stripes);
                paint *= 1.0 + (panel - 0.5) * 2.0 * _Vary;
                float rivet = (1.0 - smoothstep(_RivetR * 0.4, _RivetR, length(e - 0.17))) * _Rivet;
                float wn = GDFbm(i.pat * 2.7);
                float edge = 1.0 - smoothstep(0.0, 0.3, d);
                float chip = saturate((wn + edge * 0.4 * _Wear - (1.05 - _Wear * 0.5)) * 14.0);
                float scratch = GDNoise(i.pat * 11.0);
                float3 col = paint * (1.0 - seam * _Seam);
                col = lerp(col, _Under.rgb * (0.7 + 0.6 * scratch), chip);
                float soot = smoothstep(0.42, 0.8, GDFbm(i.pat * 0.8 + 7.3)) * _Scorch;   // burnt patches, dark and dull
                col *= 1.0 - 0.88 * soot;
                s.albedo = col;
                s.metallic = lerp(_Metal, 0.9, chip);
                s.chips = 1.0 - _Metal;
                s.calm = 1.0 - soot;
                s.smoothness = lerp(lerp(_Smooth, 0.5, chip), 0.2, soot);
                s.normalWS = GDBump(i, (-seam * 0.03 + rivet * 0.025 - chip * 0.008) * _Bump);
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
