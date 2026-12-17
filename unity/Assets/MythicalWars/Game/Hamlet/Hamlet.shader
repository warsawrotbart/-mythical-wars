Shader "MythicalWars/HamletPrototype"
{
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
            float4 _Traveler;
            struct V { float4 position:POSITION; float4 color:COLOR; };
            struct F { float4 clip:SV_POSITION; float4 color:COLOR; float3 world:TEXCOORD0; };
            F Vert(V v)
            {
                F o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.color = v.color;
                return o;
            }
            half4 Frag(F f):SV_Target
            {
                float3 d = TransformWorldToViewDir(f.world - _Traveler.xyz);
                if (_Traveler.w > 0 && d.z > 0.3 && f.world.y > 0.3)
                {
                    float2 delta = d.xy;
                    if (dot(delta,delta) < 1.05)
                        clip(frac(dot(floor(f.clip.xy),float2(.372,.613)))-.78);
                }
                return half4(f.color.rgb,1);
            }
            ENDHLSL
        }
    }
}
