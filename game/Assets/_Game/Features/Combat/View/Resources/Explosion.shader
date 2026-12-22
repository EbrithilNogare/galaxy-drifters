// A bursting ship (Features/Combat/View/Explosions.cs): smoke, fire and the shock disc, all quads of one dynamic mesh, drawn in the mesh's order.
// COLOR = the colour and how much of it is left, UV = the quad's corner from 0 to 1, NORMAL.x = the kind (0 smoke: covers what is behind it, 1 glow: added, 2 ring: added),
// NORMAL.y = its own seed, NORMAL.z = a ring's half width as a share of its radius.
Shader "GD/Explosion"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+3" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Explosion"
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float3 kind : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformWorldToHClip(i.pos);   // the mesh is built in world space
                o.col = i.col;
                o.uv = i.uv * 2.0 - 1.0;
                o.kind = i.normal;
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = length(i.uv);
                if (i.kind.x > 1.5)
                {
                    float off = (d - 0.88) / i.kind.z;
                    return half4(i.col.rgb * (i.col.a * exp(-off * off) * step(d, 1.0)), 0.0);
                }
                float edge = saturate(1.0 - d);
                if (i.kind.x > 0.5) return half4(i.col.rgb * (i.col.a * edge * edge), 0.0);
                float2 p = i.uv * 2.6 + i.kind.y * 37.0;
                float lumps = Noise(p) * 0.65 + Noise(p * 2.3) * 0.35;
                float a = i.col.a * smoothstep(0.0, 0.45, edge - (lumps - 0.35) * 0.5 * d) * smoothstep(0.0, 0.25, edge);   // nothing is left at the quad's border
                return half4(i.col.rgb * (0.65 + 0.7 * lumps) * a, a);
            }
            ENDHLSL
        }
    }
}
