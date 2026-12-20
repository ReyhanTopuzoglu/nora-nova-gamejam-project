// Referanstan ayrılmış katman: 0 sabit, 1 ağaç dalları, 2 sol üst dal, 3 arka plan (duman çok yavaş kıvrılır), 4 zemin (mum ve gövde ışığı nefes alır).
Shader "AniAgaci/Katman"
{
    Properties
    {
        [PerRendererData] _MainTex ("Katman", 2D) = "white" {}
        [Enum(Sabit,0,Agac,1,Kose,2,Arka,3,Zemin,4)] _Tur ("Hareket türü", Float) = 0
        _Isik ("Işık nefesi", Range(0,0.4)) = 0.12
        _Duman ("Duman kıvrımı (px)", Range(0,8)) = 3
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest [_ZTest]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AgacOrtak.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _Tur,_Isik,_Duman,_ZTest;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; return o; }
            half4 frag(V i):SV_Target
            {
                float2 p=float2(i.uv.x,1-i.uv.y)*BOYUT, d=0; float t=_AgacSaat;
                if(_Tur==1) d=DalKaymasi(p);
                else if(_Tur==2) d=KoseKaymasi(p);
                else if(_Tur==3)
                {
                    float w=max(smoothstep(250,110,p.y)*smoothstep(560,760,p.x)*(1-smoothstep(1480,1530,p.x)*smoothstep(130,175,p.y)), smoothstep(470,330,p.y)*smoothstep(430,330,p.x));
                    d=float2(sin(t*0.55+p.y*0.021+p.x*0.004),sin(t*0.47+p.x*0.015)*0.8)*_Duman*w;
                }
                float2 uv=(p-d)/BOYUT; uv.y=1-uv.y;
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                if(_Tur==4)
                {
                    float3 m=float3(length((p-float2(822,650))/float2(70,70)),length((p-float2(568,615))/float2(55,55)),length((p-float2(1027,650))/float2(55,55)));
                    float3 n=float3(sin(t*1.7)*0.6+sin(t*3.9+1)*0.4,sin(t*2.1+2)*0.6+sin(t*4.6)*0.4,sin(t*1.9+4)*0.6+sin(t*4.2+2)*0.4);
                    c.rgb*=1+_Isik*dot(saturate(1-m*m),n)*smoothstep(0.35,0.9,c.r);
                }
                return half4(c.rgb,c.a)*i.col;
            }
            ENDHLSL
        }
    }
}
