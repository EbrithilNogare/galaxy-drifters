// Sound drawn on the play plane (Core/View/SoundWaves.cs): rings of light that run out from the middle and fade at the edge of the circle where the sound still reaches, with a fine broken line on that edge.
// Lengths are cells: UV runs from -1 to 1 over the quad, _Radius is half its size. Added to what is behind it, no textures, one draw call.
Shader "GD/SoundWaves"
{
    Properties
    {
        _Color ("Colour", Color) = (0.88, 0.91, 1, 1)
        _Radius ("Radius (cells)", Float) = 20
        _Hollow ("Nothing nearer than (cells)", Float) = 3
        _Clock ("Seconds", Float) = 0
        _Speed ("Cells a second, below 0: inward", Float) = 9
        _Gap ("Cells between two waves", Float) = 7
        _Edge ("Brightness of the edge line", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "SoundWaves"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color;
            float _Radius, _Hollow, _Clock, _Speed, _Gap, _Edge;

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
                float d = length(i.uv) * _Radius;
                float inside = 1.0 - smoothstep(_Radius - 0.4, _Radius, d);
                float share = saturate(d / _Radius);
                float turn = atan2(i.uv.y, i.uv.x) * 0.1591549;                    // 0.5 / pi: -0.5 to 0.5 round the circle
                float beat = (d - _Clock * _Speed) / _Gap;
                float w = frac(beat);
                float line1 = smoothstep(0.78, 0.94, w) * (1.0 - smoothstep(0.94, 1.0, w));
                float n = floor(beat);
                float torn = 0.55 + 0.45 * sin((turn * 6.2831853 + n * 1.9) * 3.0);   // each wave is loud in three directions, its own
                float waves = line1 * torn * (1.0 - share) * smoothstep(_Hollow, _Hollow + 2.0, d);
                float dash = smoothstep(0.30, 0.36, abs(frac(turn * 72.0) - 0.5));
                float edge = exp(-abs(d - (_Radius - 0.6)) * 5.0) * dash * _Edge;
                return half4(_Color.rgb * _Color.a * (waves * 0.55 + edge) * inside, 1.0);
            }
            ENDHLSL
        }
    }
}
