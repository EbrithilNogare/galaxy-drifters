// The short sight of a dark system: black space fog that closes in round the middle of the screen (DarkSight.cs). Lengths are shares of the screen's width.
// What shows in the dark itself (Core.View's DarkMarks) lies in the world: each pixel looks up its place on the mark's own plane, so a mark never swims against the thing it belongs to.
Shader "GD/DarkSight"
{
    Properties { [HideInInspector] _MainTex ("Unused", 2D) = "white" {} _Clear ("Clear up to", Float) = .06 _Dark ("Black from", Float) = .31 _Tall ("Height / width", Float) = .56 _Past ("Flown past", Vector) = (0,0,0,0) _Marks ("Marks in the dark", Float) = 0 _Clock ("Seconds", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            Blend One OneMinusSrcAlpha   // the colour comes multiplied: a ripple is light on top of the dark
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define MOST 20
            float _Clear, _Dark, _Tall, _Marks, _Clock; float4 _Past, _Eye, _Ahead, _Right, _Up;
            float4 _MarkAt[MOST], _MarkWay[MOST], _MarkTint[MOST];   // place and reach; velocity, rhythm and kind; colour and strength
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

            // Rings that something leaves behind as it moves: each was a point where it was then, and widens. They come and go softly.
            half ripple(float2 at, float d, float reach, float2 way, float beat)
            {
                half sum = 0;
                for (int n = 0; n < 5; n++)
                {
                    float age = frac(_Clock * .16 + beat + n * .2);                          // 0 to 1 in six seconds, five at a time
                    float2 from = at + way * age * 2.2;                                      // where it was when this ring began
                    float r = length(from) + (noise(from * .16 + beat * 9.0) - .5) * 5.0 * age, wide = age * reach;
                    if (abs(r - wide) > 5.0) continue;
                    float ring = exp(-abs(r - wide) * (2.4 - 1.7 * age));                    // a thin line that blurs as it widens
                    float torn = smoothstep(.22, .8, noise(from * .3 + n * 17.0 + beat * 31.0)) * 1.5;      // broken here and there: never a drawn circle
                    sum += ring * torn * smoothstep(.02, .3, age) * (1 - age) * (1 - age) * 1.9;
                }
                return sum * smoothstep(reach, reach * .7, d);
            }

            half4 frag(V i) : SV_Target
            {
                half3 light = 0;
                float thin = 1, thick = 0;
                if (_Marks > .5)
                {
                    float2 ndc = i.uv * 2.0 - 1.0;
                    float3 ray = _Ahead.xyz + _Right.xyz * ndc.x + _Up.xyz * ndc.y;
                    for (int k = 0; k < MOST; k++)
                    {
                        if (k >= (int)(_Marks + .5)) break;
                        float4 m = _MarkAt[k], w = _MarkWay[k], c = _MarkTint[k];
                        float2 off = _Eye.xz + ray.xz * ((m.y - _Eye.y) / min(ray.y, -1e-3)) - m.xz;
                        float d = length(off);
                        if (d >= m.w) continue;
                        if (w.w > 1.5) thick = max(thick, c.a * smoothstep(m.w, m.w * .35, d + (noise(off * .35 + w.z * 19.0 + _Clock * .3) - .5) * m.w * .5));
                        else if (w.w > .5) thin *= 1 - c.a * smoothstep(m.w, m.w * .5, d);
                        else light += c.rgb * (c.a * ripple(off, d, m.w, w.xy, w.z));
                    }
                }
                float2 p = (i.uv - .5) * float2(1.0, _Tall);
                float far = saturate((length(p) - _Clear) / max(1e-4, _Dark - _Clear));   // 0 clear, 1 nothing left
                if (far >= 1.0) return half4(light, max(thin, thick));                       // most of the screen, and it costs nothing
                float2 q = p * 11.0 + _Past.xy, drift = _Time.y * float2(.035, .02);
                float2 bend = float2(noise(q * .5 + drift), noise(q * .5 + 31.0 - drift)) - .5;   // bends the wisps, so they curl instead of lying in a grid
                q += bend * 1.3;
                float wisps = noise(q + drift) * .5 + noise(q * 2.0 - drift * 1.7) * .28 + noise(q * 4.0 + drift) * .15 + noise(q * 8.0) * .07;
                float mid = 4.0 * far * (1.0 - far);                                         // 1 in the middle of the fade, 0 at both ends: they stay exact
                float t = saturate(far + (wisps - .5) * .75 * mid);
                float a = t * t * (3.0 - 2.0 * t);
                half3 colour = half3(.013, .016, .031) * smoothstep(.3, .8, wisps) * mid * (1.0 - far) * 1.6;   // what little light the fog itself holds
                a += (dots(floor(i.pos.xy)) - .5) / 255.0;                                  // no rings in a dark gradient
                a = max(saturate(a) * thin, thick);
                return half4(colour * a + light, a);
            }
            ENDHLSL
        }
    }
}
