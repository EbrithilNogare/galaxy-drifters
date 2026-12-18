// Proposal only (lights-compare): the pieces GDModelLights.shader's ForwardLit and GBuffer passes share. The surface and the ambient are GD/Model's, unchanged.
#ifndef GD_MODEL_LIGHTS_INCLUDED
#define GD_MODEL_LIGHTS_INCLUDED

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
    half3 color : TEXCOORD2;   // COLOR_0: the baked shade (r), or with _BAKED_LAMPS the baked lamp light (rgb)
};

Varyings vert(Attributes i)
{
    Varyings o;
    VertexPositionInputs p = GetVertexPositionInputs(i.positionOS);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = TransformObjectToWorldNormal(i.normalOS);
    o.color = i.color.rgb;   // a mesh without colours gives white
    return o;
}

InputData Inputs(Varyings i, float3 normal)
{
    InputData data = (InputData)0;
    data.positionWS = i.positionWS;
    data.positionCS = i.positionCS;   // the GBuffer's own depth copy (native render pass) comes from here: without it Deferred's lamps find no surface
    data.normalWS = normal;
    data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    data.shadowCoord = float4(0, 0, 0, 0);
    data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    data.bakedGI = SampleSHPixel(half3(0, 0, 0), normal);
    data.shadowMask = half4(1, 1, 1, 1);
    return data;
}

BRDFData Brdf(Varyings i)
{
#if defined(_BAKED_LAMPS)
    half3 albedo = baseColorFactor.rgb;   // COLOR_0 holds the lamps, not the shade
#else
    half3 albedo = baseColorFactor.rgb * pow(saturate(i.color.r), aoPower);
#endif
    return InitializeBRDFData(albedo, metallicFactor, half3(0, 0, 0), 1.0 - roughnessFactor, 1.0h, false, false);
}

/// GD/Model's ambient: the studio sky mirrored by metal only, the ambient probe as diffuse light on the rest.
half3 Ambient(BRDFData brdf, InputData data, float3 normal)
{
    if (metallicFactor > 0.5)
    {
        half3 mirrored = GlossyEnvironmentReflection(reflect(-data.viewDirectionWS, normal), data.positionWS, brdf.perceptualRoughness, 1.0h, data.normalizedScreenSpaceUV, true);
        return EnvironmentBRDF(brdf, data.bakedGI, mirrored, Pow4(1.0 - saturate(dot(normal, data.viewDirectionWS))));
    }
    return data.bakedGI * brdf.diffuse;
}

/// The baked lamps as diffuse light (Blender's diffuse-direct bake is the light a white matte surface sends back), or nothing.
half3 Baked(BRDFData brdf, Varyings i)
{
#if defined(_BAKED_LAMPS)
    return brdf.diffuse * i.color * _BakeGain;
#else
    return half3(0, 0, 0);
#endif
}

#endif
