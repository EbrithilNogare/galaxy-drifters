// Every planet, gas giant and moon (docs/design/06-art-style.md → Camera and light): soft ground on the model's own faces, one draw. The colours come from data/light.json → paint.planets through a small ramp picture
// (Core/View PlanetLook), all noise from the brush picture that every model shares (_GDBrush: r patches, b slow drift, a grain): 9 (rock), 6 (gas) or 12 (Earth) reads of it a pixel, no noise is worked out.
// Relief costs one more read a little nearer to the light: the difference is the slope toward it, all that the light needs. Everything is worked out on the ball itself, turned so that its axis is y (_Turn).
Shader "GD/Planet"
{
    Properties
    {
        [NoScaleOffset] _Ramp ("Colours", 2D) = "white" {}
        _Kind ("0 rock, 1 gas, 2 ground from the model with a sky", Float) = 0
        _Dusk ("How far day reaches round", Float) = 0.12
        _Tint ("Tint, mute", Vector) = (1, 1, 1, 0)
        _Turn ("The turn that puts the axis on y", Vector) = (0, 0, 0, 1)
        _Seed ("Its place in the noise, haze", Vector) = (0, 0, 0, 0)
        _Ground ("Relief, craters, night, air", Vector) = (1, 0, 0.3, 0)
        _Cap ("Pole cap or storm: colour, where", Vector) = (1, 1, 1, 2)
        _Cloud ("Clouds: colour, cover", Vector) = (1, 1, 1, 0)
        _Sky ("Cloud shadow, turns a second, storm size", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Turn, _Seed, _Ground, _Cap, _Cloud, _Sky;
            float _Kind, _Dusk;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            TEXTURE2D(_Ramp); SAMPLER(sampler_Ramp);
            TEXTURE2D(_GDBrush); SAMPLER(sampler_GDBrush);
            float4 _GDKeyDir, _GDKey, _GDShadow, _GDAir, _GDDim;
            #define CRATERS 12
            float4 _GDCraters[CRATERS];   // where on the ball, how wide

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ball : TEXCOORD0;      // the place on the ball, its axis on y
                float3 light : TEXCOORD1;     // the way to the light, turned the same
                float3 eye : TEXCOORD2;       // the way to the camera, turned the same
                float4 ground : TEXCOORD3;    // the model's own colour, a: how much it is land
                float4 drift : TEXCOORD4;     // sine and cosine of how far the clouds have come: two layers
            };

            float3 Turned(float3 v) { float3 t = 2.0 * cross(_Turn.xyz, v); return v + _Turn.w * t + cross(_Turn.xyz, t); }

            Varyings vert(float3 positionOS : POSITION, float4 color : COLOR)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(positionOS);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.ball = Turned(positionOS);
                o.light = Turned(normalize(TransformWorldToObjectDir(_GDKeyDir.xyz)));
                o.eye = Turned(TransformWorldToObjectDir(GetWorldSpaceNormalizeViewDir(positionWS)));
                o.ground = color;
                float2 turn = frac(_Time.y * _Sky.y * float2(1.0, 1.31)) * TWO_PI;
                o.drift = float4(sin(turn), cos(turn)).xzyw;
                return o;
            }

            // The brush on a ball: from three sides, blended.
            float4 Read(float3 p, float3 n, float scale, float3 shift)
            {
                float3 w = n * n; w *= w; w /= w.x + w.y + w.z;
                p = p * scale + shift;
                return SAMPLE_TEXTURE2D(_GDBrush, sampler_GDBrush, p.zy) * w.x + SAMPLE_TEXTURE2D(_GDBrush, sampler_GDBrush, p.xz + 0.37) * w.y + SAMPLE_TEXTURE2D(_GDBrush, sampler_GDBrush, p.xy + 0.71) * w.z;
            }

            float3 Ramp(float at) { return SAMPLE_TEXTURE2D(_Ramp, sampler_Ramp, float2(at, 0.5)).rgb; }
            float Light(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
            float3 Tinted(float3 c) { return lerp(c, Light(c), _Tint.w) * _Tint.rgb; }
            float Height(float4 t) { return t.r * 0.6 + t.a * 0.3 + t.b * 0.35; }
            float3 Drifted(float3 v, float2 turn) { return float3(turn.y * v.x + turn.x * v.z, v.y, turn.y * v.z - turn.x * v.x); }

            float Clouds(float3 p, float3 bend)
            {
                float4 t = Read((p + bend) * float3(1.0, 1.75, 1.0), p, 0.36, _Seed.zxy);
                return t.b * 0.38 + t.r * 0.44 + t.a * 0.18;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.ball), light = normalize(i.light);
                float sun = dot(n, light), slope = 0.0, shaded = 1.0, white = 0.0;
                float3 along = light - n * sun, color;
                float2 cap = 0.0;   // toward the light on the ground
                const float reach = 0.013;
                UNITY_BRANCH if (_Kind < 0.5)
                {
                    float4 near = Read(n, n, 0.8, _Seed.yzx), lit = Read(n + along * reach, n, 0.8, _Seed.yzx);
                    float4 wide = Read(n + (near.rba - 0.5) * 0.35, n, 0.23, _Seed.xyz);
                    float dust = 0.5 + (wide.b * 0.42 + wide.r * 0.36 + near.r * 0.22 - 0.5) * 2.6;
                    slope = (Height(lit) - Height(near)) * 2.6;
                    float floors = 0.0, rims = 0.0;
                    for (int k = 0; k < CRATERS; k++)
                    {
                        float3 away = n - _GDCraters[k].xyz;
                        float far = max(length(away), 1e-4), x = far / _GDCraters[k].w + (near.r - 0.5) * 0.12, on = step(k + 0.5, _Ground.y);
                        float bowl = saturate(1.0 - x), rim = exp(-pow((x - 1.0) * 5.5, 2.0));
                        slope += on * dot(away / far, along) * (smoothstep(0.0, 0.8, x) * smoothstep(1.0, 0.85, x) * 0.6 - rim * (x - 1.0) * 5.0);
                        floors += on * smoothstep(0.0, 0.35, bowl); rims += on * rim;
                    }
                    color = Ramp(dust - floors * 0.16 + rims * 0.07 + (near.a - 0.5) * 0.2);
                    cap = float2(smoothstep(-0.012, 0.02, n.y - _Cap.w + (near.r - 0.5) * 0.09 + (wide.r - 0.5) * 0.1), near.a);
                }
                else UNITY_BRANCH if (_Kind < 1.5)
                {
                    float4 wide = Read(n, n, 0.3, _Seed.xyz);
                    float3 flow = Drifted(n, i.drift.xy);
                    float high = n.y + (wide.r - 0.5) * 0.085 + (wide.b - 0.5) * 0.05;
                    float4 streak = Read(float3(flow.x, high * 7.0, flow.z), float3(n.x, n.y * n.y * n.y, n.z), 0.17, _Seed.yzx);
                    float strands = streak.r * 0.6 + streak.a * 0.4 - 0.5;
                    color = Ramp(high * 0.5 + 0.5 + strands * 0.022) * (1.0 + strands * 0.5);
                    float2 storm = float2(atan2(n.x, n.z) - _Sky.w, high - _Cap.w) / float2(_Sky.z, _Sky.z * 0.17);   // a long oval, seen from the game's camera
                    float inside = length(storm) + strands * 0.9;
                    color = lerp(color, _Cap.rgb * (1.0 + strands * 1.1 + 0.2 * storm.y), smoothstep(1.05, 0.55, inside));
                }
                else
                {
                    float4 near = Read(n, n, 0.85, _Seed.xyz);
                    float tone = near.r * 0.6 + near.a * 0.4 - 0.5;
                    color = i.ground.rgb * (1.0 + tone * lerp(0.35, 1.1, i.ground.a)) * lerp(1.0, float3(1.0 + (near.b - 0.5) * 0.7, 1.0, 1.0 - (near.b - 0.5) * 0.5), i.ground.a);
                    slope = -tone * 0.5 * i.ground.a;
                }
                color = Tinted(color);
                color = lerp(color, _Cap.rgb * lerp(_Tint.rgb, Light(_Tint.rgb), 0.8) * (0.86 + 0.28 * cap.y), cap.x);   // ice takes little of the tint

                UNITY_BRANCH if (_Cloud.w > 0.0)
                {
                    float3 one = Drifted(n, i.drift.xy), two = Drifted(n, i.drift.zw), way = Drifted(along, i.drift.xy);
                    float4 puffs = Read(two, two, 1.15, _Seed.xyz);
                    float3 bend = (puffs.rbg - 0.5) * 0.16;
                    float thin = 1.0 - _Cloud.w, fluff = (puffs.r - 0.5) * 0.16 + (puffs.a - 0.5) * 0.12;
                    float here = Clouds(one, bend) + fluff, there = Clouds(one + way * 0.065, bend) + fluff;
                    white = smoothstep(thin, thin + 0.13 + 0.16 * _Seed.w, here) * (1.0 - 0.3 * _Seed.w);   // in haze the clouds are thin veils
                    shaded = 1.0 - _Sky.x * smoothstep(thin - 0.02, thin + 0.09, there) * (1.0 - white);
                    color = lerp(color * shaded, _Cloud.rgb * _Tint.rgb * (1.0 - 0.9 * saturate(there - here) * 3.0 - 0.1 * saturate((thin + 0.16 - here) * 6.0)), white);
                    slope *= 1.0 - white;
                }

                color = lerp(color, lerp(Light(color), _Tint.rgb * 0.3, 0.4), 0.45 * _Seed.w);   // the haze: every colour a step toward one pale dust of the planet's own tint

                float edge = smoothstep(-_Dusk - 0.15, 0.1, sun) * (1.0 - 0.8 * smoothstep(0.2, 0.9, sun));   // where day meets night the relief shows most, in the night none
                float day = smoothstep(-_Dusk, 1.0, sun - clamp(slope * _Ground.x, -0.5, 0.5) * edge);
                color *= lerp(_GDShadow.rgb * _Ground.z * _GDDim.x, _GDKey.rgb * _GDDim.y, day);
                float grazing = 1.0 - saturate(dot(n, normalize(i.eye)));
                color *= 1.0 - 0.85 * _Seed.w * grazing * sqrt(grazing);   // in haze the rim fades into space
                color += _GDAir.rgb * (_Ground.w * (0.12 + 0.88 * day) * (pow(grazing, 3.0) + 0.02));
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float3 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
