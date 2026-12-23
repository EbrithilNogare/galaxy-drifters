// The gel round an Oolm ship (docs/design/04-combat-death.md, Gel): a faceted jelly that wobbles, nearly clear where you look through it and bright at its rim. _Share (1 to 0) is how much is left: holes with a
// lit edge open in it as it shrinks and close as it grows. _Clock runs the wobble, _Seed makes two ships differ.
Shader "GD/Gel"
{
    Properties
    {
        _Color ("Jelly", Color) = (0.62, 0.86, 0.34, 1)
        _Deep ("Jelly in its depth", Color) = (0.10, 0.42, 0.24, 1)
        _Share ("How much is left", Range(0, 1)) = 1
        _Clock ("Clock", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Gel"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color, _Deep;
            float _Share, _Clock, _Seed;

            struct Attributes { float3 pos : POSITION; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 ball : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float t = _Clock * 1.9 + _Seed;
                float wave = sin(i.pos.x * 4.0 + t) + sin(i.pos.z * 5.0 - t * 1.3) + sin(i.pos.y * 6.0 + t * 0.7);
                float3 p = i.pos * (0.9 + 0.12 * _Share + 0.028 * wave);
                o.world = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.world);
                o.ball = i.pos;
                return o;
            }

            // smooth bumps over the ball, about 0 to 1
            float bumps(float3 p)
            {
                p = p * 3.1 + _Seed;
                float a = sin(p.x * 1.7 + sin(p.y * 1.3)) + sin(p.y * 2.1 + sin(p.z * 1.9)) + sin(p.z * 1.5 + sin(p.x * 2.3));
                return saturate(a / 5.0 + 0.5);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float left = _Share * 1.12 - bumps(normalize(i.ball));   // below 0: a hole
                clip(left);
                float3 n = normalize(cross(ddy(i.world), ddx(i.world)));   // one normal a facet, as every model here
                float3 eye = normalize(GetWorldSpaceViewDir(i.world));
                n *= sign(dot(n, eye) + 1e-5);
                float facing = saturate(dot(n, eye));
                float rim = pow(1.0 - facing, 2.0);
                float shine = pow(saturate(dot(reflect(-eye, n), normalize(float3(-0.45, 0.8, 0.35)))), 18.0);
                float lip = (1.0 - smoothstep(0.0, 0.07, left)) * step(_Share, 0.985);
                half3 c = lerp(_Deep.rgb, _Color.rgb, 0.25 + 0.75 * rim);
                float a = 0.16 + 0.50 * rim + 0.35 * lip;
                half3 lit = c * a + _Color.rgb * (0.35 * shine + 0.55 * lip);
                return half4(lit, saturate(a));
            }
            ENDHLSL
        }
    }
}
