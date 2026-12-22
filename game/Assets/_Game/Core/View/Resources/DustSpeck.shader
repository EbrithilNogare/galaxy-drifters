// Grit below the play plane (Core/View/Dust.cs): specks that stand still in the world; the camera's flight alone moves them on screen.
// Each speck is four vertices at its middle; the vertex shader opens them into a square facing the camera, its side in cells (uv.z)
// but never under uv.w real pixels, so a far speck zoomed out does not flicker away. Ships cover them (depth test), and they write depth, so the sun's
// see-through disc, drawn after, stays behind them.
Shader "GD/DustSpeck"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DustSpeck"
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;     // world space: the speck's middle
                float4 corner : TEXCOORD0; // xy: -0.5 or 0.5, which corner; z: side in cells; w: least side in real pixels
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 view = mul(UNITY_MATRIX_V, mul(UNITY_MATRIX_M, float4(i.pos, 1.0))).xyz;
                // a real pixel at this distance, in cells: the view's height there over the screen's height in pixels
                float pixel = 2.0 * abs(view.z) / (UNITY_MATRIX_P[1][1] * _ScreenParams.y);
                float side = max(i.corner.z, i.corner.w * pixel);
                view.xy += i.corner.xy * side;
                o.pos = mul(UNITY_MATRIX_P, float4(view, 1.0));
                o.color = half4(i.color.rgb, 1.0);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return i.color;
            }
            ENDHLSL
        }
    }
}
