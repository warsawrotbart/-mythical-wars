Shader "MythicalWars/Story Shade"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Offset -2,-2
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            F Vert(V v)
            {
                F o;
                o.pos=TransformObjectToHClip(v.pos.xyz);
                o.uv=v.uv*2-1;
                return o;
            }
            half4 Frag(F f):SV_Target
            {
                return half4(.025,.018,.014,.52*(1-smoothstep(.12,1,dot(f.uv,f.uv))));
            }
            ENDHLSL
        }
    }
}
