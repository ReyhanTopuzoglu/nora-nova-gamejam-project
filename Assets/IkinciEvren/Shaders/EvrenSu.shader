// Çeşme suyu: görseldeki su pikselleri + aşağı kayan ince ışık çizgileri ve havuzda hafif dalga. Hareket yalnız su maskesinde.
Shader "IkinciEvren/Su"
{
    Properties
    {
        [PerRendererData] _MainTex ("Su", 2D) = "white" {}
        [NoScaleOffset] _OrderTex ("Sıra haritası", 2D) = "black" {}
        [NoScaleOffset] _FlowTex ("Hareket maskesi (R akış, G havuz)", 2D) = "black" {}
        [NoScaleOffset] _NoiseTex ("Gürültü", 2D) = "gray" {}
        _Softness ("Geçiş yumuşaklığı", Range(0.05,1)) = 0.2
        _FlowSpeed ("Akış hızı", Float) = 0.55
        _Strength ("Işık çizgisi gücü", Range(0,1)) = 0.30
        _Progress ("İlerleme", Range(0,1)) = 1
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
            TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float _Softness, _FlowSpeed, _Strength, _Progress, _Clock;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; return o; }
            half4 frag(V i):SV_Target
            {
                float m=SAMPLE_TEXTURE2D(_OrderTex,sampler_OrderTex,i.uv).r;
                float r=smoothstep(m,m+_Softness,_Progress*(1+_Softness));
                half2 f=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,i.uv).rg;
                float2 p=i.uv*float2(1670,942)/942;
                float t=_Clock;
                float n1=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(p.x*9,p.y*1.6+t*_FlowSpeed)).b;
                float n2=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(p.x*6+0.4,p.y*1.1+t*_FlowSpeed*0.7)).g;
                float streak=smoothstep(0.42,0.72,n1*0.55+n2*0.45);
                float w1=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(p.x*1.6+t*0.05,p.y*7-t*0.06)).g;
                float w2=SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,float2(p.x*1.3-t*0.045,p.y*6+t*0.05)).b;
                float wave=smoothstep(0.46,0.66,w1*0.5+w2*0.5);
                float2 uv=i.uv+float2((n1-0.5)*0.0016*f.r+(w1-0.5)*0.0030*f.g,(w2-0.5)*0.0018*f.g);
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                float l=(streak-0.35)*f.r+(wave-0.4)*f.g*0.75;
                c.rgb=saturate(c.rgb*(1+l*_Strength*1.6));
                c.a*=r*i.col.a;
                return c;
            }
            ENDHLSL
        }
    }
}
