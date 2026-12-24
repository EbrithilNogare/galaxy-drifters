// The lines of the Universe map (Features/Map/View/MapLinks.cs). The mesh holds only their ends; here they get their width, and the dashes are cut, in GUI units of the screen, so the canvas zooms without a new mesh.
// uv: from the line's middle to this side of it, how far along the line, the dashes (tenths of a unit from one to the next, and after the point the part that is lit; 0: none).
Shader "GD/MapLinks"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Zoom ("Zoom", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Pass
        {
            Name "MapLinks"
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
            float _Zoom;

            struct Attributes { float4 pos : POSITION; float4 colour : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 clipPos : SV_POSITION; float4 colour : COLOR; float2 canvas : TEXCOORD0; float2 dashes : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.canvas = i.pos.xy + i.uv.xy;
                o.clipPos = UnityObjectToClipPos(float4(o.canvas, i.pos.z, 1));
                float every = floor(i.uv.w) * .1;
                o.dashes = float2(every > 0 ? i.uv.z * _Zoom / every : 0, every > 0 ? frac(i.uv.w) : 1);
                o.colour = i.colour;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float4 c = i.colour;
                c.a *= step(frac(i.dashes.x), i.dashes.y);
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
