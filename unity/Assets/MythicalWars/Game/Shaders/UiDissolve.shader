// A picture that burns away: noise eats it from the bottom up, the edge of the hole glows.
Shader "MythicalWars/UI Dissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Dissolve ("Dissolve", Range(0, 1)) = 0
        _MatteGray ("Matte frame finish", Float) = 0
        _Bronze ("Bronze frame detail", Float) = 0
        _RogueTint ("Rogue class color", Vector) = (.2862745,.2078431,.1294118,1)
        _FrameReference ("Original card frame", 2D) = "black" {}
        _Silver ("Silver dragon", Float) = 0
        _Embroidery ("Embroidered banner emblem", Float) = 0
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
            sampler2D _FrameReference;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _Dissolve;
            float _MatteGray;
            float _Bronze;
            half4 _RogueTint;
            float _Silver;
            float _Embroidery;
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

            half3 BronzeDetail(half3 body, half3 original)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                original = LinearToGammaSpace(original);
                #endif
                half light = dot(original, half3(.2126, .7152, .0722));
                half metal = smoothstep(.037, .095, original.r - original.b) * smoothstep(.12, .23, original.r);
                half3 bronze = lerp(half3(.25, .156, .095), half3(.75, .55, .316), smoothstep(.17, .65, light));
                #ifndef UNITY_COLORSPACE_GAMMA
                bronze = GammaToLinearSpace(bronze);
                #endif
                return lerp(body, bronze, metal);
            }

            half4 EmbroideredIcon(float2 uv)
            {
                // Sample inside the old metal ring and finish the cloth with a stitched edge.
                float2 offset = uv - .5;
                float radius = length(offset);
                half4 motif = tex2D(_MainTex, .5 + offset * .86);
                #ifndef UNITY_COLORSPACE_GAMMA
                motif.rgb = LinearToGammaSpace(motif.rgb);
                #endif
                float2 thread = float2(uv.x - uv.y * .38, uv.y + uv.x * .60);
                float row = floor(thread.y * 19);
                float strand = frac(thread.y * 19);
                float loop = frac(thread.x * 11 + row * .5);
                half ridge = smoothstep(.10, .36, strand) * (1 - smoothstep(.64, .92, strand));
                half running = smoothstep(.06, .23, loop) * (1 - smoothstep(.73, .94, loop));
                half stitchTone = (ridge - .45) * .155 + (running - .55) * .075 + (noise(uv * 57) - .5) * .065;
                half3 dyed = saturate(motif.rgb * .86 + half3(.058, .047, .035) + stitchTone);

                half fill = (1 - smoothstep(.431, .454, radius)) * motif.a;
                float seam = frac(atan2(offset.y, offset.x + .00001) * (24 / 6.2831853) + .5);
                half stitch = smoothstep(.08, .20, seam) * (1 - smoothstep(.73, .88, seam));
                half hem = smoothstep(.423, .441, radius) * (1 - smoothstep(.478, .494, radius));
                half3 cotton = lerp(half3(.29, .20, .13), half3(.76, .63, .45), stitch);
                half3 color = lerp(dyed, cotton, hem);
                #ifndef UNITY_COLORSPACE_GAMMA
                color = GammaToLinearSpace(color);
                #endif
                return half4(color, max(fill, hem * (.55 + stitch * .45)));
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 color = (_Embroidery > .5 ? EmbroideredIcon(i.texcoord) : tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;
                if (_MatteGray > .5)
                {
                    half3 frame = color.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    frame = LinearToGammaSpace(frame);
                    #endif
                    half light = dot(frame, half3(.2126, .7152, .0722));
                    // Keep the frame's texture in the midtones without lifting the whole surface.
                    half gray = .24 + .38 * smoothstep(.035, .43, light);
                    half tone = saturate((gray - .24) / .38);
                    half3 matte = _MatteGray > 3.5
                        ? _RogueTint.rgb * lerp(.55, 1.75, tone)
                        : _MatteGray > 2.5
                            ? lerp(half3(.06, .12, .23), half3(.22, .44, .72), tone)
                            : gray + (_MatteGray > 1.5
                                ? half3(-.052, .025, -.075)
                                : half3(.009, .004, -.004));
                    #ifndef UNITY_COLORSPACE_GAMMA
                    matte = GammaToLinearSpace(matte);
                    #endif
                    color.rgb = matte;
                }
                if (_Bronze > .5)
                    color.rgb = BronzeDetail(color.rgb, tex2D(_FrameReference, i.texcoord).rgb);
                if (_Silver > .5)
                {
                    half light = dot(color.rgb, half3(.2126, .7152, .0722));
                    color.rgb = saturate(light * half3(.94, 1, 1.05) * 1.13);
                }
                if (_Dissolve > .0001)
                {
                    float2 p = i.texcoord * _NoiseScale + _Seed;
                    float grain = noise(p) * .6 + noise(p * 2.3 + 7.1) * .3 + noise(p * 5.1 + 3.7) * .1;
                    // What is left of the picture at this point: below zero it is gone.
                    float left = lerp(grain, i.texcoord.y, _Rise) - (_Dissolve * (1 + _EdgeWidth) - _EdgeWidth);
                    float alive = smoothstep(0, .015, left);
                    float edge = (1 - smoothstep(0, _EdgeWidth, left)) * alive;
                    color.rgb = lerp(color.rgb, color.rgb * .25, edge) + _EdgeColor.rgb * edge * edge * _EdgeGlow;
                    color.a *= alive;
                }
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
