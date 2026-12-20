// Mor/lavanta sis. Rengi görselin kendi (bulanıklaştırılmış) renklerinden alır; iki gürültü katmanı yavaşça sürüklenir.
Shader "IkinciEvren/Sis"
{
    Properties
    {
        [PerRendererData] _MainTex ("Renk kaynağı", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex ("Gürültü", 2D) = "gray" {}
        _Tint ("Açık ton", Color) = (0.80,0.62,0.84,1)
        _TintAmount ("Açık ton miktarı", Range(0,1)) = 0.45
        _Coverage ("Örtü", Range(0,1)) = 0.5
        _Region ("Bölge (u,v,yarıçap u,yarıçap v)", Vector) = (0.5,0.5,2,2)
        _Scale ("Ölçek", Float) = 1.1
        _Speed ("Sürüklenme", Vector) = (0.010,0.003,-0.007,0.005)
        _Opacity ("Saydamlık", Range(0,1)) = 1
        _Clock ("Zaman", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Region, _Speed;
            float _TintAmount, _Coverage, _Scale, _Opacity, _Clock;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; return o; }
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*float2(1.773,1)*_Scale;
                float w=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p*0.4+_Speed.zw*_Clock).r-0.5;
                float a=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p*0.55+_Speed.xy*_Clock+w*0.16).r;
                float b=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,p*0.8+_Speed.zw*_Clock+w*0.10+0.37).g;
                float n=a*0.65+b*0.35;
                float cov=1-_Coverage;
                float d=smoothstep(cov-0.28,cov+0.28,n);
                float2 q=(i.uv-_Region.xy)/_Region.zw;
                d*=1-smoothstep(0.35,1.0,length(q));
                half3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                c=lerp(c,_Tint.rgb,_TintAmount*smoothstep(0.35,0.8,n));
                c+=(frac(sin(dot(i.pos.xy+_Clock,float2(12.9898,78.233)))*43758.5453)-0.5)*0.012;   // renk basamaklanmasını önler
                return half4(c,saturate(d*_Opacity)*i.col.a);
            }
            ENDHLSL
        }
    }
}
