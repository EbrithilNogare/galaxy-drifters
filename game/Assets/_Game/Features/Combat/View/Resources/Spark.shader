// The bits of an impact (Features/Combat/View): sparks, flares, a ring and flying debris, all quads of one dynamic mesh (Sparks.cs), added to what is behind them.
// Vertex colour = the colour (its alpha is how much is left of it), UV = the quad's corner from 0 to 1, NORMAL.x = 1 for a hard-edged square (debris), NORMAL.y = 1 for a thin ring
// (a ripple), neither for a soft round dot.
Shader "GD/Spark"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+3" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Spark"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformWorldToHClip(i.pos);   // the mesh is built in world space
                o.col = i.col;
                o.uv = i.uv;
                o.kind = i.normal.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = length(i.uv * 2.0 - 1.0);
                float soft = 1.0 - smoothstep(0.0, 1.0, d);
                soft *= soft;
                float hard = 1.0 - step(1.0, max(abs(i.uv.x * 2.0 - 1.0), abs(i.uv.y * 2.0 - 1.0)));
                float ring = smoothstep(0.55, 0.85, d) * (1.0 - smoothstep(0.85, 1.0, d));
                float shape = lerp(lerp(soft, hard, i.kind.x), ring, i.kind.y);
                return half4(i.col.rgb * (i.col.a * shape), 1.0);
            }
            ENDHLSL
        }
    }
}
