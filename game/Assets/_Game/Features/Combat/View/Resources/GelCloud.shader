// The gel an Oolm throws on a place (Features/Combat/View/CombatView.Salvo.cs): a flat jelly of blobs that swell and sink, thick at the rims where two meet, inside a hard red edge that says where it ends.
// uv runs over the sheet in radii. _Left is what is left of its time (1 to 0), _Lit its whole time in seconds, so its clock is the Sim's: it floods out from the middle at the start and is eaten by holes at the end.
Shader "GD/GelCloud"
{
    Properties
    {
        _Color ("Edge", Color) = (1, 0.1, 0.05, 1)
        _Gel ("Gel", Color) = (0.46, 0.68, 0.24, 1)
        _Left ("Time left", Float) = 1
        _Lit ("Seconds it stays", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "GelCloud"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color, _Gel;
                float _Left, _Lit;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float2 seed : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                float3 middle = TransformObjectToWorld(float3(0, 0, 0));
                o.seed = frac(middle.xz * 0.137) * 17.0;   // no two clouds alike
                return o;
            }

            float2 hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.xx + q.yz) * q.zy);
            }

            // the distance to the nearest blob's middle and to the second nearest
            float2 blobs(float2 p, float clock)
            {
                float2 cell = floor(p), f = p - cell;
                float2 near = float2(8, 8);
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 h = hash(cell + float2(x, y));
                        float2 d = float2(x, y) + 0.5 + 0.38 * sin(clock * 1.3 + 6.2832 * h) - f;
                        float l = dot(d, d);
                        near = l < near.x ? float2(l, near.x) : float2(near.x, min(near.y, l));
                    }
                return sqrt(near);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = length(i.uv), px = max(fwidth(d), 1e-4);
                float gone = (1.0 - _Left) * _Lit;                           // seconds since it filled
                float2 b = blobs(i.uv * 2.2 + i.seed, gone);
                float reach = lerp(0.35, 1.0, smoothstep(0.0, 0.35, gone)) - 0.07 * b.x;   // it floods out, its rim lumpy
                float body = 1.0 - smoothstep(reach - 0.05, reach, d);
                float holes = smoothstep(0.0, 0.25, _Left);                  // at the end every blob shrinks to its middle
                body *= 1.0 - smoothstep(0.25 + 0.9 * holes, 0.4 + 0.9 * holes, b.x);
                float seam = 1.0 - smoothstep(0.0, 0.4, b.y - b.x);        // where two blobs meet it is thick
                float shine = smoothstep(0.34, 0.05, length(float2(b.x, b.x * 0.6))) * 0.35;
                float alpha = body * (0.38 + 0.22 * seam);
                float3 rgb = _Gel.rgb * (0.5 + 0.5 * seam + shine) * alpha;
                float w = max(0.018, px * 1.2);
                float edge = (1.0 - smoothstep(w * 0.5, w * 0.5 + px * 1.5, abs(d - 0.985))) * smoothstep(0.0, 0.15, _Left);
                return half4(rgb + _Color.rgb * edge * 0.85, alpha);
            }
            ENDHLSL
        }
    }
}
