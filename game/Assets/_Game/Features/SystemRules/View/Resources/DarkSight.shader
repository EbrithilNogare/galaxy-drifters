// The short sight of a dark system: black space fog that closes in round the middle of the screen (DarkSight.cs). Lengths are shares of the screen's width.
Shader "GD/DarkSight"
{
    Properties { [HideInInspector] _MainTex ("Unused", 2D) = "white" {} _Clear ("Clear up to", Float) = .06 _Dark ("Black from", Float) = .31 _Tall ("Height / width", Float) = .56 _Past ("Flown past", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Clear, _Dark, _Tall; float4 _Past;
            struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.pos = TransformObjectToHClip(i.pos); o.uv = i.uv; return o; }

            // smooth noise, 0 to 1, the same again every 256
            float dots(float2 c) { c = fmod(c + 512.0, 256.0); float3 q = frac(float3(c.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float noise(float2 p)
            {
                float2 c = floor(p), f = p - c; f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(dots(c), dots(c + float2(1, 0)), f.x), lerp(dots(c + float2(0, 1)), dots(c + 1.0), f.x), f.y);
            }

            half4 frag(V i) : SV_Target
            {
                float2 p = (i.uv - .5) * float2(1.0, _Tall);
                float far = saturate((length(p) - _Clear) / max(1e-4, _Dark - _Clear));   // 0 clear, 1 nothing left
                if (far >= 1.0) return half4(0, 0, 0, 1);                                    // most of the screen, and it costs nothing
                float2 q = p * 11.0 + _Past.xy, drift = _Time.y * float2(.035, .02);
                float2 bend = float2(noise(q * .5 + drift), noise(q * .5 + 31.0 - drift)) - .5;   // bends the wisps, so they curl instead of lying in a grid
                q += bend * 1.3;
                float wisps = noise(q + drift) * .5 + noise(q * 2.0 - drift * 1.7) * .28 + noise(q * 4.0 + drift) * .15 + noise(q * 8.0) * .07;
                float mid = 4.0 * far * (1.0 - far);                                         // 1 in the middle of the fade, 0 at both ends: they stay exact
                float t = saturate(far + (wisps - .5) * .75 * mid);
                float a = t * t * (3.0 - 2.0 * t);
                half3 colour = half3(.013, .016, .031) * smoothstep(.3, .8, wisps) * mid * (1.0 - far) * 1.6;   // what little light the fog itself holds
                a += (dots(floor(i.pos.xy)) - .5) / 255.0;                                  // no rings in a dark gradient
                return half4(colour, saturate(a));
            }
            ENDHLSL
        }
    }
}
