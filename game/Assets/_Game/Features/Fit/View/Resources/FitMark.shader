// The marks the Fit screen lays on its 3D picture of the ship (Features/Fit/View/FitMarks.cs): the edges and the fill of the grid cells, engine tiles and laser slots, lit where a module in hand fits,
// green where it would snap, red where it cannot go. One flat colour with its alpha, no lighting; drawn over the deck it lies on, or (_ZTest 8) over everything, so a lit place shows through a module standing on it.
Shader "GD/FitMark"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "FitMark"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; half4 colour : COLOR; };   // a mark's mesh always has colours: white, or the fading edge of a frame's glow
            struct Varyings { float4 clip : SV_POSITION; half fade : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.fade = i.colour.a;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(_Color.rgb, _Color.a * i.fade);
            }
            ENDHLSL
        }
    }
}
