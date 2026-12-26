// A building at night: a dark facade cut into rows of windows, some lit warm, white or cool, none on a roof. Fine rows fade into the wall by their size on screen.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Windows"
{
    Properties
    {
        _Facade ("Facade", Color) = (0.17, 0.18, 0.21, 1)
        _Glass ("Dark glass", Color) = (0.02, 0.03, 0.05, 1)
        [HDR] _Warm ("Warm light", Color) = (2.4, 1.7, 0.8, 1)
        [HDR] _White ("White light", Color) = (2, 2, 2.1, 1)
        [HDR] _Cool ("Cool light", Color) = (0.8, 1.4, 2.2, 1)
        _Scale ("Windows per unit", Float) = 1.4
        _Size ("Window size", Range(0.3, 0.95)) = 0.65
        _Lit ("Lit share", Range(0, 1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Facade;
            float4 _Glass;
            float4 _Warm;
            float4 _White;
            float4 _Cool;
            float _Scale;
            float _Size;
            float _Lit;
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
                float2 uv = GDPlane(i.pat, i.nrm) * _Scale;       // on a wall the second coordinate is up
                float2 cell = floor(uv);
                float2 d = abs(frac(uv) - 0.5) * 2.0;             // 0 in the middle of the cell, 1 on its edge
                float walls = 1.0 - smoothstep(0.6, 0.85, abs(i.nrm.y));
                float win = (1.0 - smoothstep(_Size - 0.08, _Size, d.x)) * (1.0 - smoothstep(_Size * 0.8 - 0.08, _Size * 0.8, d.y));
                win *= walls * lerp(0.0, 1.0, GDDetail(i, _Scale * 2.0));
                float h = GDHash(float3(cell, GDAxis(i.nrm)));
                float lit = step(1.0 - _Lit, h);
                float kind = GDHash(float3(cell + 17.0, 3.0));
                float3 lamp = kind < 0.6 ? _Warm.rgb : (kind < 0.85 ? _White.rgb : _Cool.rgb);
                s.albedo = lerp(_Facade.rgb * (0.8 + 0.4 * GDNoise(i.pat * 3.0)), _Glass.rgb, win);
                s.smoothness = lerp(0.2, 0.85, win);
                s.mirror = win * 0.6;
                s.emission = lamp * _GDLine.w * (win * lit * (0.7 + 0.6 * frac(h * 13.7)));
                s.normalWS = GDBump(i, -win * 0.02);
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
