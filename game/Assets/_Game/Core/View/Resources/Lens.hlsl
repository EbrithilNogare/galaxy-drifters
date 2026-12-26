// The sky bent round a black hole (card #443): the stars and the painted nebula move, the hole itself is GD/Hole's. _GDLens: the way from the camera to the hole (xyz)
// and the Einstein radius as an angle (w). Nothing set: w = 0 and both functions change nothing. A point lens: what really stands at beta off the hole is seen at
// theta, with beta = theta - w^2 / theta.
#ifndef GD_LENS_INCLUDED
#define GD_LENS_INCLUDED
float4 _GDLens;

/// Where a star that really stands this way is seen (world directions).
float3 LensStar(float3 dir)
{
    float along = dot(dir, _GDLens.xyz);
    float3 off = dir - _GDLens.xyz * along;
    float beta = max(length(off), 1e-4), theta = 0.5 * (beta + sqrt(beta * beta + 4.0 * _GDLens.w * _GDLens.w));
    return normalize(_GDLens.xyz * along + off / beta * theta);
}

/// Where the sky seen at this screen point (-1 to 1, y up) really stands, in the same units.
float2 LensSky(float2 ndc)
{
    float3 hole = mul((float3x3)UNITY_MATRIX_V, _GDLens.xyz);
    float2 lens = abs(float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11));
    float2 middle = hole.xy / max(-hole.z, 0.1), off = ndc / lens - middle;
    float bend = _GDLens.w * _GDLens.w / max(dot(off, off), _GDLens.w * _GDLens.w * 0.2 + 1e-8);
    return (middle + off * (1.0 - bend)) * lens;
}
#endif
