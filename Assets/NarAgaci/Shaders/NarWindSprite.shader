// Nar ağacı resmi için 2.5D rüzgâr. Renkleri değiştirmez; yalnızca yaprak, ince dal ve ot piksellerini kaydırır.
// _WindMask : R = yaprak/ince dal ağırlığı, G = ot ağırlığı, B = en yakın sabit bölgeye uzaklık (0..32 px).
// _WindCells: R = öbek fazı, G = öbek rastgele değeri (yön ve genlik çeşitliliği).
// Sabit bölgeler (gövde, ana dallar, evler, çit, taşlar, tepeler) hiç kaymaz; kaydırma hiçbir zaman
// sabit bölgeye olan uzaklığı aşmaz, bu yüzden sabit bölgelerden piksel çekilip deforme edilmez.
// Zaman, esinti geçmişi ve genlikler NarWindController tarafından global değişkenlerle verilir.
Shader "NarAgaci/WindSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [NoScaleOffset] _WindMask ("Rüzgâr maskesi", 2D) = "black" {}
        [NoScaleOffset] _WindCells ("Rüzgâr öbekleri", 2D) = "black" {}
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
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _MainTex_TexelSize;
            TEXTURE2D(_WindMask); SAMPLER(sampler_WindMask);
            TEXTURE2D(_WindCells); SAMPLER(sampler_WindCells);
            float _NarFlutterTime, _NarWindStrength, _NarGustStep, _NarGustTravel;
            float _NarLeafLean, _NarLeafFlutter, _NarGrassLean, _NarGrassFlutter;
            float _NarGust[16];   // [0] = şimdi, [i] = i*_NarGustStep saniye önce
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col; return o; }

            // Esinti soldan sağa ilerler: sağdaki yapraklar ve otlar aynı esintiyi biraz sonra hisseder.
            float GustAt(float delay)
            {
                float k=clamp(delay/max(_NarGustStep,1e-3),0,14.999);
                int i=(int)k; float f=k-i;
                float a=_NarGust[0], b=_NarGust[0];
                [unroll] for(int j=0;j<15;j++){ if(j==i){ a=_NarGust[j]; b=_NarGust[j+1]; } }
                return lerp(a,b,f);
            }

            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv;
                float4 m=SAMPLE_TEXTURE2D(_WindMask,sampler_WindMask,uv);
                float4 c=SAMPLE_TEXTURE2D(_WindCells,sampler_WindCells,uv);
                float w=m.r+m.g;
                if(w<0.002) return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv)*i.col;

                float S=_NarWindStrength;
                float g=GustAt(saturate(uv.x*0.85+(1-uv.y)*0.15)*_NarGustTravel);
                float ph=c.r*6.2832, cr=c.g;
                float ft=_NarFlutterTime*(0.8+0.4*cr);
                float2 d=0;

                // Yapraklar ve ince dallar: esintiyle rüzgâr yönüne eğilip geri gelir,
                // her öbek kendi yönünde ve zamanında hafifçe dalgalanır.
                float ang=(cr-0.5)*1.5;
                float2 dir=float2(cos(ang),sin(ang));
                float fl=sin(ft*5.65+ph)*0.62+sin(ft*11.9+ph*2.3+1.7)*0.38;
                float2 leaf=float2(1,-0.22)*g*_NarLeafLean*(0.7+0.6*cr)+dir*fl*_NarLeafFlutter*(0.3+0.7*g);
                // Daldaki narlar maskede düşük ağırlıklıdır; çok hafif sallanırlar.
                d+=leaf*m.r*S;

                // Otlar: esinti dalgası geçerken rüzgâr yönüne belirgin eğilir, sonra eski yerine döner.
                float gfl=sin(ft*7.5+ph*1.7)*0.7+sin(ft*13.1+ph*3.1)*0.3;
                float2 grass=float2(1,0.12)*g*_NarGrassLean*(0.65+0.7*cr)+float2(1,0)*gfl*_NarGrassFlutter*(0.25+0.75*g);
                d+=grass*m.g*S;

                // Güvenlik: kaydırma, en yakın sabit bölgeye uzaklığı geçemez (deformasyon olmaz).
                float maxd=max(0,m.b*32-1);
                float len=length(d);
                if(len>maxd) d*=maxd/max(len,1e-4);
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv-d*_MainTex_TexelSize.xy)*i.col;
            }
            ENDHLSL
        }
    }
}
