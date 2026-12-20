// Çeşme suyu: ince, yumuşak kenarlı akış. Doku (profil) genişlik boyunca yumuşak çekirdeği verir;
// döşenebilir gürültü aşağı doğru kayarak ışık çizgileri oluşturur. Zaman, NovaWaterStream tarafından
// _FlowTime ile verilir; böylece su diğer animasyonlardan bağımsız durdurulup hızlandırılabilir.
Shader "NovaCesme/Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Profil", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex ("Gürültü", 2D) = "gray" {}
        _Color ("Su rengi", Color) = (0.80, 0.86, 0.97, 1)
        _Highlight ("Işık rengi", Color) = (1, 1, 1, 1)
        _Base ("Taban saydamlık", Range(0,1)) = 0.35
        _Streak ("Çizgi gücü", Range(0,1)) = 0.55
        _StreakScale ("Çizgi sıklığı", Float) = 2.2
        _Wobble ("Kenar dalgalanması", Range(0,0.3)) = 0.06
        _EndFade ("Uç yumuşatma", Range(0.001,0.5)) = 0.05
        _FlowTime ("Akış zamanı", Float) = 0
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
            half4 _Color, _Highlight;
            float _Base, _Streak, _StreakScale, _Wobble, _EndFade, _FlowTime;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; /* Unity 6: SpriteRenderer.color buradan gelir */ return o; }
            half4 frag(V i):SV_Target
            {
                float t=_FlowTime;
                float2 uv=i.uv;
                // akış boyunca çok hafif genişlik/konum dalgalanması
                // (tüm hızlar tam sayı/ondalık katları: zaman 1000 sn'de sarıldığında desen birebir aynı yerde olur)
                float w=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(0.31, uv.y*0.9+t*1.5)).b*2-1;
                float u=uv.x+w*_Wobble;
                half prof=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(saturate(u),0.5)).a;
                // aşağı kayan ışık çizgileri (v + t: desen aşağı doğru ilerler)
                float n1=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(u*0.35+0.13, uv.y*_StreakScale+t*1.9)).r;
                float n2=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(u*0.6+0.57, uv.y*_StreakScale*0.55+t*1.3)).g;
                float streak=smoothstep(0.45,0.85,n1*0.6+n2*0.4);
                float core=exp(-pow((u-0.42)/0.14,2.0));   // ışığın vurduğu ince parlak damar
                half a=prof*(_Base+_Streak*streak)+prof*core*0.25;
                a*=smoothstep(0,_EndFade,uv.y)*smoothstep(0,_EndFade,1-uv.y);
                half3 c=lerp(_Color.rgb,_Highlight.rgb,saturate(streak*0.6+core*0.5));
                return half4(c, saturate(a)*_Color.a*i.col.a);
            }
            ENDHLSL
        }
    }
}
