// A destroyed ship's own model as a wreck (Features/Combat/View/WreckHull.cs): the hull is dented, burnt out and holed, glows in its cracks and torn
// edges until it has cooled, then turns to pale ash that crumbles away from its ends to its heart. The light on it is the models' (GDPaint.hlsl). Everything is worked out from where a point was on the whole ship (_Rest: object to ship, the ship one unit long, its middle at 0), so parts fit together.
Shader "GD/WreckHull"
{
    Properties
    {
        baseColorFactor ("Base colour", Color) = (.3, .3, .3, 1)
        metallicFactor ("Metal", Range(0, 1)) = 0
        _Char ("Burnt", Range(0, 1)) = 0.5
        _Holes ("Holes", Range(0, 1)) = 0.2
        _Cracks ("Glowing cracks", Range(0, 1)) = 0.3
        _Dent ("Dents", Float) = 0.03
        _Heat ("Heat left", Range(0, 1)) = 1
        _Ash ("Crumbled to ash", Range(0, 1)) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 baseColorFactor;
            float metallicFactor, _Char, _Holes, _Cracks, _Dent, _Heat, _Ash, _Seed;
        CBUFFER_END
        float4x4 _Rest, _Back;   // object to ship, ship to object (a property block's: each part of the ship has its own)

        float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

        float Noise(float3 p)
        {
            float3 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 ship : TEXCOORD1; float4 baked : TEXCOORD2; float3 pattern : TEXCOORD3; float3 face : TEXCOORD4; };

        Varyings vert(Attributes i)
        {
            Varyings o;
            o.ship = mul(_Rest, float4(i.positionOS, 1)).xyz;
            float3 q = o.ship * 5.0 + _Seed;
            float3 push = float3(Noise(q), Noise(q + 31.7), Noise(q + 67.3)) - 0.5;
            push -= normalize(o.ship + 1e-4) * saturate(Noise(q * 0.7 + 11.0) - 0.45) * 1.6;   // bashed in here and there
            o.positionWS = TransformObjectToWorld(i.positionOS + mul((float3x3)_Back, push * (_Dent + _Ash * 0.09)));   // ash loosens
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.baked = i.color;   // shade, edge marks
            float4x4 m = GetObjectToWorldMatrix();
            o.pattern = i.positionOS * length(float3(m._m00, m._m10, m._m20));   // before the dents, so the brush stays on the hull
            o.face = i.normalOS;
            return o;
        }

        // How far the point is from the next hole, and from where the hull has crumbled to (below 0: gone).
        float2 Left(float3 p)
        {
            float hole = (1.0 - _Holes * 0.42) - (Noise(p * 6.0 + _Seed + 5.0) * 0.8 + Noise(p * 21.0 + _Seed) * 0.2);
            float crumb = Noise(p * 11.0 + _Seed + 20.0) * 0.45 + Noise(p * 42.0 + _Seed) * 0.35 + saturate(1.0 - length(p) * 1.6) * 0.2;
            return float2(hole * 0.25, crumb + 0.02 - _Ash * 1.05);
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

            half4 frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 left = Left(i.ship);
                clip(min(left.x, left.y));
                float edge = left.x;
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 normal = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));   // the dents bend the panels: each is lit as it lies now
                normal = dot(normal, view) < 0.0 ? -normal : normal;
                bool outside = IS_FRONT_VFACE(face, true, false);

                float grain = Noise(i.ship * 34.0 + _Seed), cloud = Noise(i.ship * 5.0 + _Seed + 9.0) * 0.6 + Noise(i.ship * 13.0 + _Seed) * 0.4;
                float burnt = saturate((_Char * 1.5 - cloud) * 3.0 + exp(-edge * 26.0) * (0.5 + _Char) + grain * 0.15);
                float3 albedo = lerp(baseColorFactor.rgb * (0.7 + 0.3 * grain), 0.007 + 0.016 * grain, burnt * 0.96);
                if (!outside) albedo = 0.02 + 0.04 * grain * cloud;
                float ash = saturate(_Ash * 5.0) * saturate(0.35 + (0.3 - left.y) * 3.0);   // pale first where it is about to go
                albedo = lerp(albedo, 0.1 + 0.13 * grain, ash);

                // embers: a thin line of fire on every torn edge, and cracks in the burnt skin
                float spark = Noise(i.ship * 70.0 + _Seed);
                float rim = exp(-edge * 120.0) * (0.15 + 1.5 * grain * spark + 0.35 * spark);
                float vein = 1.0 - smoothstep(0.0, 0.035, abs(Noise(i.ship * 15.0 + _Seed + 3.0) - 0.5));
                float fire = rim + vein * burnt * _Cracks * (0.35 + 0.9 * spark) * smoothstep(0.5, 0.8, cloud + _Cracks * 0.15);
                fire = saturate(fire * (0.75 + 0.35 * sin(_Time.y * 1.7 + grain * 9.0)) * 1.25 * _Heat - saturate(1.0 - _Heat) * 0.35);
                float3 glow = (fire > 0.6 ? lerp(float3(2.6, 0.75, 0.1), float3(3.4, 2.0, 0.8), (fire - 0.6) * 2.5) : lerp(float3(0.25, 0.015, 0.0), float3(2.6, 0.75, 0.1), fire / 0.6)) * fire;
                if (!outside) glow += float3(0.42, 0.06, 0.006) * exp(-edge * 24.0) * (0.2 + 1.3 * grain * spark) * _Heat * _Heat;

                GDPainting p;
                float sound = (1.0 - burnt) * (1.0 - ash);   // what is left of the paint: calm and shining as on the ship; soot and ash are neither
                p.albedo = albedo; p.emission = 0.0;
                p.kind = GD_ROCK;
                p.picture = 0;
                p.uv = 0.0;
                p.sides = 0.0;
                p.gloss = GDGloss(baseColorFactor.rgb, metallicFactor, GD_PAINTED) * sound;
                p.sharp = 28.0; p.chips = 0.0;
                p.calm = GDCalm(GD_PAINTED) * sound;
                p.positionWS = i.positionWS; p.normalWS = normal; p.viewWS = view;
                p.pattern = i.pattern; p.face = i.face;
                p.height = i.positionWS.y - GetObjectToWorldMatrix()._m13;
                p.shade = lerp(i.baked.r, 1.0, 0.65 * max(burnt, ash));   // soot and ash cover the baked shade too
                p.marks = i.baked.gba;
                p.screen = GetNormalizedScreenSpaceUV(i.positionCS);
                GDStroke t = GDStrokeOf(p);
                t.brush.b = lerp(t.brush.b, 0.5, ash);   // ash is neither warm nor cool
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
            half frag(Varyings i) : SV_Target { float2 left = Left(i.ship); clip(min(left.x, left.y)); return 0; }
            ENDHLSL
        }
    }
}
