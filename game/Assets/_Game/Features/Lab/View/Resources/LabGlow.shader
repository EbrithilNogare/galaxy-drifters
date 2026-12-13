// The lights the Lab screen adds to its picture of the ship's lab (Features/Lab/View/LabStage.cs): the dark cover over the empty part of a gas tank, the line of light at the gas level, and the gas lines on the floor that
// light up as gas flows. One flat colour, no lighting. _Src/_Dst pick the blend (opaque or added to what is behind), _Dash > 0 cuts the line into dashes that run along its V.
Shader "GD/LabGlow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Src ("Src", Float) = 1
        _Dst ("Dst", Float) = 0
        _ZWrite ("ZWrite", Float) = 1
        _Dash ("Dashes per unit", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "LabGlow"
            Blend [_Src] [_Dst]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Dash;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half dash = 1.0;
                if (_Dash > 0.0) dash = 0.25 + 0.75 * step(0.45, frac(i.uv.y * _Dash - _Time.y * 1.6));
                return half4(_Color.rgb * dash, 1.0);
            }
            ENDHLSL
        }
    }
}
