// The hologram over the holo table of the Missions screen (Features/Missions/View/HoloTable.cs): flat light without lighting, laid over what is behind it. The vertex alpha shapes it (a disc brighter at its rim,
// a cone that fades), _Color gives the hue. _Add 1 adds the light to what is behind, 0 covers it (both see-through by alpha). _Dash > 0 cuts a line into dashes along its V (one cycle per unit of V times _Dash)
// that run at _Speed cycles a second. _Glow 1 makes a soft round spot from the UVs (0..1 across).
Shader "GD/HoloTable"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Add ("Added to what is behind", Float) = 1
        _Dash ("Dashes per unit", Float) = 0
        _Speed ("Dashes a second", Float) = 0
        _Glow ("Round glow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "HoloTable"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Add;
                float _Dash;
                float _Speed;
                half _Glow;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                o.colour = i.colour;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half a = _Color.a * i.colour.a;
                if (_Dash > 0.0) a *= step(frac(i.uv.y * _Dash - _Time.y * _Speed), 0.58);
                if (_Glow > 0.5) { half r = saturate(1.0 - length(i.uv * 2.0 - 1.0)); a *= r * r; }
                return half4(_Color.rgb * a, a * (1.0 - _Add));
            }
            ENDHLSL
        }
    }
}
