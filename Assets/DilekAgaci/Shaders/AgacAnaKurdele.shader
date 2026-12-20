// Kameraya uçan kurdele (gerçek 3B mesh). Dalda referanstaki pikselleri, yaklaşırken aynı desenin yakın çekim dokusunu gösterir.
Shader "DilekAgaci/AnaKurdele"
{
    Properties
    {
        _MainTex ("Yakın çekim dokusu (alfa: altın)", 2D) = "white" {}
        _OrijinalTex ("Referanstaki hali", 2D) = "white" {}
        _Gecis ("Yakın çekim dokusuna geçiş", Range(0,1)) = 0
        _ArkaRenk ("Arka yüz tonu", Color) = (0.96,0.84,0.98,1)
        _Parilti ("Altın parıltısı", Range(0,1)) = 0.28
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_OrijinalTex); SAMPLER(sampler_OrijinalTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _ArkaRenk; float _Gecis,_Parilti;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 nrm:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float3 nrm:TEXCOORD1; float3 w:TEXCOORD2; float2 uv:TEXCOORD0; };
            V vert(A i){ V o; o.w=TransformObjectToWorld(i.pos.xyz); o.pos=TransformWorldToHClip(o.w); o.nrm=TransformObjectToWorldNormal(i.nrm); o.uv=i.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float2 uv=float2(i.uv.x,1-i.uv.y);
                half4 y=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv); half3 o=SAMPLE_TEXTURE2D(_OrijinalTex,sampler_OrijinalTex,uv).rgb;
                float3 n=normalize(i.nrm), v=normalize(_WorldSpaceCameraPos-i.w); float yuz=dot(n,v); float on=smoothstep(-0.04,0.04,yuz); n=yuz<0?-n:n;
                float3 l=normalize(float3(-0.45,0.65,-0.62));
                float isik=0.90+0.22*saturate(dot(n,l)*0.6+0.4)+0.06*saturate(dot(n,v));
                float s=pow(saturate(dot(n,normalize(l+v))),14);
                half3 c=y.rgb*lerp(lerp(half3(0.86,0.76,0.98),half3(1.04,1,1),isik*isik),1,0.35)*isik;
                c+=s*(half3(0.10,0.06,0.10)+half3(1,0.78,0.45)*y.a*_Parilti);
                half3 arka=c*_ArkaRenk.rgb; c=lerp(arka,c,on);
                c=lerp(o,c,_Gecis);
                float e=min(i.uv.x,1-i.uv.x), a=saturate(e/max(fwidth(i.uv.x),1e-5)+0.15);
                return half4(c,a);
            }
            ENDHLSL
        }
    }
}
