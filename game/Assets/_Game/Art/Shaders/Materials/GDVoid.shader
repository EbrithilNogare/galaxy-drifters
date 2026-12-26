// A black mirror that holds a sky of its own: two layers of stars and a faint nebula seen along the reflection, so the sky slides across the surface as the surface or the camera turns; a violet rim.
// Part of the material family "GD/Mat/*": GDCommon.hlsl has the rules (no textures of its own, float patterns, no sin of large numbers, fading detail) and the painted light.
Shader "GD/Mat/Void"
{
    Properties
    {
        _Body ("Body", Color) = (0.008, 0.008, 0.015, 1)
        [HDR] _Star ("Star light", Color) = (2, 2.2, 3, 1)
        [HDR] _Nebula ("Nebula", Color) = (0.35, 0.08, 0.6, 1)
        [HDR] _Rim ("Rim", Color) = (0.25, 0.1, 0.6, 1)
        _Density ("Stars", Range(0, 1)) = 0.2
        _Speed ("Twinkle", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Body;
            float4 _Star;
            float4 _Nebula;
            float4 _Rim;
            float _Density;
            float _Speed;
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Assets/_Game/Art/Shaders/Materials/GDCommon.hlsl"


            GDSurface GDSurf(GDInput i)
            {
                GDSurface s = GDNew(i);
                float3 dir = reflect(-i.viewWS, i.nrmWS);
                float turn = frac(_Time.y * _Speed * 0.159155) * 6.28318;
                float stars = 0.0;
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float3 d = dir * (k == 0 ? 26.0 : 11.0) + float(k) * 7.7;
                    float3 c = floor(d);
                    float3 jit = float3(GDHash(c), GDHash(c + 19.1), GDHash(c + 47.3));
                    float dist = length(d - (c + 0.2 + 0.6 * jit));
                    float on = step(1.0 - _Density, GDHash(c + 3.7));
                    stars += on * smoothstep(0.14, 0.0, dist) * (0.65 + 0.35 * sin(turn + jit.x * 40.0));
                }
                float neb = GDFbm(dir * 2.2 + 4.0);
                float fres = pow(1.0 - saturate(dot(i.nrmWS, i.viewWS)), 3.0);
                s.albedo = _Body.rgb;
                s.smoothness = 0.85;
                s.mirror = 0.2;
                s.calm = 0.0;
                s.kind = GD_ROCK;   // a fainter rim: it stays black
                s.emission = _Star.rgb * stars + _Nebula.rgb * (smoothstep(0.45, 0.85, neb) * 0.7) + _Rim.rgb * fres;
                return s;
            }

            #include "Assets/_Game/Art/Shaders/Materials/GDPass.hlsl"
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
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float3 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
