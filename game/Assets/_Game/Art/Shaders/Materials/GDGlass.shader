// See-through surfaces: tinted glass that turns opaque and bright at the silhouette (fresnel) with the light in it, or an energy field (additive) with a travelling hexagon grid. The blend comes from the material.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Glass"
{
    Properties
    {
        _Color ("Tint (alpha: how clear)", Color) = (0.1, 0.2, 0.3, 0.25)
        _Smooth ("Smoothness", Range(0, 1)) = 0.95
        _Refl ("Sky in the glass", Range(0, 1)) = 1
        _Fres ("Fresnel power", Float) = 3
        [HDR] _Rim ("Rim light", Color) = (0, 0, 0, 1)
        _Hex ("Hexagons", Range(0, 1)) = 0
        [HDR] _HexColor ("Hexagon light", Color) = (0.2, 1, 1.5, 1)
        _HexScale ("Hexagons per unit", Float) = 2
        _Speed ("Speed", Float) = 1
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
        [HideInInspector] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Smooth;
            float _Refl;
            float _Fres;
            float4 _Rim;
            float _Hex;
            float4 _HexColor;
            float _HexScale;
            float _Speed;
            float _SrcBlend;
            float _DstBlend;
            float _ZWrite;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Assets/_Game/Art/Shaders/Materials/GDCommon.hlsl"

            // A hexagon grid: how far from the nearest hexagon edge (0 on it, 0.5 in the middle) and the hexagon's id.
            float GDHexEdge(float2 p, out float2 id)
            {
                const float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = p - r * floor(p / r) - h;
                float2 b = p - h - r * floor((p - h) / r) - h;
                float2 g = dot(a, a) < dot(b, b) ? a : b;
                id = p - g;
                float2 q = abs(g);
                return 0.5 - max(dot(q, float2(0.5, 0.8660254)), q.x);
            }


            GDSurface GDSurf(GDInput i)
            {
                GDSurface s = GDNew(i);
                float ndv = saturate(dot(i.nrmWS, i.viewWS));
                float fres = pow(1.0 - ndv, _Fres);
                float2 id;
                float e = GDHexEdge(GDPlane(i.pat, i.nrm) * _HexScale, id);
                float trace = (1.0 - smoothstep(0.0, 0.07, e)) * lerp(0.4, 1.0, GDDetail(i, _HexScale * 3.0));
                float turn = frac(_Time.y * _Speed * 0.159155) * 6.28318;
                float pulse = pow(0.5 + 0.5 * sin(turn + GDHash2(id) * 6.28318 - (id.x + id.y) * 0.7), 6.0);
                s.albedo = _Color.rgb;
                s.smoothness = _Smooth;
                s.mirror = _Refl;
                s.body = saturate(_Color.a * 8.0);   // an energy field has no surface of its own
                s.alpha = saturate(lerp(_Color.a, 1.0, fres) + trace * _Hex * 0.5);
                s.emission = _HexColor.rgb * ((trace * (0.5 + pulse) + pulse * 0.25) * _Hex) + _Rim.rgb * fres;
                return s;
            }

            #include "Assets/_Game/Art/Shaders/Materials/GDPass.hlsl"
            ENDHLSL
        }
    }
}
