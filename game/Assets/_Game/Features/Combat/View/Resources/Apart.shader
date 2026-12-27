// A ship that cannot be killed, in pieces (Features/Combat/View/Apart.cs): the ship cut into its pieces beforehand (Editor/ApartSetup), one mesh, each vertex moved with the piece it belongs to. Threads of dark growth hold on between the pieces: each end goes with its own piece,
// so they stretch as the pieces drift apart and are gone when the ship is whole. The light is the models' (GDPaint.hlsl). Lengths are the ship's: one from end to end.
Shader "GD/Apart"
{
    Properties { [HideInInspector] _MainTex ("Unused", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #define PIECES 6
        #define PAINTS 24

        float4 _Hearts[PIECES], _Paints[PAINTS], _Glows[PAINTS];   // of the model: the middle of each piece, its materials' colours (w: metal) and glows
        float _Pieces;
        float _Open, _Seed, _Alive, _Drift;   // of the ship (a property block's): how far apart, its own pattern, how bright its growth is, seconds

        float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

        float Noise(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // Where a point of piece k is now.
        float3 Moved(float3 p, float k)
        {
            float3 heart = _Hearts[(int)(k + 0.5)].xyz;
            float a = frac(k * 0.381 + _Seed * 1.3), b = frac(k * 0.727 + _Seed * 2.1);
            float2 away = heart.xz + float2(a - 0.5, b - 0.5) * 0.1;
            away /= max(length(away), 0.05);
            float turn = ((a - 0.5) * 1.9 + sin(_Drift * 0.21 + k) * 0.1) * _Open, tip = (b - 0.5) * 1.3 * _Open;
            float3 q = p - heart;
            q.xz = float2(q.x * cos(turn) - q.z * sin(turn), q.x * sin(turn) + q.z * cos(turn));
            q.xy = float2(q.x * cos(tip) - q.y * sin(tip), q.x * sin(tip) + q.y * cos(tip));
            float3 to = float3(away.x * (0.24 + 0.24 * b), (a - 0.55) * 0.2, away.y * (0.24 + 0.24 * a)) * _Open;
            to += float3(sin(_Drift * 0.31 + k * 1.7), sin(_Drift * 0.27 + k * 2.3), cos(_Drift * 0.23 + k * 1.1)) * 0.016 * _Open;   // they never lie quite still
            return heart + q + to;
        }

        // place: its piece, the piece its other end belongs to, how far along the thread (0 to 1), its side of it (0: no thread, the hull); other: that other end, and which paint.
        struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float4 place : TEXCOORD0; float4 other : TEXCOORD1; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 ship : TEXCOORD1; float4 baked : TEXCOORD2; float3 face : TEXCOORD3; float4 base : TEXCOORD4; float4 glow : TEXCOORD5; float2 thread : TEXCOORD6; };

        Varyings vert(Attributes i)
        {
            Varyings o;
            float3 at = Moved(i.positionOS, i.place.x);
            float is = abs(i.place.w);
            if (is > 0.001)
            {
                float3 end = Moved(i.other.xyz, i.place.y);
                float t = i.place.z;
                float3 along = end - at;
                float span = length(along);
                at += along * t + float3(sin(i.other.w * 7.0 + _Drift * 0.4), -1.2, cos(i.other.w * 5.0 + _Drift * 0.3)) * t * (1.0 - t) * span * 0.35;   // it hangs a little
                float3 across = normalize(cross(along + 1e-4, float3(0.05, 1, 0.02)));
                at += across * i.place.w * (0.0075 + 0.011 * abs(t * 2.0 - 1.0) * abs(t * 2.0 - 1.0)) * saturate(_Open * 5.0);   // thicker where it holds on
            }
            o.ship = i.positionOS;
            o.positionWS = TransformObjectToWorld(at);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.baked = i.color;
            o.face = i.normalOS;
            int paint = (int)(is > 0.001 ? 0.0 : i.other.w + 0.5);
            o.base = _Paints[paint];
            o.glow = float4(_Glows[paint].rgb, 0);
            o.thread = float2(is > 0.001 ? 1.0 : 0.0, i.place.z);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Assets/_Game/Art/Shaders/GDPaint.hlsl"

            // How far the break is from here: the place where the second nearest piece's middle is as near as the own one's.
            float Break(float3 p)
            {
                float best = 9.0, next = 9.0;
                for (int k = 0; k < PIECES; k++)
                {
                    if (k >= (int)(_Pieces + 0.5)) break;
                    float3 off = p - _Hearts[k].xyz;
                    float d = length(off);
                    if (d < best) { next = best; best = d; }
                    else if (d < next) next = d;
                }
                return next - best;
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 normal = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                normal = dot(normal, view) < 0.0 ? -normal : normal;
                bool outside = IS_FRONT_VFACE(face, true, false);
                float open = saturate(_Open * 6.0), size = length(GetObjectToWorldMatrix()._m00_m10_m20);

                float grain = Noise(i.ship * 38.0 + _Seed);
                float edge = exp(-Break(i.ship) * 40.0) * (0.55 + 0.9 * grain);    // the growth shows where it broke
                float flesh = saturate(max(i.thread.x, max(edge, outside ? 0.0 : 0.9)) * open);
                float3 albedo = lerp(i.base.rgb, float3(0.020, 0.009, 0.033) * (0.5 + grain), flesh);
                float vein = smoothstep(0.66, 0.9, grain) * flesh * (outside ? 1.0 : 0.25) * (1.0 - 0.6 * i.thread.x);
                float3 glow = i.glow.rgb * _Alive + float3(0.9, 0.14, 0.58) * vein * (0.08 + 0.92 * _Alive) * 0.5;

                GDPainting p;
                p.albedo = albedo; p.emission = 0.0;
                p.kind = GD_ROCK;
                p.picture = 0;
                p.uv = 0.0;
                p.sides = 0.0;
                p.gloss = GDGloss(i.base.rgb, i.base.w, GD_PAINTED) * (1.0 - flesh);
                p.sharp = 28.0; p.chips = 0.0;
                p.calm = GDCalm(GD_PAINTED) * (1.0 - flesh);
                p.positionWS = i.positionWS; p.normalWS = normal; p.viewWS = view;
                p.pattern = i.ship * size; p.face = i.face;
                p.height = i.positionWS.y - GetObjectToWorldMatrix()._m13;
                p.shade = lerp(i.baked.r, 1.0, 0.5 * flesh);
                p.marks = i.baked.gba * (1.0 - flesh) + flesh;
                p.screen = GetNormalizedScreenSpaceUV(i.positionCS);
                GDStroke t = GDStrokeOf(p);
                return half4(GDLight(p, t, GDCoat(p, t)) + glow, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            half frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
