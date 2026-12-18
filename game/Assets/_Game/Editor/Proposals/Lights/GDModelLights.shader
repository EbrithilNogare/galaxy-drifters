// Proposal only (board card lights-compare, Editor/Proposals/Lights): a copy of GD/Model (Art/Shaders/GDModel.shader) that the lamp comparison renders use, never the game.
// Same look as GD/Model: base colour x pow(COLOR_0.r, aoPower), URP's key light, the ambient for paint and rock, the studio sky only for metal, the glow on top.
// Added: the lamps. URP's additional-lights loop (_ADDITIONAL_LIGHTS for Forward, _CLUSTER_LIGHT_LOOP for Forward+, no shadows), a UniversalGBuffer pass for Deferred
// (the GBuffer holds the ambient, reflection and glow; URP's deferred pass adds the key light and the lamps), and _BAKED_LAMPS: COLOR_0 is the lamps' light baked by
// Blender (art/light_bake.py, direct diffuse, no shadows) instead of the shade, added as diffuse light on top of the key light and the ambient (no shade then).
// Named outside "GD/" on purpose: the game treats every other "GD/" shader as an effect.
Shader "Proposals/GD Model Lights"
{
    Properties
    {
        [MainColor] baseColorFactor ("Base colour", Color) = (1, 1, 1, 1)
        [HDR] emissiveFactor ("Glow", Color) = (0, 0, 0, 1)
        metallicFactor ("Metal", Range(0, 1)) = 0.05
        roughnessFactor ("Roughness", Range(0, 1)) = 0.45
        aoPower ("Baked shade power", Float) = 3
        _BakeGain ("Baked lamp gain", Float) = 1
        [Toggle(_BAKED_LAMPS)] _Baked ("COLOR_0 is baked lamp light", Float) = 0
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
            float _BakeGain;
            float _Baked;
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
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma shader_feature_local _BAKED_LAMPS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/_Game/Editor/Proposals/Lights/GDModelLights.hlsl"

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 normal = normalize(i.normalWS);
                normal = IS_FRONT_VFACE(face, normal, -normal);
                InputData inputData = Inputs(i, normal);
                BRDFData brdf = Brdf(i);
                half3 color = LightingPhysicallyBased(brdf, GetMainLight(), normal, inputData.viewDirectionWS, true, false);
                color += Ambient(brdf, inputData, normal) + Baked(brdf, i);
            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, i.positionWS);
                    color += LightingPhysicallyBased(brdf, lamp, normal, inputData.viewDirectionWS, true, false);
                LIGHT_LOOP_END
            #endif
                return half4(color + emissiveFactor.rgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "GBuffer"
            Tags { "LightMode" = "UniversalGBuffer" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex vert
            #pragma fragment fragGBuffer
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _RENDER_PASS_ENABLED
            #pragma shader_feature_local _BAKED_LAMPS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"   // the light layers buffer: without it no lamp matches the surface in deferred
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GBufferOutput.hlsl"
            #include "Assets/_Game/Editor/Proposals/Lights/GDModelLights.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GBufferOutputFormat.hlsl"

            GBufferFragOutput fragGBuffer(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC)
            {
                float3 normal = normalize(i.normalWS);
                normal = IS_FRONT_VFACE(face, normal, -normal);
                InputData inputData = Inputs(i, normal);
                BRDFData brdf = Brdf(i);
                half3 gi = Ambient(brdf, inputData, normal) + Baked(brdf, i) + emissiveFactor.rgb;   // the deferred pass adds the key light and the lamps
                return PackGBuffersBRDFData(brdf, inputData, 1.0 - roughnessFactor, gi, 1.0, false, false, true);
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
