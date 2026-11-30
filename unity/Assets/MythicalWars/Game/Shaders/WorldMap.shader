// Карта мира: один фон, оживлённый масками.
// _MaskTex: R — вода, G — кроны, B — окна и огни, A — область карты (без рамки и HUD).
// _FlowTex: RG — направление течения (0.5 — ноль), B — скорость, A — что не темнеет ночью.
Shader "MythicalWars/World Map"
{
    Properties
    {
        [MainTexture] _MainTex ("Map", 2D) = "white" {}
        _MaskTex ("Mask (R water, G trees, B lights, A map area)", 2D) = "black" {}
        _FlowTex ("Flow (RG dir, B speed, A night glow)", 2D) = "gray" {}

        _FlowSpeed ("Water: cycles per second", Float) = 0.45
        _FlowReach ("Water: travel per cycle, map heights", Float) = 0.045
        _FlowDistort ("Water: distortion, px", Float) = 1.6
        _RippleScale ("Water: ripple scale", Float) = 90
        _Sparkle ("Water: sparkle", Float) = 0.55

        _Sway ("Trees: sway, px", Float) = 0.9
        _WindSpeed ("Trees: gust speed", Float) = 0.12

        _CloudShadow ("Clouds: shadow", Range(0, 1)) = 0.22
        _CloudScale ("Clouds: scale", Float) = 2.2
        _CloudSpeed ("Clouds: speed", Float) = 0.012

        _Night ("Night", Range(0, 1)) = 0
        _NightTint ("Night tint", Color) = (0.32, 0.4, 0.68, 1)
        _LightColor ("Lights color", Color) = (1, 0.72, 0.35, 1)

        // Время карты без масштаба, задаёт WorldMapWorld: темп и пауза боя её не ускоряют и не останавливают.
        [HideInInspector] _MapTime ("Map time, s", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
            TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float _FlowSpeed, _FlowReach, _FlowDistort, _RippleScale, _Sparkle;
                float _Sway, _WindSpeed;
                float _CloudShadow, _CloudScale, _CloudSpeed;
                float _Night;
                float _MapTime;
                float4 _NightTint, _LightColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 4; k++) { s += a * Noise(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return s;
            }

            // Рябь, которую течение несёт вдоль русла: два сдвинутых по фазе слоя,
            // чтобы скрыть момент, когда слой возвращается к началу.
            float2 Ripple(float2 uv, float2 flow, float speed, float t)
            {
                float2 aspect = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                // блики на картине — горизонтальные штрихи, поэтому шум вытянут по горизонтали
                float2 stretch = _RippleScale * float2(0.45, 1.5);
                float2 base = uv * aspect;
                float ph0 = frac(t * _FlowSpeed), ph1 = frac(t * _FlowSpeed + 0.5);
                float w0 = 1 - abs(1 - 2 * ph0);
                float2 reach = flow * speed * _FlowReach;
                float2 p0 = (base - reach * ph0) * stretch, p1 = (base - reach * ph1) * stretch + 0.37;
                float n0 = Noise(p0) * 0.65 + Noise(p0 * 2.7) * 0.35;
                float n1 = Noise(p1) * 0.65 + Noise(p1 * 2.7) * 0.35;
                float m0 = Noise(p0 * 1.3 + 9.1), m1 = Noise(p1 * 1.3 + 9.1);
                return float2(lerp(n1, n0, w0), lerp(m1, m0, w0));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _MapTime;
                float2 uv = i.uv;
                float2 px = _MainTex_TexelSize.xy;

                half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv);
                half4 flowS = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, uv);
                float2 flow = flowS.rg * 2 - 1;
                float speed = flowS.b * 1.5;
                float water = mask.r, trees = mask.g, mapArea = mask.a;

                // Вода: картинка «плывёт» под рябью.
                float2 rip = Ripple(uv, flow, speed + 0.15, t);
                float2 offset = (rip - 0.5) * 2 * _FlowDistort * px * water * water;

                // Кроны: порывы ветра проходят по карте волной, каждое дерево качается в своей фазе.
                float gust = Noise(float2(uv.x * 3 - t * _WindSpeed * 3, uv.y * 2));
                float phase = Noise(uv * 160) * 6.2831;
                float sway = sin(t * 2.1 + phase) * (0.35 + 0.9 * gust);
                offset += float2(sway, sway * 0.25) * _Sway * px * trees;

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + offset);

                // Блики на воде: редкие яркие точки ряби.
                float glint = pow(saturate(rip.x * 1.25 - 0.2), 7) * _Sparkle * water;
                float shimmer = 0.5 + 0.5 * sin(t * 3 + rip.y * 12);
                col.rgb += glint * shimmer * half3(1, 0.97, 0.88);

                // Тени облаков ползут по всей карте, рамку и HUD не трогают.
                float2 aspect = float2(_MainTex_TexelSize.z / _MainTex_TexelSize.w, 1);
                float cloud = Fbm(uv * aspect * _CloudScale + float2(t * _CloudSpeed, t * _CloudSpeed * 0.35));
                float shadow = smoothstep(0.48, 0.72, cloud) * _CloudShadow * mapArea;
                col.rgb *= 1 - shadow;
                col.rgb *= 1 + (1 - smoothstep(0.3, 0.55, cloud)) * 0.06 * mapArea;

                // Ночь: карта темнеет и синеет, окна и огни мерцают.
                float flicker = 0.75 + 0.25 * Noise(float2(t * 7, uv.x * 300 + uv.y * 170));
                half3 night = col.rgb * _NightTint.rgb * 0.55;
                col.rgb = lerp(col.rgb, night, _Night * mapArea * (1 - flowS.a * 0.85));
                col.rgb += mask.b * _LightColor.rgb * flicker * (0.15 + 1.1 * _Night) * mapArea;

                return col * i.color;
            }
            ENDHLSL
        }
    }
}
