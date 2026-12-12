// Near motes (Core/View/Motes.cs): specks below the play plane that drift at the layer's parallax as the camera follows the ship.
// A speck's place in the layer is fixed; seen from the point the camera looks at (_Focus) it moves at _Parallax of the world's speed,
// wrapped into a _Tile-wide square round that point. Square whole art pixels like the stars; ships cover them (depth test, no depth write).
Shader "GD/Motes"
{
    Properties
    {
        _Focus ("Focus (world x, y, z)", Vector) = (0, 0, 0, 0)
        _Parallax ("Parallax", Float) = 0.7
        _Tile ("Tile (cells)", Float) = 160
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Motes"
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Focus;
            float _Parallax, _Tile;

            struct Attributes
            {
                float3 place : POSITION;   // in the layer: x, z in 0.._Tile; y = height below the plane
                float3 corner : TEXCOORD0; // xy: 0 or 1, which corner of the square; z: its width in art pixels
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
                float2 rel = i.place.xz - _Parallax * _Focus.xz;
                rel -= _Tile * floor(rel / _Tile + 0.5);                  // the nearest copy of the speck round the focus
                float3 world = float3(_Focus.x + rel.x, i.place.y, _Focus.z + rel.y);
                float4 clip = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                // one art pixel is 2 real pixels on a Full HD screen (docs/design-system.md): the speck sits in one art pixel of the grid
                float scale = max(1.0, floor(_ScreenParams.y / 540.0 + 0.5));
                float2 cell = floor((clip.xy / clip.w * 0.5 + 0.5) * _ScreenParams.xy / scale);
                float2 px = (cell + i.corner.xy * i.corner.z) * scale;
                clip.xy = ((px / _ScreenParams.xy) * 2.0 - 1.0) * clip.w;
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
