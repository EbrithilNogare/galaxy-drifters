// The dark storm of a silent boss (Features/Lairs/View/LairStorm.cs), two flat sheets of it: _Veil 0 the dark under everything (it covers the sky and writes depth, so nothing that shines behind it, drawn later, comes through), _Veil 1 thin smoke
// just under the ships. uv is the place in storm radii from the middle, so 1 is where the rule begins. _Noise holds two tiling clouds (r soft, g fine), made once by the game: three reads a pixel.
// Drawn before the other see-through things: labels, beams and blasts lie over it.
Shader "GD/LairStorm"
{
    Properties
    {
        _Noise ("Clouds", 2D) = "gray" {}
        _Dark ("Deepest dark", Color) = (0.01, 0.01, 0.02, 1)
        _Body ("Cloud", Color) = (0.1, 0.09, 0.12, 1)
        _Edge ("Lit lip", Color) = (0.4, 0.38, 0.45, 1)
        _Vein ("Beat", Color) = (0.45, 0.25, 0.5, 1)
        _Veil ("Veil", Float) = 0
        _Drift ("Radii crept inward", Float) = 0
        _Beat ("Where the beat is, 0 to 1", Float) = 0
        _Fade ("How much of it is there", Float) = 1
        [Enum(Off, 0, On, 1)] _Depth ("Writes depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "LairStorm"
            Blend One OneMinusSrcAlpha
            ZWrite [_Depth]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                half4 _Dark, _Body, _Edge, _Vein;
                float _Veil, _Drift, _Beat, _Fade, _Depth;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                return o;
            }

            float2 cloud(float2 at) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at, 0).rg; }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                clip(1.1 - r);
                float turn = atan2(p.y, p.x) / 6.2831853;
                float depth = log(max(r, 0.04));                                // equal steps of it are equal shares of the way in: what creeps inward keeps its shape
                float2 wide = cloud(p * 0.9 + float2(_Drift * 0.21, -_Drift * 0.13));
                float2 fine = cloud(p * 2.6 - float2(_Drift * 0.16, _Drift * 0.3) + wide.r * 0.12);
                float bent = turn + depth * 0.06 + (wide.r - 0.5) * 0.045;
                float2 lash = cloud(float2(bent * 11.0, depth * 0.4 + _Drift));   // strands: long on the way to the middle, thin across it; whole turns, so they close
                float e = r + (fine.g - 0.5) * 0.05 + (lash.r - 0.5) * 0.05;    // the frayed edge, never further off the true one than a ship is long
                float body = 1.0 - smoothstep(0.96, 1.015, e);
                float lip = smoothstep(0.84, 0.985, e) * (1.0 - smoothstep(0.985, 1.02, e));
                float strand = saturate(lash.r * 1.7 - 0.45);
                half3 col; float a;
                if (_Veil < 0.5)
                {
                    float out_ = smoothstep(0.05, 0.45, r);                    // the middle is black
                    col = lerp(_Dark.rgb, _Body.rgb, (strand * 0.75 + fine.g * 0.35) * out_ * (0.45 + 0.75 * r));
                    float at = 1.0 - _Beat * 1.3;                               // the beat runs from the edge to the middle
                    col += _Vein.rgb * strand * strand * exp(-(r - at) * (r - at) * 45.0) * smoothstep(0.02, 0.25, r);
                    col += _Edge.rgb * lip * lip * (0.2 + 0.8 * lash.r);
                    a = body * 0.98;
                }
                else
                {
                    a = body * saturate(lash.r * 1.3 + fine.g * 0.7 - 0.85) * (0.1 + 0.5 * smoothstep(0.55, 1.0, r));
                    col = lerp(_Body.rgb, _Edge.rgb, 0.2 + 0.6 * lip);
                }
                a *= _Fade;
                clip(a - 0.004);
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
