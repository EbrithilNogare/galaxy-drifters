// A laser beam (Features/Combat/View): a flat ribbon from the gun to the target. The middle is a bright core, round it a soft glow that fades toward the edges, and it
// swells in from the gun over _Grow (0 to 1 of the length) and flickers with _Flicker. UV: x runs across the ribbon from -1 to 1, y along it from 0 (the gun) to 1.
// Added to what is behind it, one colour for the glow and one for the core (nearly white), so it works on space and over ships alike; no textures, one draw call a beam. With _Horn above 0 it is the sound of an Umbra horn instead: arcs that run to the target.
// _ZTest: 4 (LEqual) hides it behind hulls that are nearer the camera (an NPC's beam), 8 (Always) draws it over every ship and rock (the player's own beam, decisions 2026-12-15).
Shader "GD/BeamLine"
{
    Properties
    {
        _Color ("Glow", Color) = (0.3, 0.8, 1, 1)
        _Core ("Core", Color) = (1, 1, 1, 1)
        _CoreW ("Core width (share of the ribbon)", Float) = 0.2
        _Flicker ("Flicker (brightness)", Float) = 1
        _Grow ("Grow (share of the length lit)", Float) = 1
        _Horn ("Length in cells of a horn's sound, 0: a beam", Float) = 0
        _Clock ("Seconds", Float) = 0
        _Shape ("Shape: 0 line, 1 needles, 2 three lines, 3 string, 4 rings", Float) = 0
        _Size ("Half width and length in cells", Vector) = (0.5, 10, 0, 0)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+2" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "BeamLine"
            Blend One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color;
            half4 _Core;
            float _CoreW, _Flicker, _Grow, _Horn, _Clock, _Shape;
            float4 _Size;

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                return o;
            }

            /// How far (in cells) a point of the ribbon is from the nearest stroke of the beam's shape: p.x across, p.y along, in cells; r is the ribbon's half width.
            float stroke(float2 p, float r)
            {
                if (_Shape < 1.5)   // needles: three lanes of darts
                {
                    float d = 1e3;
                    for (int k = -1; k <= 1; k++)
                    {
                        float s = frac((p.y - _Clock * 9.0) / 1.15 + k * 0.333) * 1.15 - 0.575;
                        d = min(d, length(float2(p.x - k * r * 0.44, max(abs(s) - 0.32, 0.0))));
                    }
                    return d;
                }
                if (_Shape < 2.5) return abs(abs(abs(p.x) - r * 0.25) - r * 0.25);   // three lines: 0 and half the half width to each side
                if (_Shape < 3.5)   // a plucked string: its two outermost places and the string between them
                {
                    float n = max(2.0, round(_Size.y / 1.7)), k = 3.14159 * n / _Size.y, a = r * 0.34, c = cos(_Clock * 34.0);
                    float y = a * sin(k * p.y), lean = a * k * cos(k * p.y);
                    float still = abs(abs(p.x) - abs(y)) / sqrt(1.0 + lean * lean) * 1.5;       // drawn thinner
                    return min(still, abs(p.x - y * c) / sqrt(1.0 + lean * lean * c * c));
                }
                float s = (frac((p.y + _Clock * 7.0) / 0.5) - 0.5) * 0.5, big = r * (0.42 + 0.16 * sin(p.y * 1.4 + _Clock * 9.0));   // rings, on their way back to the gun
                float2 q = float2(p.x, s / 0.3);
                float away = length(q);
                return abs(away - big) * away / max(length(float2(q.x, q.y / 0.3)), 0.001);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float across = abs(i.uv.x);
                float along = i.uv.y;
                float core = pow(saturate(1.0 - across / max(_CoreW, 0.01)), 1.4);
                float glow = pow(saturate(1.0 - across), 2.4) * 0.55;
                float reach = 1.0 - smoothstep(_Grow - 0.12, _Grow, along);      // the front of a beam that is still growing
                float tail = smoothstep(0.0, 0.03, along) * (1.0 - smoothstep(0.97, 1.0, along));   // soft ends
                if (_Horn > 0.0)   // sound: arcs that leave the horn, bend forward and widen on the way
                {
                    float open = 0.3 + 0.7 * smoothstep(0.0, 0.6, along);
                    float side = across / open;
                    float w = frac((along * _Horn + side * side * 1.1) / 1.7 - _Clock * 9.0);
                    float arc = smoothstep(0.35, 0.8, w) * (1.0 - smoothstep(0.8, 1.0, w)) * (1.0 - smoothstep(0.75, 1.0, side));
                    float haze = pow(saturate(1.0 - side), 2.0) * 0.16;
                    return half4((_Color.rgb * (arc * 0.8 + haze) + _Core.rgb * arc * 0.25 * (1.0 - side)) * reach * tail * _Flicker, 1.0);
                }
                if (_Shape > 0.5)
                {
                    float2 p = float2(i.uv.x * _Size.x, along * _Size.y);
                    float thin = 0.045 * sqrt(_Size.x / 0.475), pixel = fwidth(p.x) + fwidth(p.y) * 0.3;   // never thinner than a pixel: a far beam does not break up
                    float d = stroke(p, _Size.x), w = max(thin, pixel * 0.9);
                    core = pow(saturate(1.0 - d / (w * 1.5)), 1.2);
                    glow = pow(saturate(1.0 - d / (w * 5.0)), 2.0) * 0.6 + pow(saturate(1.0 - across), 2.0) * 0.1;
                }
                float3 rgb = (_Color.rgb * glow + _Core.rgb * core) * reach * tail * _Flicker;
                return half4(rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
