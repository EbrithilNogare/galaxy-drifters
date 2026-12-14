// Proposals round 4 (pictures only): stylised "matcap" shading. The light comes from a painted ball seen from the camera (warm key top left, cool rim, a small hot highlight), not from the scene's lights.
Shader "GD/R4/Matcap"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Emission ("Glow", Color) = (0, 0, 0, 1)
        _Shine ("Highlight", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _BaseColor, _Emission; float _Shine;
            struct A { float3 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 clip : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; o.clip = TransformObjectToHClip(i.pos); o.n = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(i.n)); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float key = saturate(dot(n, normalize(float3(-0.45, 0.55, 0.7))));
                float body = 0.16 + 0.95 * pow(key, 1.3);
                float rim = pow(saturate(1.0 - n.z), 2.5);
                float spot = pow(key, 28.0) * _Shine;
                float3 c = _BaseColor.rgb * body * float3(1.05, 1.0, 0.94) + rim * float3(0.18, 0.28, 0.45) + spot.xxx + _Emission.rgb;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
