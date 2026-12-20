Shader "Nora/Mezarlik/Kazima"
{
    // Taşa oyulmuş yazı: altındaki yüzeyi çarparak koyultur/açar, taşın ışığı ve gölgesi aynen kalır
    Properties { _BaseMap("Oyma (0.5 nötr)", 2D) = "gray" {} _Guc("Güç", Range(0,2)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Transparent" } Blend DstColor SrcColor ZWrite Off Offset -1,-1
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex T
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float _Guc; CBUFFER_END
            struct D { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            D T(float4 p : POSITION, float2 uv : TEXCOORD0){ D o; o.p = TransformObjectToHClip(p.xyz); o.uv = uv; return o; }
            half4 F(D i) : SV_Target { return half4(saturate(.5 + (SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb - .5) * _Guc), 1); }
            ENDHLSL
        }
    }
}
