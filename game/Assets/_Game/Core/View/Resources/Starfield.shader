// Stars at infinity: every star is a square of whole pixels at a fixed direction. The camera turns them, never moves them,
// so the field costs one draw call whatever the zoom or the size of the world. Drawn first, no depth.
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

            struct Attributes
            {
                float3 dir : POSITION;     // unit vector from the viewer to the star
                float3 corner : TEXCOORD0; // xy: -1 or 1, which corner of the square; z: half size in art pixels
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
                float3 v = mul((float3x3)UNITY_MATRIX_V, i.dir);   // the camera's turn only, not its place
                float4 clip = mul(UNITY_MATRIX_P, float4(v, 1.0));
                // one art pixel is 2 real pixels on a Full HD screen (docs/design-system.md): whole pixels, snapped to the grid
                float scale = max(1.0, floor(_ScreenParams.y / 540.0 + 0.5));
                float2 px = round((clip.xy / clip.w * 0.5 + 0.5) * _ScreenParams.xy);
                px += i.corner.xy * i.corner.z * scale;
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
