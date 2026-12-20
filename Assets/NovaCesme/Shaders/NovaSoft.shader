// Yumuşak efekt sprite'ı (su halkası, damla, kitabe ışığı). Renk ve saydamlık SpriteRenderer.color'dan gelir.
// _ClipY: dünya y değerinin altını keser (havuz kenarının arkasında kalan halka yarısı görünmesin). Kapalı: -9999.
Shader "NovaCesme/Soft"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _ClipY ("Alt kesme (dünya y)", Float) = -9999
        _ClipSoft ("Kesme yumuşaklığı", Float) = 0.02
        [Enum(Normal,10,Ekle,1)] _DstBlend ("Karışım", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha [_DstBlend]
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _ClipY, _ClipSoft, _DstBlend;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; float wy:TEXCOORD1; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; /* Unity 6: SpriteRenderer.color buradan gelir */ o.wy=TransformObjectToWorld(i.pos.xyz).y; return o; }
            half4 frag(V i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.col;
                c.a*=smoothstep(_ClipY,_ClipY+_ClipSoft,i.wy);
                return c;
            }
            ENDHLSL
        }
    }
}
