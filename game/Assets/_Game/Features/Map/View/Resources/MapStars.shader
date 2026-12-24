// The dots of the Universe map's galaxies (Features/Map/View/MapStars.cs). The four corners of a dot lie on its middle in the mesh; here they are spread to its size in real pixels, so the canvas zooms without a new mesh.
// uv: the corner (-1 or 1, twice), the dot's size at zoom 1 in pixels, the phase of its breath.
Shader "GD/MapStars"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Zoom ("Zoom", Float) = 1
        _PixelsPerUnit ("Pixels per GUI unit", Float) = 1
        _Turn ("Breath, 0 to 1", Float) = 0
        _Twinkle ("Depth of the breath", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Pass
        {
            Name "MapStars"
            Cull Off
            Lighting Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            float4 _ClipRect;
            float _Zoom, _PixelsPerUnit, _Turn, _Twinkle;

            struct Attributes { float4 pos : POSITION; float4 colour : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 clipPos : SV_POSITION; float4 colour : COLOR; float4 dot : TEXCOORD0; float2 canvas : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                // far out a dot shrinks with the canvas to one pixel and then fades, near it grows more slowly than the canvas
                float size = i.uv.z * (_Zoom < 1 ? _Zoom : sqrt(_Zoom));
                float shown = max(size, 1);
                float still = 1 - smoothstep(0, .1, abs(_Zoom - 1));   // 1 at zoom 1: the dot sits on whole pixels with hard edges; else it glides, with soft ones
                float reach = shown * .5 + 1;
                float2 canvas = i.pos.xy + i.uv.xy * reach / _PixelsPerUnit;

                float4 middle = UnityObjectToClipPos(i.pos);
                float2 at = (middle.xy / middle.w * .5 + .5) * _ScreenParams.xy;
                float2 whole = floor(at + .25) + fmod(i.uv.z, 2) * .5;   // an odd dot lies on the middle of a pixel, an even one on a corner; a quarter keeps a dot on a pixel's edge from falling either way
                o.clipPos = UnityObjectToClipPos(float4(canvas, i.pos.z, 1));
                o.clipPos.xy += (whole - at) * still * 2 / _ScreenParams.xy * middle.w;

                o.canvas = canvas;
                o.dot = float4(i.uv.xy * reach, shown * .5, still);
                float faint = size / shown;
                float breath = 1 - _Twinkle * (.5 + .5 * sin(6.2831853 * (_Turn + i.uv.w)));
                o.colour = i.colour;
                o.colour.a *= faint * sqrt(faint) * breath;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float away = length(i.dot.xy);
                float cover = lerp(saturate(i.dot.z + .5 - away), step(away, i.dot.z), i.dot.w);
                float4 c = i.colour;
                c.a *= cover;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.canvas, _ClipRect);
                #endif
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
