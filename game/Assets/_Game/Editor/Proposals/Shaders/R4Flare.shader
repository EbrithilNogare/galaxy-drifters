// Proposals round 4 (pictures only): a soft round flash of light on a quad that faces the camera (a muzzle flash, an impact), added to what is behind it.
Shader "GD/R4/Flare"
{
    Properties
    {
        _Color ("Colour", Color) = (0.4, 0.8, 1, 1)
        _ZTest ("Depth test", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Color;
            struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.clip = TransformObjectToHClip(i.pos); o.uv = i.uv * 2.0 - 1.0; return o; }
            half4 frag(V i) : SV_Target
            {
                float d = length(i.uv);
                float core = pow(saturate(1.0 - d * 3.0), 2.0);
                float glow = pow(saturate(1.0 - d), 3.0) * 0.6;
                return half4(_Color.rgb * glow + core.xxx, 1);
            }
            ENDHLSL
        }
    }
}
