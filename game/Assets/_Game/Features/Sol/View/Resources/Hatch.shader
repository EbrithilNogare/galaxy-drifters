// The field that closes the opening in a station's deck (Features/Sol/View/HatchField.cs): tiles of a hexagon grid, all in one mesh. Closed, a tile is the deck beside it: the same colour in the same painted light (GDPaint.hlsl)
// with a fine gap round it. It opens in three steps: its edge lights up, its plate fades to a thin film of light, the edge shrinks away. How far a tile is comes with its corners (HatchRipple).
// Drawn after the solid models and before what is see-through; it writes depth, so what is under a closed tile, and its fire, stays hidden.
Shader "GD/Hatch"
{
    Properties
    {
        baseColorFactor ("Base colour", Color) = (.09, .11, .14, 1)
        metallicFactor ("Metal", Range(0, 1)) = 0.05
        [HDR] _Lit ("Light of an edge", Color) = (.3, 1.6, 2, 1)
        _Hole ("Tile and opening: the distance from the middle to a side", Vector) = (1, 9, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+40" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 baseColorFactor, _Lit, _Hole;
                float metallicFactor;
            CBUFFER_END

            #include "Assets/_Game/Art/Shaders/GDPaint.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 at : TEXCOORD0;     // the place on the opening, x toward its first corner
                float4 tile : TEXCOORD1;   // the middle of the whole hexagon, and of what the sides of the opening leave of it
                float2 open : TEXCOORD2;   // how far it is open (x)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 pattern : TEXCOORD2;
                float3 face : TEXCOORD3;
                float3 at : TEXCOORD4;
                nointerpolation float4 tile : TEXCOORD5;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                float4x4 m = GetObjectToWorldMatrix();
                o.pattern = i.positionOS * length(float3(m._m00, m._m10, m._m20));
                o.face = i.normalOS;
                o.at = float3(i.at, i.open.x);
                o.tile = i.tile;
                return o;
            }

            // How far a place is from the middle of a hexagon with a corner on +x, measured toward its sides.
            float Hex(float2 p) { p = abs(p); return max(p.y, p.x * 0.8660254 + p.y * 0.5); }

            half4 frag(Varyings i) : SV_Target
            {
                float open = i.at.z, size = open < 0.7 ? 1.0 : max(0.02, 1.0 - (open - 0.7) / 0.3);
                float2 place = i.tile.zw + (i.at.xy - i.tile.zw) / size;
                float side = min(_Hole.x - Hex(place - i.tile.xy), _Hole.y - Hex(place)) * size;   // to the nearest side of the tile, in units
                float px = max(length(float2(ddx(i.at.x), ddy(i.at.x))), length(float2(ddx(i.at.y), ddy(i.at.y))));

                float plate = 1.0 - smoothstep(0.3, 0.5, open);
                float gap = 0.045 * saturate(0.06 / px), wide = gap + max(0.11, px * 1.2);   // a dark line between two lit edges, as far as a pixel shows it
                float edge = smoothstep(gap - px, gap + px * 0.5, side) * (1.0 - smoothstep(wide, wide + px * 1.2, side));
                float lit = smoothstep(0.02, 0.2, open) * (1.0 - smoothstep(0.9, 1.0, open)) * edge;
                float film = (1.0 - plate) * (1.0 - smoothstep(0.62, 0.74, open)) * smoothstep(-px, px, side);

                float3 color = 0.0;
                UNITY_BRANCH if (plate > 0.0)
                {
                    GDPainting p;
                    p.albedo = baseColorFactor.rgb; p.emission = 0.0;
                    p.kind = GD_PAINTED; p.picture = 0; p.uv = -1000.0; p.sides = 0.0;
                    p.gloss = GDGloss(p.albedo, metallicFactor, GD_PAINTED);
                    p.sharp = 28.0; p.chips = 1.0; p.calm = GDCalm(GD_PAINTED);
                    p.positionWS = i.positionWS; p.normalWS = normalize(i.normalWS);
                    p.viewWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                    p.pattern = i.pattern; p.face = i.face;
                    p.height = i.positionWS.y - GetObjectToWorldMatrix()._m13;
                    p.shade = 1.0;
                    p.marks = float3(side, 1.0, 1.0);
                    p.screen = GetNormalizedScreenSpaceUV(i.positionCS);
                    GDStroke t = GDStrokeOf(p);
                    color = GDLight(p, t, GDCoat(p, t));
                    float seam = 0.05;   // thinner than a pixel: fainter, not wider
                    color *= 1.0 - 0.72 * (1.0 - smoothstep(seam, seam + px, side)) * saturate(1.1 * seam / px);
                }
                float alpha = max(plate, max(lit, film * 0.3));
                clip(alpha - 0.01);
                color = color * plate + _Lit.rgb * (lit + film * 0.13);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
