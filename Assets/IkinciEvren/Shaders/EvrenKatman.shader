// Referans görselden ayrılmış katman. _OrderTex her pikselin sırasını verir (0 önce, 1 sonra); _Progress 0→1 ilerledikçe
// pikseller/parçalar yumuşak saydamlıkla belirir ve _Rise kadar kayarak yerine oturur. _Progress=1'de görsel birebir aynıdır.
Shader "IkinciEvren/Katman"
{
    Properties
    {
        [PerRendererData] _MainTex ("Katman", 2D) = "white" {}
        [NoScaleOffset] _OrderTex ("Sıra haritası", 2D) = "black" {}
        [NoScaleOffset] _RimTex ("Çerçeve kenarı sisi", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex ("Gürültü", 2D) = "gray" {}
        [NoScaleOffset] _GapTex ("Komşu açıklıkları (R geçit, G çeşme, B kule)", 2D) = "white" {}
        _Gap ("Komşu gelişi", Vector) = (1,1,1,1)
        _Softness ("Geçiş yumuşaklığı", Range(0.05,1)) = 0.35
        _Rise ("Oturma kayması (uv)", Vector) = (0,0,0,0)
        _Sway ("Salınım (uv)", Float) = 0
        _UseRim ("Kenar sisi kullan", Float) = 1
        _Progress ("İlerleme", Range(0,1)) = 1
        _Rim ("Kenar açılması", Range(0,1)) = 1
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
            TEXTURE2D(_OrderTex); SAMPLER(sampler_OrderTex);
            TEXTURE2D(_RimTex); SAMPLER(sampler_RimTex);
            TEXTURE2D(_GapTex); SAMPLER(sampler_GapTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Rise, _Gap;
            float _Softness, _Sway, _UseRim, _Progress, _Rim, _Clock;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; return o; }
            half4 frag(V i):SV_Target
            {
                float m=SAMPLE_TEXTURE2D(_OrderTex,sampler_OrderTex,i.uv).r;
                float r=smoothstep(m,m+_Softness,_Progress*(1+_Softness));
                float k=(1-r)*(1-r);
                float2 uv=i.uv-_Rise.xy*k;
                if(_Sway>0)
                {
                    float2 n=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.uv*float2(0.9,0.5)+float2(0.004,-0.012)*_Clock).rg-0.5;
                    uv+=n*_Sway;
                }
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                c.rgb+=half3(0.10,0.065,0.05)*(4*r*(1-r))*c.rgb;   // beliren kenarda çok hafif sıcaklık
                c.rgb*=lerp(half3(1,0.68,0.92),half3(1,1,1),r);   // yarı saydamken sarı ışıklar mor üstünde yeşile kaymasın
                float rim=SAMPLE_TEXTURE2D(_RimTex,sampler_RimTex,i.uv).r;
                c.a*=r*lerp(1,lerp(rim,1,_Rim),_UseRim)*i.col.a;
                half3 g=lerp(SAMPLE_TEXTURE2D(_GapTex,sampler_GapTex,i.uv).rgb,half3(1,1,1),saturate(_Gap.xyz));
                c.a*=g.r*g.g*g.b;   // gelmemiş komşunun yerinde kesik kenar yerine sise karışma
                return c;
            }
            ENDHLSL
        }
    }
}
