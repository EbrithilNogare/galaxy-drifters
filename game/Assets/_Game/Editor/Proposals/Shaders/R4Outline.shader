// Proposals round 4 (pictures only): an ink line round every model, the back faces pushed out along the normals by a width that stays the same on screen (the "inverted hull" outline).
Shader "GD/R4/Outline"
{
    Properties
    {
        _Color ("Ink", Color) = (0.02, 0.03, 0.05, 1)
        _Width ("Width (share of the distance)", Float) = 0.0022
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Color; float _Width;
            struct A { float3 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 clip : SV_POSITION; };
            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.pos);
                float d = distance(GetCameraPositionWS(), ws);
                ws += normalize(TransformObjectToWorldNormal(i.n)) * d * _Width;
                o.clip = TransformWorldToHClip(ws);
                return o;
            }
            half4 frag(V i) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
