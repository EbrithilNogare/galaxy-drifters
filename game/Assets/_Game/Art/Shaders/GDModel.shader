// Every opaque model material (docs/design/06-art-style.md → Camera and light): the glTF colour and glow in the painted light of GDPaint.hlsl. The vertex colour (glTF COLOR_0) holds the shade Blender baked in red
// (white = open) and the edge marks in the other three (art/edges.py). The glow is never dimmed by the shade. The property names are glTFast's (baseColorFactor, emissiveFactor, metallicFactor, roughnessFactor), so a
// material copied from an imported one keeps its values; Editor/LookSetup does the copy and WorldLook.FinishInto sets the numbers and the kind from the data. The lamps (Core.View Lamps, only on screens that show an
// inside) come through URP's Forward+ cluster loop (_CLUSTER_LIGHT_LOOP, the one variant URP keeps: Editor/LookSetup). No shadows, no lightmaps, no reflections. See-through materials stay on glTFast's shader.
Shader "GD/Model"
{
    Properties
    {
        [MainColor] baseColorFactor ("Base colour", Color) = (1, 1, 1, 1)
        [HDR] emissiveFactor ("Glow", Color) = (0, 0, 0, 1)
        metallicFactor ("Metal", Range(0, 1)) = 0.05
        roughnessFactor ("Roughness", Range(0, 1)) = 0.45
        kind ("Kind: 0 painted, 1 glass, 2 rock, 3 planet, 4 vein", Float) = 0
        picture ("Material picture: 0 none, 1 the first of data/light.json", Float) = 0
        _Rest ("What is left of its light and of its colour (Fit: the part of a ship nobody can change)", Vector) = (1, 1, 0, 0)
        _Edge ("Light along its edges (an enemy before a sky of its own shade, data/crews.json)", Vector) = (0, 0, 0, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 baseColorFactor;
            float4 emissiveFactor;
            float metallicFactor;
            float roughnessFactor;
            float kind;
            float picture;
            float _Cull;
            float4 _Rest, _Edge;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "GDPaint.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;   // the place in the material picture (art/edges.py)
                float2 sides : TEXCOORD1;   // only solar panels have these two
                float2 more : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 baked : TEXCOORD2;     // shade, edge marks
                float3 pattern : TEXCOORD3;
                float3 face : TEXCOORD4;
                float2 uv : TEXCOORD5;
                float4 sides : TEXCOORD6;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS);
                float4x4 m = GetObjectToWorldMatrix();
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.baked = i.color;   // a mesh without colours gives white: open, no edges
                float grown = length(float3(m._m00, m._m10, m._m20));
                o.pattern = i.positionOS * grown;
                o.face = i.normalOS;
                o.uv = i.uv.x < -500.0 || (picture > 0.5 && _GDPicture[(int)(picture + 0.5) - 1].w > 0.5) ? i.uv : i.uv * grown;   // grain keeps its size on a scaled model; plates and cells are fitted to their face and scale with it
                o.sides = float4(i.sides, i.more);
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                GDPainting p;
                p.normalWS = normalize(i.normalWS);
                p.normalWS = IS_FRONT_VFACE(face, p.normalWS, -p.normalWS);   // the materials are double sided
                p.albedo = baseColorFactor.rgb;
                p.emission = emissiveFactor.rgb;
                p.kind = (int)(kind + 0.5);
                p.gloss = GDGloss(p.albedo, metallicFactor, p.kind);
                p.sharp = 28.0;
                p.calm = GDCalm(p.kind);
                p.picture = (int)(picture + 0.5);
                p.chips = p.kind == GD_PAINTED ? 1.0 : 0.0;
                p.positionWS = i.positionWS;
                p.viewWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                p.pattern = i.pattern;
                p.face = i.face;
                p.uv = i.uv;
                p.sides = i.sides;
                p.height = i.positionWS.y - GetObjectToWorldMatrix()._m13;
                p.shade = i.baked.r;
                p.marks = i.baked.gba;
                p.screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 lit = GDPaint(p);
                lit += _Edge.rgb * smoothstep(0.3, 1.0, 1.0 - saturate(dot(p.normalWS, p.viewWS)));
                return half4(lerp(dot(lit, float3(0.2126, 0.7152, 0.0722)).xxx, lit, _Rest.y) * _Rest.x, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float3 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
