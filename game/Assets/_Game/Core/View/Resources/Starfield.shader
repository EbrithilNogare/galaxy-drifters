// Stars at infinity: every star is a rectangle of whole art pixels at a fixed direction (one pixel for a star, three quads for a plus-shaped glint).
// The camera turns them, never moves them, so the field costs one draw call whatever the zoom or the size of the world. Drawn first, no depth.
Shader "GD/Starfield"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Stars"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Lens.hlsl"

            struct Attributes
            {
                float3 dir : POSITION;     // unit vector from the viewer to the star
                float4 rect : TEXCOORD0;   // xy: 0 or 1, which corner of the rectangle; zw: its width and height in art pixels
                float2 off : TEXCOORD1;    // where the rectangle starts, in art pixels from the star's own pixel
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 v = mul((float3x3)UNITY_MATRIX_V, LensStar(i.dir));   // the camera's turn only, not its place; bent round a black hole
                float4 clip = mul(UNITY_MATRIX_P, float4(v, 1.0));
                // half an art pixel: one real pixel on a Full HD screen, two on 4K (user, 2026-12-12: the stars were too big)
                float scale = max(1.0, floor(_ScreenParams.y / 1080.0 + 0.5));
                float2 cell = floor((clip.xy / clip.w * 0.5 + 0.5) * _ScreenParams.xy / scale);
                float2 px = (cell + i.off + i.rect.xy * i.rect.zw) * scale;
                clip.xy = ((px / _ScreenParams.xy) * 2.0 - 1.0) * clip.w;
                clip.z = clip.w * 0.5;                              // inside the clip volume on every graphics API
                o.pos = clip;
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(i.color.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
