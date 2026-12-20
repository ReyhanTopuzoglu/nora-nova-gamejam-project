Shader "Lethe/Iris"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} [HideInInspector] _Color ("Tint", Color) = (1,1,1,1) _Yaricap ("Yaricap (piksel)", Float) = 0 _Merkez ("Merkez (piksel)", Vector) = (240,135,0,0) }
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
            
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Yaricap; float4 _Merkez;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                SetUpSpriteInstanceProperties(); input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input); o.color = input.color * _Color * unity_SpriteColor; return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float m = length(floor(i.uv * float2(480, 270)) + .5 - _Merkez.xy); half4 c = i.color; c.a = m > _Yaricap;
                if (m > _Yaricap && m < _Yaricap + 3 && _Yaricap > 2) c.rgb = half3(.95, .70, .50);
                return c;
            }
            ENDHLSL
        }
    }
}
