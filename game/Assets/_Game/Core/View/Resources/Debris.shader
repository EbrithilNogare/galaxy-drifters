// Debris (Core/View/Debris.cs): small dark low-poly scrap below the play plane. It drifts at the layer's parallax exactly like the grit
// (Motes.shader: a fixed place in the layer, seen from the point the camera looks at, wrapped into a _Tile-wide square round it), and
// tumbles: each vertex is an offset from the piece's middle, in art pixels, turned by the piece's own angle. The middle sits in one art
// pixel of the grid, so a piece moves in whole pixels like everything else. Ships cover it (depth test, no depth write).
Shader "GD/Debris"
{
    Properties
    {
        _Focus ("Focus (world x, y, z)", Vector) = (0, 0, 0, 0)
        _Parallax ("Parallax", Float) = 0.75
        _Tile ("Tile (cells)", Float) = 160
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Debris"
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
                float4 shape : TEXCOORD0;  // xy: this corner's offset from the middle in art pixels; z: the angle it starts at; w: radians a second
                float2 facet : TEXCOORD1;  // x: the angle the facet faces, before the piece turns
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
                rel -= _Tile * floor(rel / _Tile + 0.5);                  // the nearest copy of the piece round the focus
                float3 world = float3(_Focus.x + rel.x, i.place.y, _Focus.z + rel.y);
                float4 clip = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                // one art pixel is 2 real pixels on a Full HD screen (docs/design-system.md)
                float scale = max(1.0, floor(_ScreenParams.y / 540.0 + 0.5));
                float2 middle = (floor((clip.xy / clip.w * 0.5 + 0.5) * _ScreenParams.xy / scale) + 0.5) * scale;
                float turn = i.shape.z + i.shape.w * _Time.y;
                float2 off = float2(cos(turn) * i.shape.x - sin(turn) * i.shape.y, sin(turn) * i.shape.x + cos(turn) * i.shape.y);
                float2 px = middle + off * scale;
                clip.xy = ((px / _ScreenParams.xy) * 2.0 - 1.0) * clip.w;
                o.pos = clip;
                // the light comes from the upper left whatever the piece's turn: facets facing it are lighter, facets turned away are darker
                float facing = cos(i.facet.x + turn - 2.356);
                o.color = float4(i.color.rgb * (facing > 0.35 ? 1.6 : facing < -0.35 ? 0.6 : 1.0), 1.0);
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
