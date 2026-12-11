// The glow round a sun (Features/Sol/View/BackdropView.cs): a square facing the camera whose light falls off from the middle in a few flat
// steps (like the pixel art), added to what is behind it. Drawn after the opaque things with the depth test on, so stations and ships cover it.
Shader "GD/Glow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.85, 0.5, 1)
        _Steps ("Steps", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color;
            float _Steps;

            struct Attributes
            {
                float3 pos : POSITION;
                float2 uv : TEXCOORD0;   // -1 to 1 across the square
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = saturate(1.0 - length(i.uv));
                float a = floor(r * r * _Steps + 0.5) / _Steps;   // flat steps, brightest in the middle
                return half4(_Color.rgb * a, 1.0);
            }
            ENDHLSL
        }
    }
}
