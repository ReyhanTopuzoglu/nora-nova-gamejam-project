Shader "Nora/Mezarlik/Yuzey"
{
    Properties
    {
        [MainTexture] _BaseMap("Doku", 2D) = "white" {} [MainColor] _BaseColor("Renk", Color) = (1,1,1,1)
        _Yosun("Üst yüzlerde yosun", Range(0,1)) = 0  _Cim("Çim renk alanları", Range(0,1)) = 0  _Kenar("Yol kenarına çim karışması", Range(0,1)) = 0  _CimMap("Çim", 2D) = "gray" {}
    }
    HLSLINCLUDE
    #include "MezarlikOrtak.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_CimMap);
    CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _BaseColor; float _Yosun, _Cim, _Kenar; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; };
    struct D { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float4 c : COLOR; };
    D Tepe(A i){ D o; o.wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.wp); o.uv = i.uv*_BaseMap_ST.xy+_BaseMap_ST.zw; o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Isik" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Tepe
            #pragma fragment F
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 F(D i) : SV_Target
            {
                float3 n = normalize(i.n); float3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb * i.c.rgb;
                if (_Cim > 0) a *= MzCimRengi(i.wp.xz);
                if (_Yosun > 0) { float m = MzFbm(i.wp.xz*3.1 + i.wp.y*2.3); float k = smoothstep(.52,.72, m + saturate(n.y)*.16 + saturate(.25-i.wp.y)*.55 - .05) * _Yosun; a = lerp(a, float3(.215,.225,.085)*(.8+m*.6), k*.75); }
                if (_Kenar > 0) { float e = min(i.uv.x, 1-i.uv.x); float m = MzFbm(i.wp.xz*2.6); float k = 1-smoothstep(.0,.10, e - (m-.45)*.26); float3 c = SAMPLE_TEXTURE2D(_CimMap, sampler_BaseMap, i.wp.xz*.5).rgb * MzCimRengi(i.wp.xz); a = lerp(a, c, k*_Kenar); }
                float3 r = MzIsik(a, n, i.wp, GetNormalizedScreenSpaceUV(i.p), 0, 1); return half4(MzSis(r, i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex G
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 G(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.n), _LightDirection)); return ApplyShadowClamping(p); }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Tepe
            #pragma fragment F
            half F(D i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Tepe
            #pragma fragment F
            half4 F(D i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
