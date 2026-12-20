#ifndef AGAC_ORTAK
#define AGAC_ORTAK
// Bütün katmanların ortak esintisi. AgacRuzgar.cs içindeki hesapla birebir aynıdır (piksel uzayı: 1671x941, y aşağı).
float _AgacSaat, _AgacGuc, _AgacDal;
static const float2 BOYUT=float2(1671,941);
float2 DalKaymasi(float2 p)
{
    float w=saturate((560-p.y)/380); w=w*w*(3-2*w)*(0.35+0.65*saturate(abs(p.x-820)/380));
    float f=p.x*0.006+p.y*0.003, t=_AgacSaat;
    float x=sin(t*1.05-f)*0.7+sin(t*1.73-f*1.9+1.3)*0.3, y=sin(t*1.3-f*1.6+0.7);
    return float2(x*4.5+_AgacGuc*2.0,y*2.2)*w*_AgacGuc*_AgacDal;
}
float2 KoseKaymasi(float2 p)   // sol üstteki sarkan dal
{
    float w=saturate((p.x+p.y*0.6)/420);
    return float2(sin(_AgacSaat*0.9-p.y*0.008)*3.5,sin(_AgacSaat*1.1-p.x*0.007)*2.2)*w*_AgacGuc*_AgacDal;
}
#endif
