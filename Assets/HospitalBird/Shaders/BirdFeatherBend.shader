// Kuşun kuyruk ve uzun tüyleri için yumuşak bükülme. Renkleri değiştirmez; yalnızca kuyruk kökünden
// uzaklaştıkça artan bir açıyla pikselleri kökün etrafında döndürür (kuyruk tek parça levha gibi değil,
// kökten uca doğru gecikmeli dalgalanır). Gövde tarafındaki pikseller hiç hareket etmez.
// Değerler BirdRig tarafından MaterialPropertyBlock ile verilir.
Shader "Nora/BirdFeatherBend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _BendRoot ("Kök (uv)", Vector) = (0.5, 0.5, 0, 0)
        _BendDir ("Kuyruk yönü (uv, birim)", Vector) = (-0.4, -0.9, 0, 0)
        _BendLen ("Kuyruk boyu (piksel)", Float) = 500
        _Bend ("Sabit bükülme (radyan, uçta)", Float) = 0
        _Sway ("Dalgalanma genliği (radyan, uçta)", Float) = 0
        _SwayPhase ("Dalgalanma fazı", Float) = 0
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
            float4 _BendRoot, _BendDir;
            float _BendLen, _Bend, _Sway, _SwayPhase;
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
            V vert(A i){ V o; o.pos=TransformObjectToHClip(i.pos.xyz); o.uv=i.uv; o.col=i.col; return o; }

            half4 frag(V i):SV_Target
            {
                float2 px = (i.uv - _BendRoot.xy) * _MainTex_TexelSize.zw;   // kökten piksel vektörü
                float d = length(px);
                float2 dir = normalize(_BendDir.xy);
                float side = dot(px / max(d, 1e-3), dir);
                // yalnız kuyruk tarafı: kök çevresinde ve gövde yönünde ağırlık sıfır
                float w = smoothstep(-0.15, 0.35, side) * smoothstep(0.0, 60.0, d);
                float s = saturate(d / _BendLen);
                float th = (_Bend * smoothstep(0, 1, s) + _Sway * pow(s, 1.5) * sin(_SwayPhase - s * 3.2)) * w;
                float c = cos(th), sn = sin(th);
                // ters dönüşüm: hedef pikselin kaynağını bul
                float2 src = float2(c * px.x + sn * px.y, -sn * px.x + c * px.y);
                float2 uv = _BendRoot.xy + src * _MainTex_TexelSize.xy;
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (uv.x < 0 || uv.y < 0 || uv.x > 1 || uv.y > 1) col = 0;
                return col * i.col;
            }
            ENDHLSL
        }
    }
}
