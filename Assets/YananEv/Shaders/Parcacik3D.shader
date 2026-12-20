// HouseFire'daki Nora/Fire/Particle'ın 3B uyarlaması: duman (örtücü) ve kıvılcım (ışıyan) parçacıkları, yumuşak kesişim, yakın kameradan silinme.
Shader "Nora/YananEv/Parcacik3D"
{
    Properties { _MainTex ("Doku", 2D) = "white" {} _Additive ("Işıma", Range(0,1)) = 0 _Brightness ("Parlaklık", Float) = 1 _Yumusak ("Yumuşak mesafe", Float) = .5 _Yakin ("Yakında silin (m)", Float) = .8 _IsiPay ("Alttan ateş ışığı", Range(0,2)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "YananEvOrtak.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float _Additive, _Brightness, _Yumusak, _Yakin, _IsiPay;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; float3 ws:TEXCOORD1; };
            V vert(A i){ V o; o.ws=TransformObjectToWorld(i.pos.xyz); o.pos=TransformWorldToHClip(o.ws); o.uv=i.uv; o.col=i.col; return o; }
            half4 frag(V i):SV_Target
            {
                half a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a*i.col.a;
                float sahne=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams), ben=LinearEyeDepth(i.pos.z,_ZBufferParams);
                a*=saturate((sahne-ben)/_Yumusak)*saturate((ben-_Yakin*.4)/_Yakin);
                half3 c=i.col.rgb*_Brightness; c+=_IsiPay*_YEIsiRenk.rgb*(1-smoothstep(.4,2.6,i.ws.y));
                c=lerp(c,YEDumanRengi(i.ws),YEDumanMiktari(i.ws)*(1-_Additive*.6));
                return half4(c*a,a*(1-_Additive));
            }
            ENDHLSL
        }
    }
}
