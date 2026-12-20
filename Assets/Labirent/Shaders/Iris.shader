Shader "Lumi/Iris"
{
    Properties { [PerRendererData] _MainTex ("", 2D) = "white" {} _Color ("Renk", Color) = (.07,.045,.15,1) _Yaricap ("Yaricap", Float) = 0 _Merkez ("Merkez", Vector) = (.5,.5,1.78,270) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color, _Merkez; float _Yaricap;
            struct v2f { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.p = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float2 a = float2(_Merkez.z, 1), uv = (floor(i.uv * a * _Merkez.w) + .5) / _Merkez.w;   // sanat pikseline oturan kenar
                float m = length(uv - _Merkez.xy * a); float4 c = _Color; c.a = m > _Yaricap ? 1 : 0;
                if (m > _Yaricap && m < _Yaricap + .012 && _Yaricap > .01) c.rgb = float3(.95, .74, .42);
                return c;
            }
            ENDHLSL
        }
    }
}
