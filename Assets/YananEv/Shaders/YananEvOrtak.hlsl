// Yanan ev ortak: dumanlı hava. Değerler YanginAtmosfer bileşeninden gelir.
#ifndef YANANEV_ORTAK
#define YANANEV_ORTAK
float4 _YEDumanRenk, _YEIsiRenk, _YEDuman;   // _YEDuman: yoğunluk, tavan yoğunluğu, tavan başlangıcı, tavan bitişi
// Uzaklık ve yükseklikle artan duman; tavana yakın daha koyu, aşağıda ateşin rengine çalar.
float YEDumanMiktari(float3 ws)
{
    float3 c = _WorldSpaceCameraPos; float d = distance(ws, c);
    float h = smoothstep(_YEDuman.z, _YEDuman.w, ws.y) * .65 + smoothstep(_YEDuman.z, _YEDuman.w, (ws.y + c.y) * .5) * .35;
    return 1 - exp(-d * (_YEDuman.x + _YEDuman.y * h));
}
float3 YEDumanRengi(float3 ws) { return lerp(_YEIsiRenk.rgb, _YEDumanRenk.rgb, smoothstep(.3, _YEDuman.w, ws.y)); }
float3 YEDumanUygula(float3 col, float3 ws) { return lerp(col, YEDumanRengi(ws), YEDumanMiktari(ws)); }
#endif
