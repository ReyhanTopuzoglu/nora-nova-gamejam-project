// Pencere ardı ve tavan boşluklarında görünen derin ateş: düz yüzeyde akan kor/alev dokusu.
Shader "Nora/YananEv/AtesPerdesi"
{
    Properties { [NoScaleOffset] _Gurultu ("Gürültü", 2D) = "gray" {} _Brightness ("Parlaklık", Range(0,6)) = 1.4 _Olcek ("Ölçek", Float) = .35 _Akis ("Akış", Vector) = (0,.35,0,0) _Doluluk ("Doluluk", Range(0,1)) = .5 _Alt ("Zemin rengi", Color) = (.03,.008,.004,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "YananEvOrtak.hlsl"
            TEXTURE2D(_Gurultu); SAMPLER(sampler_Gurultu);
            CBUFFER_START(UnityPerMaterial)
            float4 _Akis, _Alt; float _Brightness, _Olcek, _Doluluk;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; };
            V vert(A i){ V o; o.ws=TransformObjectToWorld(i.pos.xyz); o.pos=TransformWorldToHClip(o.ws); o.uv=i.uv; return o; }
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*_Olcek, f=_Akis.xy*_Time.y; float4 a=SAMPLE_TEXTURE2D(_Gurultu,sampler_Gurultu,p-f*.4); float4 b=SAMPLE_TEXTURE2D(_Gurultu,sampler_Gurultu,p*float2(2.3,1.4)-f+(a.rg-.5)*.25);
                float v=smoothstep(1-_Doluluk-.35,1-_Doluluk+.45,a.b*.55+b.g*.6);
                float3 c=lerp(_Alt.rgb,float3(.85,.07,.004),smoothstep(0,.35,v)); c=lerp(c,float3(1,.33,.03),smoothstep(.3,.7,v)); c=lerp(c,float3(1,.66,.2),smoothstep(.7,1,v));
                return half4(YEDumanUygula(c*_Brightness*(.4+v),i.ws),1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 v(float4 p:POSITION):SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 f(float4 p:SV_POSITION):SV_Target { return p.z; }
            ENDHLSL }
    }
}
