// A dark plate with traces: every cell has one of two curved elbows, so the traces join into long winding lines; some cells carry a light that runs along them.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Circuit"
{
    Properties
    {
        _Base ("Plate", Color) = (0.05, 0.06, 0.07, 1)
        [HDR] _Glow ("Trace light", Color) = (0.1, 1.6, 1.8, 1)
        _Scale ("Cells per unit", Float) = 2.2
        _Trace ("Trace width", Range(0.02, 0.3)) = 0.12
        _Lines ("Traces", Range(0, 1)) = 1
        _Pads ("Cells with pads", Range(0, 1)) = 0.3
        _PadSize ("Pad size", Range(0.5, 3)) = 1
        _Density ("Lit cells", Range(0, 1)) = 0.45
        _Idle ("Unlit traces", Range(0, 1)) = 0.22
        _Speed ("Speed", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Base;
            float4 _Glow;
            float _Scale;
            float _Trace;
            float _Lines;
            float _Pads;
            float _PadSize;
            float _Density;
            float _Idle;
            float _Speed;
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
                float2 f = frac(uv);
                float ax = GDAxis(i.nrm);
                float h = GDHash(float3(cell, ax));
                f.x = h > 0.5 ? 1.0 - f.x : f.x;                                  // one of the two elbows
                float d = abs(min(length(f), length(f - 1.0)) - 0.5);             // distance to the nearer quarter circle, in cells
                float w = _Trace * 0.5;
                float trace = (1.0 - smoothstep(w * 0.6, w, d)) * _Lines;
                float via = 1.0 - smoothstep(w * 1.3 * _PadSize, w * 2.1 * _PadSize, min(min(length(f - float2(0.5, 0.0)), length(f - float2(0.5, 1.0))), min(length(f - float2(0.0, 0.5)), length(f - float2(1.0, 0.5)))));
                trace = max(trace, via * step(1.0 - _Pads, GDHash(float3(cell + 5.3, ax))));
                trace *= lerp(0.35, 1.0, GDDetail(i, _Scale * 3.0));              // finer than a pixel: fades into the plate
                float lit = step(1.0 - _Density, GDHash(float3(cell + 31.7, ax)));
                float turn = frac(_Time.y * _Speed * 0.159155) * 6.28318;
                float pulse = pow(0.5 + 0.5 * sin(turn - (f.x + f.y) * 6.28318 + h * 6.28318), 5.0);
                s.albedo = _Base.rgb * (0.8 + 0.4 * GDNoise(i.pat * 4.0));
                s.metallic = 0.6;
                s.smoothness = 0.55;
                s.mirror = 0.25;
                s.calm = 0.4;
                s.emission = _Glow.rgb * _GDLine.w * (trace * (_Idle + lit * pulse * 2.0));
                s.normalWS = GDBump(i, -trace * 0.012);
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
