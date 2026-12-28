// Life as a sword on the screen, breath as the thread below it. The clean sword turns into the cursed one as far as it has him.
// Pictures: make_ui_textures.py (life, life_dark, life_map).
Shader "Game/UI/LifeSword"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Clean", 2D) = "white" {}
        [NoScaleOffset] _Dark("Cursed", 2D) = "white" {}
        [NoScaleOffset] _Map("Along, Order, Glow, What", 2D) = "black" {}
        _Life("Life", Range(0,1)) = 1
        _Wound("Life A Moment Ago", Range(0,1)) = 1
        _Breath("Breath", Range(0,1)) = 1
        _Corruption("How Far It Has Him", Range(0,1)) = 0
        _Beat("Its Heart", Range(0,1)) = 0
        _Seen("Seen", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Dark, _Map;
            float _Life, _Wound, _Breath, _Corruption, _Beat, _Seen;
            struct Varyings { float4 at : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(appdata_base v) { Varyings o; o.at = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 clean = tex2D(_MainTex, i.uv), dark = tex2D(_Dark, i.uv), map = tex2D(_Map, i.uv);
                float turned = _Corruption <= 0 ? 0 : smoothstep(map.g - 0.05, map.g + 0.05, _Corruption * 1.1);
                float edge = _Corruption <= 0 ? 0 : saturate(1 - abs(map.g - _Corruption * 1.1) / 0.05) * (clean.a > 0.5);
                half4 c;
                c.a = lerp(clean.a, dark.a, turned);
                c.rgb = lerp(clean.rgb * clean.a, dark.rgb * dark.a, turned) / max(c.a, 0.001);
                c.rgb = c.rgb * (1 - map.b * turned * (0.45 - 0.45 * _Beat)) + half3(0.9, 0.22, 0.04) * (edge * 0.55 + map.b * turned * _Beat * 0.6);
                bool thread = map.a > 0.3 && map.a < 0.75;
                if (map.a >= 0.75)
                {
                    float there = smoothstep(_Life + 0.004, _Life - 0.004, map.r), lost = smoothstep(_Wound + 0.004, _Wound - 0.004, map.r) * (1 - there);
                    half3 gone = lerp(half3(0.05, 0.045, 0.05), half3(0.62, 0.05, 0.03), lost);
                    float cut = exp(-pow((map.r - _Life) / 0.006, 2)) * (_Life < 0.995);
                    c.rgb = lerp(gone, c.rgb, there) + half3(1, 0.25, 0.12) * cut * 0.8;
                    c.a *= lerp(lerp(0.55, 0.95, lost), 1, there);
                }
                if (thread)
                {
                    float there = smoothstep(_Breath + 0.006, _Breath - 0.006, map.r);
                    half3 cord = lerp(half3(0.86, 0.36, 0.20), half3(0.93, 0.82, 0.58), smoothstep(0.12, 0.4, _Breath));
                    half4 line_ = half4(lerp(half3(0.08, 0.07, 0.06), cord, there), map.b * lerp(0.45, 0.95, there));
                    c.rgb = lerp(c.rgb, line_.rgb, line_.a);
                    c.a = max(c.a, line_.a);
                }
                c.a *= _Seen;
                return c;
            }
            ENDHLSL
        }
    }
}
