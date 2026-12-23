// A ship that hides (the player's cloak (docs/design/08-progress.md → Skills): only its outline is left, a thin light where a face turns away from the camera, with slow bands running along the ship; the rest is nearly
// clear. _Flash goes from 1, just switched, to 0. It writes depth, so the ship's inside does not show through its hull.
Shader "GD/Cloak"
{
    Properties
    {
        _Color ("Colour", Color) = (0.62, 0.55, 1, 1)
        _Flash ("Flash", Float) = 0
        _Clock ("Clock", Float) = 0
        _Strength ("How much of it is seen", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Cloak"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color;
            float _Flash, _Clock, _Strength;

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.world = TransformObjectToWorld(i.pos);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float facing = saturate(abs(mul((float3x3)UNITY_MATRIX_V, n).z));
                float edge = 1.0 - facing;
                float band = smoothstep(0.86, 1.0, sin((i.world.x + i.world.z) * 2.4 - _Clock * 2.2) * 0.5 + 0.5);
                float a = 0.10 + 0.55 * edge * edge + 0.16 * band;
                a = saturate(a + _Flash * 0.7) * _Strength;
                return half4(lerp(_Color.rgb, 1.0, _Flash * 0.6 + band * 0.15), a);
            }
            ENDHLSL
        }
    }
}
