// The forward pass of every material shader "GD/Mat/*": a mesh in, the shader's own `GDSurf(GDInput)` out through the light of GDCommon.hlsl.
// Include after the property block and GDSurf. `GD_CUSTOM_LIGHT` (defined before this include) swaps the light for the shader's own `GDCustomLight`.
#ifndef GD_PASS_INCLUDED
#define GD_PASS_INCLUDED

struct Attributes
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 color : COLOR;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 pat : TEXCOORD0;
    float3 nrmOS : TEXCOORD1;
    float3 posWS : TEXCOORD2;
    float3 nrmWS : TEXCOORD3;
    float4 baked : TEXCOORD4;   // shade, edge marks
};

Varyings vert(Attributes i)
{
    Varyings o;
    VertexPositionInputs p = GetVertexPositionInputs(i.positionOS);
    float4x4 m = GetObjectToWorldMatrix();
    o.positionCS = p.positionCS;
    o.posWS = p.positionWS;
    o.pat = i.positionOS * length(float3(m._m00, m._m10, m._m20));   // the object's uniform scale makes the pattern the same size in the world on every object
    o.nrmOS = i.normalOS;
    o.nrmWS = TransformObjectToWorldNormal(i.normalOS);
    o.baked = i.color;   // a mesh without colours gives white: open, no edges
    return o;
}

half4 frag(Varyings v, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
{
    GDInput i;
    i.nrmWS = normalize(v.nrmWS);
    i.nrmWS = IS_FRONT_VFACE(face, i.nrmWS, -i.nrmWS);   // double sided
    i.nrm = normalize(v.nrmOS);
    i.nrm = IS_FRONT_VFACE(face, i.nrm, -i.nrm);
    i.pat = v.pat;
    i.posWS = v.posWS;
    i.viewWS = GetWorldSpaceNormalizeViewDir(v.posWS);
    i.shade = v.baked.r;
    i.marks = v.baked.gba;
    i.height = v.posWS.y - GetObjectToWorldMatrix()._m13;
    i.fw = max(length(ddx(v.pat)), length(ddy(v.pat)));
    i.screen = GetNormalizedScreenSpaceUV(v.positionCS);
    GDSurface s = GDSurf(i);
#if defined(GD_CUSTOM_LIGHT)
    half3 color = GDCustomLight(s, i);
#else
    half3 color = GDLit(s, i);
#endif
    return half4(color, s.alpha);
}

#endif
