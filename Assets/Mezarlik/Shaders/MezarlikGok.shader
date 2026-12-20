Shader "Nora/Mezarlik/Gok"
{
    Properties { _Gok("Gökyüzü", 2D) = "white" {} _Donus("Dönüş", Range(0,1)) = 0 _Ton("Ton", Color) = (1,1,1,1) _Ust("Başucu", Color) = (.5,.64,.82,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex T
            #pragma fragment F
            #include "MezarlikOrtak.hlsl"
            TEXTURE2D(_Gok); SAMPLER(sampler_Gok); float _Donus; float4 _Ton, _Ust;
            struct D { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            D T(float4 p : POSITION){ D o; o.p = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            half4 F(D i) : SV_Target
            {
                float3 d = normalize(i.d); float e = asin(clamp(d.y,-1,1)) / 1.05; float u = atan2(d.x, d.z)/6.2831853 + _Donus + _MzRuzgar.w*.00012;
                float4 uv = float4(u, frac(u+.5)-.5, saturate(e), 0); float x = fwidth(uv.x) < fwidth(uv.y) ? uv.x : uv.y;       // dikişte mip çizgisi olmasın
                float3 c = SAMPLE_TEXTURE2D_GRAD(_Gok, sampler_Gok, float2(x, clamp(uv.z,.004,.996)), ddx(x), ddy(x)).rgb; c = lerp(c, _Ust.rgb, smoothstep(.82, 1, e)); return half4(c*_Ton.rgb, 1);
            }
            ENDHLSL
        }
    }
}
