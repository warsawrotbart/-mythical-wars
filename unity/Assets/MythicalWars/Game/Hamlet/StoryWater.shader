Shader "MythicalWars/Story Water"
{
    Properties { _BaseColor("Water", Color)=(.2,.45,.48,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct V {float4 pos:POSITION;};
            struct F {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            F Vert(V v)
            {
                F o;
                float3 w=TransformObjectToWorld(v.pos.xyz);
                o.pos=TransformWorldToHClip(w);
                o.uv=w.xz;
                return o;
            }
            float RandomCell(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Waves(float2 uv)
            {
                float2 a=floor(uv), f=frac(uv);
                f=f*f*(3-2*f);
                return lerp(lerp(RandomCell(a),RandomCell(a+float2(1,0)),f.x),
                    lerp(RandomCell(a+float2(0,1)),RandomCell(a+1),f.x),f.y);
            }
            half4 Frag(F f):SV_Target
            {
                float2 p=f.uv;
                float t=_Time.y*.23;
                float d=Waves(p*.33+t*.17);
                float ripple=Waves(p*float2(1.7,10)+float2(-t,d*2+t*.38));
                float crest=smoothstep(.70,.92,ripple)*smoothstep(.42,.91,d);
                half3 col=_BaseColor.rgb*(.62+.5*d+.18*ripple)+half3(.4,.55,.49)*crest;
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
