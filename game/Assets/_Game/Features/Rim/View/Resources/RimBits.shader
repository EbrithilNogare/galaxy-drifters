// The bits of the asteroid storm (Features/Rim/View): the streak behind a falling rock, the flash and ring where it lands and the chips it throws, all quads of one dynamic mesh (RimBits.cs), added to what is behind them.
// Vertex colour = the colour (its alpha is how much is left of it), UV = the quad's corner from 0 to 1, NORMAL.x = 1 for a hard-edged square (a chip), NORMAL.y = 1 for a thin ring, NORMAL.z = 1 for a streak
// (bright at its head, UV.x = 1, fading to nothing at its tail); none of them for a soft round dot.
Shader "GD/RimBits"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+3" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "RimBits"
            Blend One One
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
                o.uv = i.uv;
                o.kind = i.normal;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float d = length(p);
                float soft = 1.0 - smoothstep(0.0, 1.0, d);
                soft *= soft;
                float hard = 1.0 - step(1.0, max(abs(p.x), abs(p.y)));
                float ring = smoothstep(0.55, 0.85, d) * (1.0 - smoothstep(0.85, 1.0, d));
                float streak = saturate(i.uv.x) * saturate(i.uv.x) * (1.0 - abs(p.y));
                float shape = lerp(lerp(soft, hard, i.kind.x), ring, i.kind.y);
                shape = lerp(shape, streak, i.kind.z);
                return half4(i.col.rgb * (i.col.a * shape), 1.0);
            }
            ENDHLSL
        }
    }
}
