// The patch of hexagons where a shot stopped on a shield (docs/design/04-combat-death.md): the shield is invisible, so this is drawn on a ball round the
// ship, brightest on the cap of the ball that faces the shooter (_Dir, a unit vector in the world, _Cap = the cosine of the cap's half angle), fading out with _Fade (1 to 0); its outline (_Rim) shows all round meanwhile.
// Cells are laid out in the world's ground plane, so they hold still while the ship turns. Added to what is behind it.
Shader "GD/ShieldPatch"
{
    Properties
    {
        _Color ("Colour", Color) = (0.4, 0.8, 1, 1)
        _Dir ("Direction", Vector) = (1, 0, 0, 0)
        _Cap ("Cap", Float) = 0.6
        _Fade ("Fade", Float) = 1
        _Cell ("Cell size", Float) = 1.2
        _Fill ("Fill between the lines", Float) = 0.22
        _Rim ("Outline of the whole bubble", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+1" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Patch"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Color;
            float4 _Dir;
            float _Cap, _Fade, _Cell, _Fill, _Rim;

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(i.pos);
                o.world = TransformObjectToWorld(i.pos);
                o.normal = TransformObjectToWorldNormal(i.normal);
                return o;
            }

            // distance to the middle of the nearest hexagon (0 in the middle, 0.5 at the edge), cells one unit wide
            float hex(float2 p)
            {
                const float2 s = float2(1.0, 1.7320508);
                float4 c = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 h = float4(p - c.xy * s, p - (c.zw + 0.5) * s);
                float2 q = dot(h.xy, h.xy) < dot(h.zw, h.zw) ? h.xy : h.zw;
                q = abs(q);
                return max(dot(q, float2(0.5, 0.8660254)), q.x);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float cap = saturate((dot(n, _Dir.xyz) - _Cap) / (1.0 - _Cap));
                float edge = smoothstep(0.38, 0.5, hex(i.world.xz / _Cell));   // 1 on the lines between the cells
                float a = cap * (_Fill + (1.0 - _Fill) * edge) * _Fade;
                // the bubble's outline, all round, while the patch lasts: so the shield reads as a ball, not only a spot
                float facing = saturate(abs(mul((float3x3)UNITY_MATRIX_V, n).z));   // 1 where the ball faces the camera, 0 at its outline
                float edgeOn = 1.0 - facing;
                float rim = edgeOn * edgeOn * edgeOn * _Rim * _Fade;
                a += rim;
                return half4(_Color.rgb * a, 1.0);
            }
            ENDHLSL
        }
    }
}
