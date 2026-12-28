// Life as a sword on the screen, breath as the thread below it. The clean sword turns into the cursed one as far as it has him.
// Pictures: make_ui_textures.py (life, life_dark, life_map, shards_map). A picture whose alpha is not full shows only the piece of that number.
Shader "Game/UI/LifeSword"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Clean", 2D) = "white" {}
        [NoScaleOffset] _Dark("Cursed", 2D) = "white" {}
        [NoScaleOffset] _Map("Along, Order, Glow, What", 2D) = "black" {}
        [NoScaleOffset] _Shards("Which Piece", 2D) = "black" {}
        _Held("Pieces Still On It", Float) = 99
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
            sampler2D _MainTex, _Dark, _Map, _Shards;
            float _Held, _Breath, _Corruption, _Beat, _Seen;
            struct Varyings { float4 at : SV_POSITION; float2 uv : TEXCOORD0; float2 piece : TEXCOORD1; };
            Varyings Vert(appdata_full v) { Varyings o; o.at = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.piece = float2(v.color.a > 0.99 ? 0 : round(v.color.a * 42.5), v.color.b); return o; }
            static const float2 Texel = 1.78 / float2(1024, 192), Corners[4] = { float2(-0.5, -0.5), float2(0.5, -0.5), float2(-0.5, 0.5), float2(0.5, 0.5) }; // a pixel of the screen
            float Number(float2 uv) { return round(tex2Dlod(_Shards, float4(uv, 0, 0)).r * 42.5); }
            float Is(float2 uv, float one) { return abs(Number(uv) - one) < 0.5; }
            half4 Frag(Varyings i) : SV_Target
            {
                float one = round(i.piece.x);
                half4 clean = tex2D(_MainTex, i.uv), dark = tex2D(_Dark, i.uv), map = tex2D(_Map, i.uv);
                float turned = _Corruption <= 0 ? 0 : smoothstep(map.g - 0.05, map.g + 0.05, _Corruption * 1.1);
                float edge = _Corruption <= 0 ? 0 : saturate(1 - abs(map.g - _Corruption * 1.1) / 0.05) * (clean.a > 0.5);
                half4 c;
                c.a = lerp(clean.a, dark.a, turned);
                c.rgb = lerp(clean.rgb * clean.a, dark.rgb * dark.a, turned) / max(c.a, 0.001);
                c.rgb = c.rgb * (1 - map.b * turned * (0.45 - 0.45 * _Beat)) + half3(0.9, 0.22, 0.04) * (edge * 0.55 + map.b * turned * _Beat * 0.6);
                bool thread = map.a > 0.3 && map.a < 0.75;
                if (one > 0)
                {
                    // A single piece that falls: only what is its own, its broken edges bright.
                    if (thread) { thread = false; c.a = 0; }
                    float own = 0, inner = 0;
                    for (int k = 0; k < 4; k++) { float2 to = Corners[k]; own += Is(i.uv + to * Texel * 0.45, one); inner += Is(i.uv + to * Texel * 2.0, one); }
                    c.a *= own * 0.25;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    i.piece.y = LinearToGammaSpaceExact(i.piece.y); // the canvas has turned the number into light
                    #endif
                    c.rgb *= lerp(0.45, 1.55, i.piece.y);
                    c.rgb += (1 - inner * 0.25) * lerp(half3(0.55, 0.58, 0.62), half3(0.95, 0.35, 0.10), turned) * 0.6;
                }
                else if (map.a >= 0.75)
                {
                    // What has broken off leaves only a shadow of where it was.
                    float there = 0;
                    for (int k = 0; k < 4; k++) there += Number(i.uv + Corners[k] * Texel * 0.45) < _Held + 0.5;
                    there *= 0.25;
                    c.rgb = lerp(half3(0.03, 0.03, 0.035), c.rgb, there);
                    c.a *= lerp(0.30, 1, there);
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
