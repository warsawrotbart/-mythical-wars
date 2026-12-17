Shader "MythicalWars/HamletSoil"
{
    Properties { _MainTex("Ground", 2D) = "white" {} _Trails("Trail mask", 2D)="black" {} _TrailUV("World trail transform",Vector)=(0.009765625,-0.01203125,0.12524414,0.21923828) _RoadPreview("Road preview mode",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            sampler2D _MainTex, _Trails;
            float4 _TrailUV; float _RoadPreview;
            struct V { float4 position:POSITION; };
            struct F { float4 clip:SV_POSITION; float2 p:TEXCOORD0; };
            F Vert(V v)
            {
                F o;
                float3 w=TransformObjectToWorld(v.position.xyz);
                o.clip=TransformWorldToHClip(w);
                o.p=w.xz;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half3 sampleTile(float2 p,float2 cell)
            {
                // Reflected repeats stay inside the cell including on atlas seams.
                float2 local=abs(frac(p*.5)*2-1);
                return tex2D(_MainTex,cell+.008+local*.484).rgb;
            }
            half4 Frag(F f):SV_Target
            {
                float2 p=f.p;
                float3 m=tex2D(_Trails,p*_TrailUV.xy+_TrailUV.zw).rgb;
                float large=noise(p*.23), fine=noise(p*4.2), mid=noise(p*1.35);
                float2 warp=float2(large,noise(p*.35))*.32;
                float2 uv=mul(float2x2(.883,-.469,.469,.883),p)/3.9+warp;
                half3 grass=sampleTile(uv,float2(0,.5));
                half3 dry=sampleTile(uv.yx*.84+.23,float2(.5,.5));
                half3 soil=sampleTile(uv*.78,float2(0,0));
                half3 gravel=sampleTile(uv.yx*.74,float2(.5,0));
                float edge=m.r+(mid-.5)*.24+(fine-.5)*.22+(grass.g-.14)*1.12;
                float rut=1-smoothstep(.015,.14,abs(m.r-.67+(mid-.5)*.14));
                float path=smoothstep(.19,.57,edge);
                half3 field=lerp(grass,dry,saturate(.07+.36*m.b+.5*large*mid+.48*smoothstep(.02,.46,edge)));
                field*=half3(.79,1.02,1.26)*(.63+.58*large+.24*fine);
                half3 track=lerp(soil*1.29,gravel,saturate(.12+.26*rut+.50*mid));
                if(_RoadPreview>1.5)
                {
                    float uncut=smoothstep(.04,.77,m.r);
                    float alpha=uncut*smoothstep(-.02,.52,m.r+(mid-.5)*.24+(fine-.5)*.16);
                    clip(alpha-.018);
                    half3 wheel=lerp(track*.75,track*(.96+.19*large),smoothstep(.15,.55,mid*.75+fine*.25));
                    return half4(wheel,alpha);
                }
                if(_RoadPreview>.5) return half4(field,1);
                half3 rgb=lerp(field,track,path);
                return half4(rgb*lerp(half3(1,1,1),half3(.36,.45,.51),m.g),1);
            }
            ENDHLSL
        }
    }
}
