// NOVA harflerinin taştan belirmesi. _Reveal 0 → görünmez; ilerledikçe harf, taş tozunu andıran gürültüyle
// içeriden belirir; önce taş tonunda, sonra açık sıcak altın tonuna ısınır. _Reveal 1'de doku olduğu gibi (sabit) kalır.
Shader "NovaCesme/StoneReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Harf", 2D) = "white" {}
        [NoScaleOffset] _NoiseTex ("Gürültü", 2D) = "gray" {}
        _StoneColor ("Taş tonu", Color) = (0.78, 0.70, 0.72, 1)
        _Reveal ("Belirme", Range(0,1)) = 1
        _NoiseScale ("Gürültü ölçeği", Float) = 1.4
        _NoiseOffset ("Gürültü kayması", Vector) = (0,0,0,0)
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
            half4 _StoneColor;
            float _Reveal, _NoiseScale;
            float4 _NoiseOffset;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; /* Unity 6: SpriteRenderer.color buradan gelir */ return o; }
            half4 frag(V i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                // Belirme değeri vertex renginin kırmızı kanalında da verilebilir (SpriteRenderer.color.r); malzeme ortak kalır.
                float rv=saturate(_Reveal*i.col.r);
                float n=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.uv*_NoiseScale+_NoiseOffset.xy+i.col.gb).r;
                float thr=rv*1.3-0.15;
                float m=smoothstep(n-0.18,n+0.02,thr);           // taş yüzeyinden toz gibi belirme
                float warm=smoothstep(0.35,1.0,rv);               // önce taş tonu, sonra sıcak altın
                half3 col=lerp(_StoneColor.rgb*lerp(0.92,1.0,c.r),c.rgb,warm);
                half a=c.a*m*lerp(0.55,1.0,warm);
                if(rv>=0.999){ col=c.rgb; a=c.a; }                // tamamlandığında doku birebir, sabit
                return half4(col,a*i.col.a);
            }
            ENDHLSL
        }
    }
}
