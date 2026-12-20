Shader "Lethe/Su"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} [HideInInspector] _Color ("Tint", Color) = (1,1,1,1) _Maske ("Su maskesi", 2D) = "black" {} _Parlama ("Tamamlanma parlamasi", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; UNITY_SKINNED_VERTEX_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            TEXTURE2D(_Maske); SAMPLER(sampler_Maske);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Parlama;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                SetUpSpriteInstanceProperties(); input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input); o.color = input.color * _Color * unity_SpriteColor; return o;
            }
            // 480x270 piksel duzeninde calisir: su satirlari bir piksel saga sola kayar, seyrek isiltilar goz kirpar.
            half4 frag(Varyings i) : SV_Target
            {
                const float2 B = float2(480, 270); float2 p = floor(i.uv * B); float t = floor(_Time.y * 8) / 8;
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, (p + .5) / B);
                half2 mk = SAMPLE_TEXTURE2D(_Maske, sampler_Maske, (p + .5) / B).rg; float par = _Parlama * mk.g; if (mk.r < .5) return c * i.color;
                float d = sin(p.y * .55 + t * 1.5 + sin(p.x * .035 + t * .4) * 2) + .5 * sin(p.y * 1.7 - t * 2.1 + p.x * .05);
                float2 k = (p + float2(d > .75 ? 1 : d < -.75 ? -1 : 0, 0) + .5) / B;
                if (SAMPLE_TEXTURE2D(_Maske, sampler_Maske, k).r > .5) c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, k);
                float g = frac(sin(dot(floor(p / float2(5, 1)), float2(12.9898, 78.233))) * 43758.5453);
                float s = step(.985, g) * saturate(sin(t * 1.3 + g * 900) * 2 - 1);
                c.rgb += s * lerp(half3(.05, .045, .14), half3(.16, .09, .12), par) + par * c.rgb * half3(.28, .16, .2);
                return c * i.color;
            }
            ENDHLSL
        }
    }
}
