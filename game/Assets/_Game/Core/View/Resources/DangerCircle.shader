// The warning round what is about to burst (Core/View/DangerCircle.cs: an armed mine, a circle of the Tesk): light laid on the plane, added to what is behind it. uv runs over the square in blast radii, so the hard line at 1 is where the blast ends.
// _Left is what is left of the fuse (1 to 0): a second line closes in from the edge to the middle and the red inside it deepens. _Lit is the lamp's blink (0 or 1): a hard flare round the mine, small, never the whole circle.
Shader "GD/DangerCircle"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.1, 0.05, 1)
        _Left ("Fuse left", Float) = 1
        _Lit ("Lamp lit", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DangerCircle"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Left, _Lit;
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

            // a line at radius `at`, `width` radii wide but never under two pixels
            float ring(float d, float at, float width, float px)
            {
                float w = max(width, px * 1.2);
                return 1.0 - smoothstep(w * 0.5, w * 0.5 + px * 1.5, abs(d - at));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = length(i.uv), px = max(fwidth(d), 1e-4);
                float inside = 1.0 - smoothstep(1.0 - px, 1.0 + px, d);
                float gone = 1.0 - _Left;
                float fill = inside * (0.025 + 0.06 * gone) * (0.25 + 0.75 * d * d);
                fill += inside * step(_Left, d) * 0.03;                       // what the closing line has passed
                float light = fill + ring(d, 0.988, 0.02, px) * 0.9 + ring(d, _Left, 0.008, px) * 0.45 * inside;
                float flare = exp(-d * d * 40.0) * 2.2 + exp(-d * d * 7.0) * 0.4;
                light += flare * _Lit;
                return half4(_Color.rgb * light + _Lit * exp(-d * d * 180.0) * 0.8, 1.0);
            }
            ENDHLSL
        }
    }
}
