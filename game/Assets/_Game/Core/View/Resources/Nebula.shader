// The painted nebula far behind the stars (Core.View Nebula). Pass "Paint" draws the clouds into a picture once, when a system loads; pass "Sky" lays that picture over the whole screen, first of all things, no depth.
// Like the stars it stands still: the game camera never turns. The colours and places come from data/skies.json.
Shader "GD/Nebula"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Picture", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        ZWrite Off
        ZTest Always
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        ENDHLSL

        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Lens.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.pos = float4(i.pos.x, i.pos.y * _ProjectionParams.x, 0.5, 1.0);
                // the picture covers the screen whatever its shape: a wider or a narrower one cuts its edges off
                o.uv = i.pos.xy;   // the screen point, -1 to 1: the fragment bends it round a black hole before it looks into the picture
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float ratio = (_ScreenParams.x / _ScreenParams.y) * (_MainTex_TexelSize.w / _MainTex_TexelSize.z);
                float2 uv = LensSky(i.uv) * 0.5 * float2(min(1.0, ratio), min(1.0, 1.0 / ratio)) + 0.5;
                return half4(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Paint"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            float4 _Space, _Colour0, _Colour1, _Colour2, _Cloud0, _Cloud1, _Cloud2;   // a cloud: its place from the left and the top (0 to 1), size, strength
            float4 _Form0, _Form1, _Form2;   // how much longer than wide, turn, thickness of a hollow shell (0: filled), threads
            float _Dust, _Aspect, _Seed, _Grain;

            Varyings vert(Attributes i) { Varyings o; o.pos = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; return o; }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.71, 0.113, 0.419));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0, part = 0.5;
                [unroll] for (int i = 0; i < 6; i++) { sum += part * Noise(float3(p, i * 1.7)); p = p * 2.03 + 11.3; part *= 0.55; }
                return sum * 0.93;
            }

            float3 Cloud(float3 colour, float4 cloud, float4 form, float seed, float2 uv, float2 p, float2 bend, float mist, float ridge)
            {
                float2 way = float2((uv.x - cloud.x) * _Aspect, 1.0 - uv.y - cloud.y);
                float s, c;
                sincos(form.y, s, c);
                float far = length(float2((way.x * c + way.y * s) / form.x, way.y * c - way.x * s)) / cloud.z;
                if (form.z > 0.0) far = (far - 1.0 + (mist - 0.5) * _Dust * 0.6) / form.z;   // a shell: strongest at its size, torn as much as the sky is dusty
                float here = exp(-far * far), grain = Fbm(p * 1.3 + seed + bend);
                float gas = smoothstep(0.34, 0.82, mist * 0.6 + grain * 0.5) + pow(ridge, 6.0) * smoothstep(0.35, 0.7, grain) * 0.45;
                float thread = (pow(ridge, 14.0) + pow(1.0 - abs(grain * 2.0 - 1.0), 14.0) * 0.7) * 0.9 + gas * 0.18;
                return colour * cloud.w * here * lerp(gas, thread, form.w);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float turnS, turnC;
                sincos(_Seed, turnS, turnC);   // each sky has its noise turned another way: its grid never lies along the screen
                float2 uv = i.uv, p = float2(uv.x * _Aspect, 1.0 - uv.y) * 3.0 * _Grain;
                p = float2(p.x * turnC + p.y * turnS, p.y * turnC - p.x * turnS) + _Seed;
                float2 bend = float2(Fbm(p + float2(3.1, 1.7)), Fbm(p + float2(8.3, 2.8))) - 0.5;
                float mist = Fbm(p + bend * 2.6), ridge = 1.0 - abs(Fbm(p * 1.7 + bend.yx * 3.0) * 2.0 - 1.0);
                float3 sky = _Space.rgb + Cloud(_Colour0.rgb, _Cloud0, _Form0, 0.0, uv, p, bend, mist, ridge) + Cloud(_Colour1.rgb, _Cloud1, _Form1, 5.0, uv, p, bend, mist, ridge)
                    + Cloud(_Colour2.rgb, _Cloud2, _Form2, 10.0, uv, p, bend, mist, ridge);
                return float4(lerp(sky, _Space.rgb, smoothstep(0.5, 0.74, Fbm(p * 2.1 + bend * 2.0)) * _Dust), 1.0);   // dark lanes through the clouds
            }
            ENDHLSL
        }
    }
}
