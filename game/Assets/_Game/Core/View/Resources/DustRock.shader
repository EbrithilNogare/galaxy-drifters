// Scrap below the play plane (Core/View/Dust.cs): low-poly rocks that stand still in the world; the camera's flight alone moves them on screen.
// Flat faces lit by one fixed light from the upper left (the game's key light side) over a dim floor, so they read as solid lumps but stay dark:
// rocks, loot and ships are what the eye goes to. No shadow, no fog, no texture.
Shader "GD/DustRock"
{
    Properties
    {
        _Light ("Light direction (toward the light)", Vector) = (-0.55, 0.75, 0.35, 0)
        _Floor ("Unlit share", Float) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "DustRock"
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Light;
            float _Floor;

            struct Attributes
            {
                float3 pos : POSITION;     // world space: the mesh is written where the rocks are
                float3 normal : NORMAL;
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
                o.pos = mul(UNITY_MATRIX_VP, mul(UNITY_MATRIX_M, float4(i.pos, 1.0)));
                float lit = saturate(dot(normalize(i.normal), normalize(_Light.xyz)));
                o.color = half4(i.color.rgb * (_Floor + (1.0 - _Floor) * 1.6 * lit), 1.0);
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
