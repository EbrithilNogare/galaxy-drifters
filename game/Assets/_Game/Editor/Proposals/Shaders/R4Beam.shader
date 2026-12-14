// Proposals round 4 (pictures only): the game's laser ribbon (GD/BeamLine) with the knobs the beam proposals need: the depth test (_ZTest 4 = as today, 8 = always on top),
// a fade-in from the gun (_Fade, share of the length), pulses instead of one line (_Dash = how many, _DashOn = the lit share of each).
Shader "GD/R4/Beam"
{
    Properties
    {
        _Color ("Glow", Color) = (0.3, 0.8, 1, 1)
        _Core ("Core", Color) = (1, 1, 1, 1)
        _CoreW ("Core width", Float) = 0.18
        _ZTest ("Depth test", Float) = 4
        _Fade ("Fade in from the gun", Float) = 0
        _Dash ("Pulses", Float) = 0
        _DashOn ("Lit share of a pulse", Float) = 0.45
        _Bright ("Brightness", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+3" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Color, _Core; float _CoreW, _Fade, _Dash, _DashOn, _Bright;
            struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.clip = TransformObjectToHClip(i.pos); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float across = abs(i.uv.x), along = i.uv.y;
                float core = pow(saturate(1.0 - across / max(_CoreW, 0.01)), 1.4);
                float glow = pow(saturate(1.0 - across), 2.4) * 0.55;
                float tail = smoothstep(0.0, 0.03, along) * (1.0 - smoothstep(0.97, 1.0, along));
                float fade = _Fade > 0 ? smoothstep(0.0, _Fade, along) : 1.0;
                float dash = 1.0;
                if (_Dash > 0) { float f = frac(along * _Dash); dash = smoothstep(0.0, 0.06, f) * (1.0 - smoothstep(_DashOn - 0.06, _DashOn, f)); }
                float3 rgb = (_Color.rgb * glow + _Core.rgb * core) * tail * fade * dash * _Bright;
                return half4(rgb, 1);
            }
            ENDHLSL
        }
    }
}
