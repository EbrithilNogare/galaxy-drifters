// Proposals round 4 (pictures only): what a bake of ambient occlusion into vertex colours would do, multiplied over the model: low parts of a model and faces turned down are darker.
Shader "GD/R4/Shade"
{
    Properties
    {
        _MinY ("Model bottom (world y)", Float) = 0
        _MaxY ("Model top (world y)", Float) = 1
        _Low ("Brightness at the bottom", Float) = 0.35
        _Down ("Brightness of faces turned down", Float) = 0.55
        _Cool ("Tint of the dark", Color) = (0.75, 0.82, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _MinY, _MaxY, _Low, _Down; half4 _Cool;
            struct A { float3 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 clip : SV_POSITION; float h : TEXCOORD0; float up : TEXCOORD1; };
            V vert(A i)
            {
                V o; o.clip = TransformObjectToHClip(i.pos);
                o.h = saturate((TransformObjectToWorld(i.pos).y - _MinY) / max(1e-3, _MaxY - _MinY));
                o.up = TransformObjectToWorldNormal(i.n).y;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float k = lerp(_Low, 1.0, pow(i.h, 1.6)) * lerp(_Down, 1.0, saturate(i.up * 0.5 + 0.5));
                return half4(lerp(_Cool.rgb * k, 1.0.xxx, k), 1);
            }
            ENDHLSL
        }
    }
}
