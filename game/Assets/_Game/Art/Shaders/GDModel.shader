// The finish of every opaque model material (docs/design/06-art-style.md → Camera and light): the glTF metal-and-roughness surface that glTFast's shader graph draws, plus the baked
// shade. Blender bakes ambient occlusion into each mesh's vertex colours (glTF COLOR_0, white = open); this multiplies the base colour by pow(COLOR_0.r, aoPower), so a crevice reads
// darker than the bake (data/light.json → ao.power) without a shadow pass. The glow (emissiveFactor) is added after the light and is never dimmed by the shade.
// The property names are glTFast's (baseColorFactor, emissiveFactor, metallicFactor, roughnessFactor), so a material copied from an imported one keeps its values; Editor/LookSetup
// does the copy and WorldLook.FinishInto sets the numbers from the data. Lit by URP's own PBR: the key light, the ambient probe and the reflection cubemap of WorldLook (no shadows,
// no extra lights, no lightmaps: the game has none). Only metal (metallicFactor above half: metal and glass) mirrors the studio sky; paint, rock and glows stay matte (decisions 2026-12-15): URP's own PBR would still add the ambient colour as a glossy
// reflection when reflections are switched off, so the light is put together here from URP's pieces (key light, ambient, and the reflection only for metal). The see-through materials (clouds) stay on glTFast's shader.
Shader "GD/Model"
{
    Properties
    {
        [MainColor] baseColorFactor ("Base colour", Color) = (1, 1, 1, 1)
        [HDR] emissiveFactor ("Glow", Color) = (0, 0, 0, 1)
        metallicFactor ("Metal", Range(0, 1)) = 0.05
        roughnessFactor ("Roughness", Range(0, 1)) = 0.45
        aoPower ("Baked shade power", Float) = 3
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
            float aoPower;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half shade : TEXCOORD2;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.shade = i.color.r;   // a mesh without colours gives white: no shade
                return o;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 normal = normalize(i.normalWS);
                normal = IS_FRONT_VFACE(face, normal, -normal);   // the materials are double sided

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = baseColorFactor.rgb * pow(saturate(i.shade), aoPower);
                surface.metallic = metallicFactor;
                surface.smoothness = 1.0 - roughnessFactor;
                surface.occlusion = 1.0;
                surface.emission = emissiveFactor.rgb;
                surface.alpha = 1.0;
                surface.normalTS = half3(0, 0, 1);

                InputData data = (InputData)0;
                data.positionWS = i.positionWS;
                data.normalWS = normal;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                data.shadowCoord = float4(0, 0, 0, 0);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                data.bakedGI = SampleSHPixel(half3(0, 0, 0), normal);
                data.shadowMask = half4(1, 1, 1, 1);

                BRDFData brdf = InitializeBRDFData(surface.albedo, surface.metallic, half3(0, 0, 0), surface.smoothness, 1.0h, false, false);
                half3 color = LightingPhysicallyBased(brdf, GetMainLight(), normal, data.viewDirectionWS, true, false);
                if (metallicFactor > 0.5)
                {
                    half3 mirrored = GlossyEnvironmentReflection(reflect(-data.viewDirectionWS, normal), i.positionWS, brdf.perceptualRoughness, 1.0h, data.normalizedScreenSpaceUV, true);
                    color += EnvironmentBRDF(brdf, data.bakedGI, mirrored, Pow4(1.0 - saturate(dot(normal, data.viewDirectionWS))));
                }
                else color += data.bakedGI * brdf.diffuse;
                return half4(color + surface.emission, 1.0);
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
