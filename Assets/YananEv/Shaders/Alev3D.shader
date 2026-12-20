// HouseFire sahnesindeki Nora/Fire/Flame alevinin 3B uyarlaması: kameraya dönen alev dilleri (dikey eksen sabit), yumuşak kesişim, duman.
// pos: taban noktası | uv: köşe (-1..1, 0..1) | uv2: genişlik, yükseklik, tohum, eğim | renk.a: güç
Shader "Nora/YananEv/Alev3D"
{
    Properties { [NoScaleOffset] _Gurultu ("Gürültü", 2D) = "gray" {} _Brightness ("Parlaklık", Range(0,8)) = 2.6 _Speed ("Hız", Float) = 1 _Guc ("Güç", Range(0,1.5)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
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
            TEXTURE2D(_Gurultu); SAMPLER(sampler_Gurultu);
            CBUFFER_START(UnityPerMaterial)
            float _Brightness, _Speed, _Guc;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 p:TEXCOORD1; half4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 p:TEXCOORD1; float3 ws:TEXCOORD2; half a:TEXCOORD3; };
            V vert(A i)
            {
                V o; float3 b = TransformObjectToWorld(i.pos.xyz); float3 g = b - _WorldSpaceCameraPos; g.y = 0; float u = length(g); g /= max(u, .001);
                float3 sag = float3(g.z, 0, -g.x); float gu = _Guc * i.col.a; float W = i.p.x * lerp(.6, 1, saturate(gu)), H = i.p.y * gu;
                float3 w = b + sag * i.uv.x * W * .5 + float3(0, 1, 0) * (i.uv.y * H - .04) + sag * i.p.w * i.uv.y * H;
                o.ws = w; o.pos = TransformWorldToHClip(w); float4 yk = TransformWorldToHClip(w - normalize(w - _WorldSpaceCameraPos) * min(.08, u * .3)); o.pos.z = yk.z / yk.w * o.pos.w;   // yaslandığı yüzeye gömülüp kesilmesin
                 o.uv = i.uv; o.p = float4(W, H, i.p.z, 0); o.a = saturate((u - .25) / .7) * step(.01, gu); return o;
            }
            half4 frag(V i):SV_Target
            {
                float x = i.uv.x, y = i.uv.y, t = _Time.y * _Speed, s = i.p.z; float2 m = float2(x * i.p.x * .5, y * i.p.y);
                // geniş salınım + yükselen diller
                float4 n1 = SAMPLE_TEXTURE2D(_Gurultu, sampler_Gurultu, float2(m.x * .22 + s * .37, m.y * .16 - t * .20 + s));
                float sik = 1 / (.35 + i.p.x);   // küçük alevde doku daha sık: her boyda dil dil görünür
                float4 n2 = SAMPLE_TEXTURE2D(_Gurultu, sampler_Gurultu, float2(m.x * .62 * sik + s * .71 + (n1.r - .5) * .22, m.y * .30 * sik - t * .42 + s * 1.3));
                float4 n3 = SAMPLE_TEXTURE2D(_Gurultu, sampler_Gurultu, float2(m.x * 1.7 * sik + s * .23 + (n2.r - .5) * .30, m.y * .62 * sik - t * .74 + s * .9));
                float dil = SAMPLE_TEXTURE2D(_Gurultu, sampler_Gurultu, float2(m.x * .95 * sik + s * 1.9 + (n2.g - .5) * .12 * y, t * .13 + s)).g;
                float xx = x + (n1.g - .5) * 1.5 * y + (n2.r - .5) * .5 * y;
                float solu = .72 + .42 * SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_Gurultu, float2(s * .13, t * .11 + s), 0).b;
                float q = y / (solu * lerp(.42, 1.22, smoothstep(.28, .72, dil)));
                float govde = (1 - abs(xx) * lerp(1.12, 1.5, y)) * 1.0 - q * .78;
                float f = govde + (n2.g - .5) * lerp(.5, 1.7, saturate(q)) + (n3.g - .5) * lerp(.35, 1.1, saturate(q)) + (n1.b - .5) * .4;
                f *= smoothstep(1, .8, y) * smoothstep(1, .78, abs(x)); f -= .06 * (1 - smoothstep(0, .12, y)) * (n2.b + .5);
                float a = smoothstep(.05, .20, f) * smoothstep(.02, .20, y + (n2.b - .5) * .12 - .13 * x * x);
                float isi = smoothstep(.08, 1.0, f + (n2.a - .5) * .3 + (n3.b - .5) * .35 + .10 * (1 - y));
                float3 c = lerp(float3(.75, .045, .002), float3(1, .20, .012), smoothstep(0, .30, isi));
                c = lerp(c, float3(1, .36, .035), smoothstep(.25, .58, isi)); c = lerp(c, float3(1, .52, .095), smoothstep(.55, .98, isi)); c *= lerp(.45, 1.45, isi);
                float2 uvE = GetNormalizedScreenSpaceUV(i.pos); float sahne = LinearEyeDepth(SampleSceneDepth(uvE), _ZBufferParams); float ben = LinearEyeDepth(i.pos.z, _ZBufferParams);
                a *= saturate((sahne - ben) * 5 + .15) * i.a;
                float dm = YEDumanMiktari(i.ws) * .4; c = lerp(c * _Brightness * lerp(float3(1,1,1), float3(1, .5, .2), saturate(dm * 1.6)), YEDumanRengi(i.ws), dm);   // duman arkasında alev kızıla döner
                return half4(c * a, a * .72);
            }
            ENDHLSL
        }
    }
}
