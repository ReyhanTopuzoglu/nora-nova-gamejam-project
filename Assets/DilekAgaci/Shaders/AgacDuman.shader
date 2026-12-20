// Mum dağlarının alevlerinden yükselen ek duman. Referanstaki kıvrımlı dumanların renklerini ve fırça çizgisi hissini izler; doku kullanmaz.
Shader "DilekAgaci/Duman"
{
    Properties
    {
        [PerRendererData] _MainTex ("-", 2D) = "white" {}
        _Yogunluk ("Duman yoğunluğu", Range(0,1)) = 0.85
        _Hiz ("Yükselme hızı", Range(0,3)) = 1
        _Boy ("Yükseklik çarpanı", Range(0.3,2)) = 1
        _Genislik ("Genişlik çarpanı", Range(0.3,2.5)) = 1
        _Kivrim ("Kıvrılma", Range(0,2)) = 1
        _Koyu ("Koyu ton", Color) = (0.47,0.31,0.64,1)
        _Acik ("Işık alan kenar", Color) = (0.82,0.56,0.84,1)
        _Bolge ("Bölge px (x0,y0,x1,y1)", Vector) = (1180,-60,1720,380)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "AgacOrtak.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Koyu,_Acik,_Bolge; float _Yogunluk,_Hiz,_Boy,_Genislik,_Kivrim;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; return o; }

            // k: alev ucu x, y, yükseklik, en geniş yarıçap (px)
            void Tutam(float2 p, float4 k, float faz, inout float3 renk, inout float alfa)
            {
                float h=(k.y-p.y)/(k.z*_Boy); if(h<=0||h>=1) return;
                float t=_AgacSaat*_Hiz, ak=h*5.2-t*0.55+faz;
                float x=k.x+_Kivrim*(sin(ak)*34*pow(h,0.8)+sin(ak*1.9+faz*2)*11*h)-h*h*26-_AgacGuc*18*h*h;
                float w=k.w*_Genislik*(0.10+0.90*pow(h,0.75))*(0.85+0.2*sin(h*9-t*0.8+faz));
                float s=(p.x-x)/w; if(abs(s)>=1) return;
                float tel=0.5+0.5*sin(s*8+sin(h*7-t*0.9+faz)*2.2+h*5-t*0.5);
                float ince=0.5+0.5*sin(s*19+sin(h*11-t*1.1)*1.6-faz);
                float d=(1-s*s); d=smoothstep(0,0.4,d)*(0.62+0.28*tel+0.10*ince);
                d*=smoothstep(0,0.22,h)*(1-smoothstep(0.45,1,h));
                float yon=cos(ak);                                   // kıvrımın alta bakan yüzü mum ışığı alır
                float isik=smoothstep(0.1,0.95,s*yon*0.6+0.35+0.25*tel-h*0.35);
                float3 c=lerp(_Koyu.rgb,_Acik.rgb,isik*0.75);
                c=lerp(c,float3(0.86,0.52,0.66),(1-smoothstep(0,0.28,h))*0.55);
                float a=saturate(d*_Yogunluk);
                renk=lerp(renk,c,a/max(a+alfa*(1-a),1e-4)); alfa=a+alfa*(1-a);
            }
            half4 frag(V i):SV_Target
            {
                float2 p=lerp(_Bolge.xy,_Bolge.zw,float2(i.uv.x,1-i.uv.y)); float3 c=_Koyu.rgb; float a=0;
                Tutam(p,float4(1602,342,210,40),2.4,c,a);
                Tutam(p,float4(1518,246,165,24),5.1,c,a);
                Tutam(p,float4(1384,308,260,42),0.6,c,a);
                Tutam(p,float4(1457,282,270,46),3.7,c,a);
                Tutam(p,float4(1551,206,225,54),1.5,c,a);
                return half4(c,a);
            }
            ENDHLSL
        }
    }
}
