// Yol boyunca yükselen prosedürel alev. Zaman dışarıdan (_FireTime) verilir; böylece kayıt ve geri sarma deterministiktir.
Shader "Nora/Fire/Flame"
{
    Properties
    {
        [NoScaleOffset] _MaskTex ("Pencere maskesi", 2D) = "white" {}
        _Freq ("Dil sıklığı", Float) = 2.6
        _Speed ("Yükselme hızı", Float) = 2.4
        _Brightness ("Parlaklık", Range(0,3)) = 1.1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
            float _Freq, _Speed, _Brightness;
            float _FireTime, _Intensity, _Seed, _Spread, _Origin, _PathLength, _Height, _UseMask, _BaseFade, _EdgeFade;
            float4 _MaskSize;
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 mask:TEXCOORD1; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.mask=i.pos.xy/_MaskSize.xy+0.5; return o; }
            float hash(float2 p){ p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
            float vnoise(float2 p){ float2 i=floor(p), f=frac(p); f=f*f*f*(f*(f*6-15)+10);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y); }
            float fbm(float2 p){ float s=0,a=.5; for(int k=0;k<4;k++){ s+=a*vnoise(p); p=mul(float2x2(1.6,1.2,-1.2,1.6),p)+17.3; a*=.5; } return s/.9375; }
            half4 frag(V i):SV_Target
            {
                float s=i.uv.x, v=i.uv.y, y=v*_Height, t=_FireTime;
                float cov=1-smoothstep(_Spread-.45,_Spread,abs(s-_Origin));
                float e=min(s,_PathLength-s), edge=min(_EdgeFade,_PathLength*.45);
                cov*=smoothstep(0,edge,e+edge*.35*vnoise(float2(t*1.7,_Seed)));
                float gust=.35+1.0*vnoise(float2(s*_Freq*.55+_Seed*7.1,t*.8+_Seed))+.25*(vnoise(float2(s*_Freq*1.5-_Seed,t*2.1))-.5);
                float h=_Height*_Intensity*cov*saturate(gust);
                if(h<.02) return 0;
                float q=y/h;
                float2 p=float2(s*_Freq+_Seed*3.7,y*_Freq*.5-t*_Speed);
                p.x+=(fbm(p*.7+5.2)-.5)*1.5*saturate(q*1.2);
                float n=fbm(p*float2(1.5,1));
                float f=(1-q)+(n-.5)*lerp(.9,2.6,saturate(q));
                f-=(1-smoothstep(0,edge*1.3,e+(n-.5)*edge*1.4))*(.35+.6*q);   // yanlarda düz kenar kalmasın
                f*=smoothstep(1,.82,v);
                float a=smoothstep(.16,.5,f)*smoothstep(.0,1,(y-_BaseFade*.45*vnoise(float2(s*5+_Seed,t*1.3)))/_BaseFade)*saturate(cov*1.5);
                float heat=smoothstep(.15,1.5,f+(n-.5)*1.1);
                float3 c=lerp(float3(.42,.018,.0),float3(1,.16,.012),smoothstep(0,.32,heat));
                c=lerp(c,float3(1,.46,.06),smoothstep(.28,.62,heat));
                c=lerp(c,float3(1,.74,.27),smoothstep(.62,1,heat));
                if(_UseMask>.5) a*=SAMPLE_TEXTURE2D(_MaskTex,sampler_MaskTex,i.mask).r;
                return half4(c*a*_Brightness,a*.96);
            }
            ENDHLSL
        }
    }
}
