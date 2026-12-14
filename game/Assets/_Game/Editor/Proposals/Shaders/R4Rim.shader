// Proposals round 4 (pictures only): a rim of light on the edges a model turns away from the camera (fresnel), added over the model as a second pass.
Shader "GD/R4/Rim"
{
    Properties
    {
        _Color ("Rim", Color) = (0.55, 0.75, 1, 1)
        _Power ("Tightness", Float) = 3
        _Sun ("Share on the sun side", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 _Color; float _Power, _Sun;
            struct A { float3 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 clip : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos); o.clip = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 v = normalize(GetCameraPositionWS() - i.ws);
                float rim = pow(saturate(1.0 - dot(n, v)), _Power);
                float sun = lerp(1.0 - _Sun, 1.0, saturate(dot(n, GetMainLight().direction) * 0.5 + 0.5));
                return half4(_Color.rgb * rim * sun, 1);
            }
            ENDHLSL
        }
    }
}
