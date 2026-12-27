// The dark of the flight between two systems (Features/Jump/View/JumpDark.cs): one triangle over the whole screen, black, as thick as _Dark says. No depth: it covers everything drawn before it.
Shader "GD/JumpDark"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+80" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Dark"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Dark;
            CBUFFER_END

            float4 vert(float3 at : POSITION) : SV_POSITION { return float4(at.x, at.y * _ProjectionParams.x, 0.5, 1.0); }

            half4 frag() : SV_Target { return half4(0, 0, 0, _Dark); }
            ENDHLSL
        }
    }
}
