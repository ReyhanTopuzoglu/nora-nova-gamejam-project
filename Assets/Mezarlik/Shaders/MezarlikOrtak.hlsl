#ifndef MEZARLIK_ORTAK
#define MEZARLIK_ORTAK
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// Sahne geneli: MezarlikAtmosfer yazar
float4 _MzRuzgar;      // xz yön, z güç, w zaman
float4 _MzSisRenk;     // rgb renk, a yoğunluk
float4 _MzGolgeRenk;   // gölgede kalan yerlerin hafif mor/mavi tonu

float MzG(float2 p){ p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float MzGurultu(float2 p){ float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(MzG(i), MzG(i+float2(1,0)), f.x), lerp(MzG(i+float2(0,1)), MzG(i+1), f.x), f.y); }
float MzFbm(float2 p){ return MzGurultu(p)*.5 + MzGurultu(p*2.13+7.1)*.3 + MzGurultu(p*4.31+3.7)*.2; }

// Esen hava: geniş dalga + ince titreme. agirlik: 0 sabit, 1 uç
float3 MzRuzgar(float3 p, float agirlik, float ince)
{
    float t = _MzRuzgar.w; float2 d = _MzRuzgar.xy; float a = dot(p.xz, d);
    float genis = sin(a*.35 - t*.9) * .6 + sin(a*.17 + p.z*.2 - t*.53) * .4 + .35;
    float tit = sin(t*3.1 + p.x*3.7 + p.y*2.9) * .6 + sin(t*4.7 + p.z*4.3) * .4;
    float3 o = float3(d.x, 0, d.y) * genis * _MzRuzgar.z + float3(tit*.5, tit*.35, -tit*.4) * ince * (.4 + _MzRuzgar.z);
    return o * agirlik;
}
// Çimin geniş renk alanları: hem zemin hem ot öbekleri aynı işlevi kullanır, aralarında ek yeri görünmez
float3 MzCimRengi(float2 xz)
{
    float a = MzFbm(xz*.23), b = MzFbm(xz*.9+11);
    float3 c = lerp(float3(.80,.90,.74), float3(1.22,1.13,.92), smoothstep(.3,.72,a)); return c * lerp(.86, 1.12, b);
}
float3 MzSis(float3 c, float3 wp)
{
    float d = max(0, distance(wp, _WorldSpaceCameraPos) - 12); float f = 1 - exp(-d * _MzSisRenk.a); return lerp(c, _MzSisRenk.rgb, f);
}
// Yumuşak, boyama hissi veren ışık
float3 MzIsik(float3 alb, float3 n, float3 wp, float2 sp, float gecirgen, float ao)
{
    float4 sc = TransformWorldToShadowCoord(wp); Light l = GetMainLight(sc, wp, half4(1,1,1,1));
    float nl = dot(n, l.direction); float k = smoothstep(-.08, .72, nl); float g = l.shadowAttenuation;
    float sso = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
        AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(sp); sso = f.indirectAmbientOcclusion;
    #endif
    float3 ort = lerp(unity_AmbientGround.rgb, unity_AmbientEquator.rgb, saturate(n.y+1)); ort = lerp(ort, unity_AmbientSky.rgb, saturate(n.y));
    float3 v = normalize(_WorldSpaceCameraPos - wp); float arka = gecirgen * pow(saturate(dot(-v, l.direction)*.5+.5), 3) * .6 + gecirgen * smoothstep(-.9,.3,nl) * .25;
    return alb * (l.color * g * (k + arka) + ort * _MzGolgeRenk.rgb * ao * sso);
}
#endif
