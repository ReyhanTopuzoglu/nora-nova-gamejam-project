// Aydınlatmalı yüzey + yanma: dünya uzayında ilerleyen kömürleşme, çatlaklarda kor, tavanda is.
// Vertex rengi: rgb = renk çarpanı, a = bölgesel yanma (0.5 nötr).
Shader "Nora/YananEv/YanikYuzey"
{
    Properties
    {
        [MainTexture] _BaseMap ("Doku", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _KomurMap ("Kömür (R çatlak, G geniş, B ince)", 2D) = "black" {}
        [NoScaleOffset] _KomurNormal ("Kömür normal", 2D) = "bump" {}
        [MainColor] _BaseColor ("Renk", Color) = (1,1,1,1)
        _Normal ("Normal gücü", Range(0,2)) = 1
        _Parlak ("Parlaklık", Range(0,2)) = 1
        _Metal ("Metal", Range(0,1)) = 0
        _Yanma ("Yanma", Range(0,1)) = .3
        _Kor ("Kor ışıması", Range(0,12)) = 3
        _Is ("Tavana doğru is", Range(0,1)) = .6
        [HDR] _Isima ("Ek ışıma", Color) = (0,0,0,0)
        _KomurUV ("Kömür nesneye yapışık (x en, y boy; 0 = dünya)", Vector) = (0,0,0,0)
        _Cutoff ("Kesme", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_KomurMap); SAMPLER(sampler_KomurMap); TEXTURE2D(_KomurNormal);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor; half4 _Isima; float4 _KomurUV; half _Normal, _Parlak, _Metal, _Yanma, _Kor, _Is, _Cutoff, _Cull;
        CBUFFER_END
        struct A { float4 pos:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; half4 col:COLOR; };
        struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; half3 n:TEXCOORD2; half4 t:TEXCOORD3; half4 col:COLOR; };
        V Kose(A i)
        {
            V o; VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz); VertexNormalInputs k = GetVertexNormalInputs(i.n, i.t);
            o.pos = p.positionCS; o.ws = p.positionWS; o.n = k.normalWS; o.t = half4(k.tangentWS, i.t.w * GetOddNegativeScale()); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.col = i.col; return o;
        }
        void Kes(float2 uv) { if (_Cutoff > .001) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff); }
        // baskın eksen izdüşümü: kömür dokusu nesnenin UV'sinden bağımsız
        float2 EksenUV(float3 p, half3 n) { half3 a = abs(n); return a.y > a.x && a.y > a.z ? p.xz : (a.x > a.z ? p.zy : p.xy); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Kose
            #pragma fragment Renk
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "YananEvOrtak.hlsl"
            half4 Renk(V i, bool on:SV_IsFrontFace):SV_Target
            {
                half4 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); if (_Cutoff > .001) clip(b.a - _Cutoff);
                float3 hn = i.n; half3 ng = (dot(hn, hn) > 1e-6 ? hn * rsqrt(dot(hn, hn)) : float3(0, 1, 0)) * (on ? 1 : -1);
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), _Normal);
                half3 alb = b.rgb * _BaseColor.rgb * i.col.rgb;
                float2 k = _KomurUV.x > 0 ? i.uv / _BaseMap_ST.xy * _KomurUV.xy : EksenUV(i.ws, ng);
                half3 kg = SAMPLE_TEXTURE2D(_KomurMap, sampler_KomurMap, k * .37).rgb; half3 ki = SAMPLE_TEXTURE2D(_KomurMap, sampler_KomurMap, k * 1.15 + .3).rgb;
                half ahsap = _Kor > .01 ? 1 : .22;   // sıvada kömür çatlağı değil, yumuşak is
                half gur = kg.g * .7 + ki.b * .3;
                half m = _Yanma + (i.col.a - .5) * 1.6 + _Is * .28 * smoothstep(1.3, 3.1, i.ws.y);
                half yan = _Yanma > .001 ? smoothstep(0, .16, m - gur * .9) : 0; half kav = _Yanma > .001 ? smoothstep(-.28, .06, m - gur * .9) : 0;
                alb *= lerp(1, half3(.42, .28, .20), kav);                                            // kavrulma
                half3 kom = lerp(half3(.030, .026, .024), half3(.085, .072, .064), lerp(.45, ki.b * (1 - ki.r), ahsap)) * (.45 + 1.6 * b.r); alb = lerp(alb, kom, yan);
                half3 nk = UnpackNormalScale(SAMPLE_TEXTURE2D(_KomurNormal, sampler_KomurMap, k * 1.15 + .3), .65); nt = normalize(lerp(nt, nk, yan * .8 * ahsap));
                // kor: kömürün kenarında ve çatlaklarında, ağır ağır soluyan ışıma
                float sol = .55 + .45 * sin(_Time.y * 1.3 + kg.g * 19 + i.ws.x * 1.7) * sin(_Time.y * .53 + ki.g * 11);
                half kenar = yan * (1 - smoothstep(.05, .34, m - gur * .9)); half korM = (kenar * (.35 + ki.r) + yan * ki.r * smoothstep(.45, .8, ki.g + .15 * kg.b) * .8);
                half yer = smoothstep(.52, .74, SAMPLE_TEXTURE2D(_KomurMap, sampler_KomurMap, k * .13 + .61).g * .7 + kg.b * .3);   // kor her yerde değil, öbek öbek
                half3 kor = lerp(half3(1, .075, .006), half3(1, .27, .035), saturate(korM * sol * 1.2)) * min(korM * korM * sol * yer * _Kor * .8, 2.2);
                half3 bt = cross(ng, i.t.xyz) * i.t.w; half3 nw = SafeNormalize(nt.x * i.t.xyz + nt.y * bt + nt.z * ng);

                InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.pos; d.normalWS = nw; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.bakedGI = SampleSH(nw); d.shadowMask = half4(1,1,1,1);
                SurfaceData s = (SurfaceData)0; s.albedo = alb; s.metallic = _Metal * (1 - yan * .7); s.smoothness = saturate(b.a * _Parlak * (_Cutoff > .001 ? .15 : 1) * lerp(1, .55, yan)); s.occlusion = 1; s.alpha = 1; s.normalTS = nt;
                s.emission = kor + _Isima.rgb * b.rgb;
                half4 c = UniversalFragmentPBR(d, s); c.rgb = clamp(c.rgb, 0, 16);   // tek bir aşırı parlak ya da bozuk piksel bloom'u patlatmasın
                c.rgb = YEDumanUygula(c.rgb, i.ws); return half4(c.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex GolgeKose
            #pragma fragment Golge
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            V GolgeKose(A i)
            {
                V o = Kose(i);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - o.ws);
                #else
                float3 l = _LightDirection;
                #endif
                o.pos = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, l))); return o;
            }
            half4 Golge(V i):SV_Target { Kes(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Kose
            #pragma fragment Derin
            half4 Derin(V i):SV_Target { Kes(i.uv); return i.pos.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Kose
            #pragma fragment DN
            half4 DN(V i, bool on:SV_IsFrontFace):SV_Target { Kes(i.uv); return half4(SafeNormalize(i.n) * (on ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
