Shader "MythicalWars/HamletFoliage"
{
    Properties { _MainTex("Atlas",2D)="white"{} _Herb("Understory",Float)=0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            sampler2D _MainTex;
            float4 _Traveler;
            float _Herb, _Orbit;
            struct V { float4 position:POSITION; float2 uv:TEXCOORD0; float3 root:TEXCOORD1; };
            struct F { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 d:TEXCOORD1; float2 variation:TEXCOORD2; };
            F Vert(V v)
            {
                F o;
                float3 w=TransformObjectToWorld(v.position.xyz);
                if(_Orbit>.5)
                {
                    float3 baseWorld=TransformObjectToWorld(v.root);
                    float3 right=normalize(UNITY_MATRIX_V[0].xyz);
                    w=baseWorld+right*(w.x-baseWorld.x)+float3(0,w.y-baseWorld.y,0);
                }
                o.clip=TransformWorldToHClip(w);
                o.uv=v.uv;
                o.d=TransformWorldToViewDir(w-_Traveler.xyz);
                o.variation=float2(frac(dot(v.root.xz,float2(.493,.621))),w.y);
                return o;
            }
            half4 Frag(F f):SV_Target
            {
                half4 c=tex2Dbias(_MainTex,float4(f.uv,0,-1.65*_Herb));
                if(_Herb>.5)
                {
                    // Fine leaves have a light matte. Keep their broken silhouette at game scale.
                    clip(c.a-.73);
                    half light=min(c.r,min(c.g,c.b));
                    clip(.24-light);
                    c.rgb=lerp(c.rgb,half3(.068,.095,.037),smoothstep(.049,.22,light));
                    c.rgb*=lerp(half3(.64,.77,.60),half3(1.34,1.08,.72),f.variation.x);
                }
                else clip(c.a-.39);
                float r=dot(f.d.xy,f.d.xy);
                if(f.d.z>0 && r<1.6)
                    clip(frac(dot(floor(f.clip.xy),float2(.372,.613)))-.85*(1-smoothstep(.6,1.6,r)));
                float tint=.74+.32*f.variation.x;
                half3 tone=lerp(half3(.64,.83,.94),half3(.98,1.04,1.05),saturate(f.variation.y*.48));
                return half4(c.rgb*tone*tint,1);
            }
            ENDHLSL
        }
    }
}
