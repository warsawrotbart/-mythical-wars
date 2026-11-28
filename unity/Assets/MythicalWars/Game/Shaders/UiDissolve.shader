// A picture that burns away: noise eats it from the bottom up, the edge of the hole glows.
Shader "MythicalWars/UI Dissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _EdgeColor ("Edge Color", Color) = (1, .5, .15, 1)
        _EdgeWidth ("Edge Width", Range(0, .5)) = .12
        _EdgeGlow ("Edge Glow", Float) = 4
        _NoiseScale ("Noise Scale", Float) = 7
        _Rise ("Rise", Range(0, 1)) = .45
        _Seed ("Seed", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _Dissolve;
            half4 _EdgeColor;
            float _EdgeWidth;
            float _EdgeGlow;
            float _NoiseScale;
            float _Rise;
            float _Seed;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = hash(cell);
                float b = hash(cell + float2(1, 0));
                float c = hash(cell + float2(0, 1));
                float d = hash(cell + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 color = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;
                float2 p = i.texcoord * _NoiseScale + _Seed;
                float grain = noise(p) * .6 + noise(p * 2.3 + 7.1) * .3 + noise(p * 5.1 + 3.7) * .1;
                // What is left of the picture at this point: below zero it is gone.
                float left = lerp(grain, i.texcoord.y, _Rise) - (_Dissolve * (1 + _EdgeWidth) - _EdgeWidth);
                float alive = smoothstep(0, .015, left);
                float edge = (1 - smoothstep(0, _EdgeWidth, left)) * alive * step(.0001, _Dissolve);
                color.rgb = lerp(color.rgb, color.rgb * .25, edge) + _EdgeColor.rgb * edge * edge * _EdgeGlow;
                color.a *= alive;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
