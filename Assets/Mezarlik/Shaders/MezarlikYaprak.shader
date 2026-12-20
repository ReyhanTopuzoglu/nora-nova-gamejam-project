Shader "Nora/Mezarlik/Yaprak"
{
    // Yaprak, çiçek ve ot kartları. Tepe rengi: r ton, g iç gölge, b ince titreme, a rüzgâr ağırlığı
    Properties { [MainTexture] _BaseMap("Atlas", 2D) = "white" {} _BaseColor("Renk", Color) = (1,1,1,1) _Kesim("Kesim", Range(0,1)) = .42 _Gecirgen("Işık geçirgenliği", Range(0,1.5)) = .7 _Cim("Çim renk alanları", Range(0,1)) = 0 }
    HLSLINCLUDE
    #include "MezarlikOrtak.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _BaseMap_TexelSize;
    CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; float4 _BaseColor; float _Kesim, _Gecirgen, _Cim; CBUFFER_END
    struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; };
    struct D { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float4 c : COLOR; };
    float3 Dunya(A i){ float3 w = TransformObjectToWorld(i.p.xyz); return w + MzRuzgar(w, i.c.a, i.c.b); }
    D Tepe(A i){ D o; o.wp = Dunya(i); o.p = TransformWorldToHClip(o.wp); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
    // yandan görünen kartlar ince çizgiye dönüşmesin
    void Yan(float3 wp){ if (_Cim > 0) return; float3 g = normalize(cross(ddx(wp), ddy(wp))); clip(abs(dot(g, normalize(_WorldSpaceCameraPos - wp))) - .2); }
    float4 Oku(float2 uv)
    {
        float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv); float2 d = fwidth(uv)*_BaseMap_TexelSize.zw; float m = max(0, log2(max(max(d.x,d.y),1e-4))); t.a *= 1 + m*.22;   // uzakta yapraklar incelip kaybolmasın
        clip(t.a - _Kesim); return t;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" } Cull Off
        Pass
        {
            Name "Isik" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Tepe
            #pragma fragment F
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 F(D i) : SV_Target
            {
                Yan(i.wp); float3 a = Oku(i.uv).rgb * _BaseColor.rgb * lerp(.78, 1.22, i.c.r); if (_Cim > 0) a *= lerp(1, MzCimRengi(i.wp.xz), _Cim);
                float3 r = MzIsik(a * lerp(.62, 1.05, i.c.g), normalize(i.n), i.wp, 0, _Gecirgen, lerp(.6, 1, i.c.g)); return half4(MzSis(r, i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex G
            #pragma fragment F
            struct S { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            S G(A i){ S o; float3 w = Dunya(i); o.p = TransformWorldToHClip(w); o.p.z = max(min(o.p.z - .0004*o.p.w, o.p.w*UNITY_NEAR_CLIP_VALUE), 0); o.uv = i.uv; return o; }
            half4 F(S i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Kesim); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Tepe
            #pragma fragment F
            half F(D i) : SV_Target { Yan(i.wp); Oku(i.uv); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Tepe
            #pragma fragment F
            half4 F(D i) : SV_Target { Oku(i.uv); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
