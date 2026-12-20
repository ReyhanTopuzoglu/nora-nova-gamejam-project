// Duman, kıvılcım ve parıltı dörtgenleri. _Additive: 0 örtücü (duman), 1 ışıyan (kıvılcım).
Shader "Nora/Fire/Particle"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _Additive ("Işıma", Range(0,1)) = 0 _Brightness ("Parlaklık", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float _Additive,_Brightness;
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col; return o; }
            half4 frag(V i):SV_Target
            {
                half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a*i.col.a;
                half3 c=i.col.rgb*i.col.rgb;   // yaklaşık sRGB -> linear
                return half4(c*a*_Brightness,a*(1-_Additive));
            }
            ENDHLSL
        }
    }
}
