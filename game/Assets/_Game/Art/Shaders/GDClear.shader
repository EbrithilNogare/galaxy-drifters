// Every see-through model material (the Lab's glass, liquids and specimen, a planet's clouds; docs/design/06-art-style.md → Camera and light): the painted light of GDPaint.hlsl, seen through as far as the glTF
// colour's alpha says. The smoother it is (data/light.json → finishes), the more it shows at its rim and in its highlight, as glass does. Property names are glTFast's; Editor/LookSetup makes the materials.
Shader "GD/Clear"
{
    Properties
    {
        [MainColor] baseColorFactor ("Base colour", Color) = (1, 1, 1, 0.5)
        [HDR] emissiveFactor ("Glow", Color) = (0, 0, 0, 1)
        roughnessFactor ("Roughness", Range(0, 1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 baseColorFactor;
                float4 emissiveFactor;
                float roughnessFactor;
                float _Cull;
            CBUFFER_END

            #include "GDPaint.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 pattern : TEXCOORD2;
                float3 face : TEXCOORD3;
            };

            Varyings vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(positionOS);
                float4x4 m = GetObjectToWorldMatrix();
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                o.pattern = positionOS * length(float3(m._m00, m._m10, m._m20));
                o.face = normalOS;
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float clear = 1.0 - roughnessFactor;
                GDPainting p;
                p.normalWS = normalize(i.normalWS);
                p.normalWS = IS_FRONT_VFACE(face, p.normalWS, -p.normalWS);
                p.albedo = baseColorFactor.rgb;
                p.emission = 0.0;   // added below: a liquid glows and still has a lit and a dark side
                p.kind = GD_PAINTED;
                p.gloss = clear * clear;
                p.sharp = 90.0;
                p.calm = 0.0;
                p.picture = 0;
                p.uv = 0.0;
                p.sides = 0.0;
                p.chips = 0.0;
                p.positionWS = i.positionWS;
                p.viewWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                p.pattern = i.pattern;
                p.face = i.face;
                p.height = 0.0;
                p.shade = 1.0;
                p.marks = 1.0;
                p.screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 color = GDLight(p, GDStrokeOf(p), p.albedo) + emissiveFactor.rgb * _GDLine.w;
                float rim = pow(1.0 - saturate(dot(p.normalWS, p.viewWS)), 3.0), shine = pow(saturate(dot(p.normalWS, normalize(_GDKeyDir.xyz + p.viewWS))), p.sharp);
                float alpha = baseColorFactor.a;
                return half4(color, alpha + (1.0 - alpha) * saturate(rim * 0.5 + shine) * clear * clear);
            }
            ENDHLSL
        }
    }
}
