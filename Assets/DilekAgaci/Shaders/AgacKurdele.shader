// Dala bağlı kurdele: bağlandığı nokta sabit, aşağı indikçe artan yumuşak dalga. Resmin pikselleri değişmez, yalnızca yer değiştirir.
Shader "DilekAgaci/Kurdele"
{
    Properties { [PerRendererData] _MainTex ("Kurdele", 2D) = "white" {} }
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _Kutu,_Bag,_Salinim;   // kutu x0 y0 x1 y1 | bağ x, bağ y, alt y | genlik px, hız, faz, eğim px
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col*unity_SpriteColor; return o; }
            half4 frag(V i):SV_Target
            {
                float2 b=_Kutu.zw-_Kutu.xy, p=_Kutu.xy+float2(i.uv.x,1-i.uv.y)*b; float t=_AgacSaat*_Salinim.y, f=_Salinim.z;
                float h=saturate((p.y-_Bag.y)/(_Bag.z-_Bag.y)), k=h*sqrt(h), g=_AgacGuc*_Salinim.x;
                float2 d;
                d.x=k*(g*(sin(t*1.45+f)*0.6+sin(t*2.5+f*1.7-h*3.4)*0.4)+_Salinim.w*_AgacGuc);
                d.y=h*g*0.30*sin(t*2.1+f*1.3-(p.x-_Bag.x)*0.055)-k*g*0.12;
                float2 uv=(p-d-_Kutu.xy)/b; uv.y=1-uv.y;
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                c.a*=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                return c*i.col;
            }
            ENDHLSL
        }
    }
}
