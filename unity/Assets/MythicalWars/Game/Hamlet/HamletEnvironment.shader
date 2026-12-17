Shader "MythicalWars/Hamlet/Environment Surface"
{
    Properties { _Tint("Tint",Color)=(.48,.29,.15,1) _Kind("Surface",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Kind;
            CBUFFER_END
            struct V { float4 position:POSITION; float3 normal:NORMAL; };
            struct F { float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; };
            F Vert(V v) { F o; o.p=TransformObjectToWorld(v.position.xyz); o.clip=TransformWorldToHClip(o.p); o.n=TransformObjectToWorldNormal(v.normal); return o; }
            float H(float2 p){return frac(sin(dot(p,float2(27.17,93.61)))*43758.5453);}
            float N(float2 p) {float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);}
            half4 Frag(F f):SV_Target
            {
                float3 n=normalize(f.n);
                float horizontal=lerp(f.p.x,f.p.z,step(abs(n.z),abs(n.x)));
                float shade=.68+.32*saturate(dot(n,normalize(float3(-.6,.88,.36))));
                float grain=N(float2(horizontal*2,f.p.y*45));
                float seamPhase=frac((f.p.y+N(float2(horizontal*.8,f.p.y*.3))*.014)*4.7);
                float wood=(.82+.25*grain)*lerp(.59,1,smoothstep(.04,.23,seamPhase));
                if(abs(n.y)>.75)wood=(.86+.25*N(f.p.xz*float2(3,18)))*lerp(.62,1,smoothstep(.04,.12,frac(f.p.x*4.8)));
                if(_Kind>.5 && _Kind<1.5)
                {
                    float straw=N(f.p.xz*float2(31,4));
                    float rows=frac((f.p.z+.12*N(f.p.xz*.7))*5);
                    wood=(.70+.39*straw+.18*N(f.p.xz*4.3))*lerp(.72,1,smoothstep(.015,.23,rows));
                }
                if(_Kind>1.5)
                {
                    float2 p=f.p.xz;
                    float slow=N(p*.43), micro=N(p*float2(1.13,7.3)+float2(0,_Time.y*.45));
                    float ripple=sin(p.x*3.5+p.y*1.6+slow*4.2-_Time.y*.76)*.5+.5;
                    half3 water=_Tint.rgb*(.78+.22*slow+.13*micro);
                    water+=half3(.07,.12,.13)*smoothstep(.72,.99,ripple)*micro;
                    return half4(water,1);
                }
                return half4(_Tint.rgb*wood*shade,1);
            }
            ENDHLSL
        }
    }
}
