// Kart figürü: tek parça onaylı çizim kesilmeden, yalnızca maskedeki saç uçları ve kumaş kenarları birkaç piksel salınır.
// Nefes ve baş hareketi bütün üst gövdeyi birlikte taşır; yüz, eller ve oranlar bozulmaz. Göz kapağı ayrı bir katmandır.
Shader "NoraVN/KartFigur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Figür", 2D) = "white" {}
        _Maske ("Hareket maskesi (K: saç, Y: kumaş)", 2D) = "black" {}
        _Kapak ("Göz kapakları (üst: kapalı, alt: yarım)", 2D) = "black" {}
        _KapakAlan ("Kapak alanı (uv: x, y, en, boy)", Vector) = (0,0,1,1)
        _Yerler ("Boyun x, boyun y, bel y, omuz y (piksel, üstten)", Vector) = (345,518,1028,608)
        _Miktar ("Nefes, baş kayması, saç, kumaş (piksel)", Vector) = (6,4,8,4)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Maske, _Kapak; float4 _MainTex_TexelSize, _KapakAlan, _Yerler, _Miktar;
            float4 _Durum;   // nefes, saç ve kumaş rüzgârı, baş kayması, baş eğimi (radyan)
            float2 _Saat;    // saniye, göz kapağı (0 açık, 1 yarım, 2 kapalı)
            struct v2f { float4 p : SV_POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.p = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 s = _MainTex_TexelSize.zw, p = float2(i.uv.x, 1 - i.uv.y) * s; float t = _Saat.x * 1.25; float2 m = tex2D(_Maske, i.uv).rg;
                p.y += _Durum.x * _Miktar.x * smoothstep(_Yerler.z, _Yerler.w, p.y);
                float bas = smoothstep(_Yerler.y + 40, _Yerler.y - 60, p.y); float2 r = p - _Yerler.xy;
                p -= bas * (float2(_Durum.z * _Miktar.y, 0) + _Durum.w * float2(-r.y, r.x));
                float sac = sin(t * 1.35 + p.y * .011 + p.x * .004) * .65 + sin(t * 2.31 + p.y * .019 + 1.7) * .35;
                p += m.r * _Durum.y * _Miktar.z * float2(sac, .3 * sin(t * 1.7 + p.x * .013));
                p += m.g * _Durum.y * _Miktar.w * float2(sin(t * 1.1 + p.x * .009 + .8), .35 * sin(t * 1.45 + p.x * .016));
                float2 uv = float2(p.x / s.x, 1 - p.y / s.y); fixed4 c = tex2D(_MainTex, uv);
                float2 k = (uv - _KapakAlan.xy) / _KapakAlan.zw;
                if (_Saat.y > .5 && all(k > .004) && all(k < .996)) { fixed4 g = tex2Dlod(_Kapak, float4(k.x, (k.y + (_Saat.y > 1.5 ? 1 : 0)) * .5, 0, 0)); c.rgb = lerp(c.rgb, g.rgb, g.a); }
                return c * i.c;
            }
            ENDHLSL
        }
    }
}
