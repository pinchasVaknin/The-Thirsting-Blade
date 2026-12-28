// The map on the screen: ink on paper where Ren has been, bare paper where he has not. _Known has one point for every field of Explored.
Shader "Game/UI/Chart"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Ink And Paper", 2D) = "white" {}
        [NoScaleOffset] _Paper("Bare Paper", 2D) = "white" {}
        [NoScaleOffset] _Known("Known", 2D) = "black" {}
        _Seen("Seen", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Paper, _Known;
            float _Seen;
            struct Varyings { float4 at : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(appdata_base v) { Varyings o; o.at = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float torn = Noise(uv * 60) * 0.6 + Noise(uv * 150) * 0.4;
                float known = 0;
                for (int k = 0; k < 4; k++) known += tex2D(_Known, uv + (float2(k & 1, k >> 1) - 0.5) / 96.0 * 1.3).r * 0.25;
                float ink = smoothstep(0.30, 0.62, known + (torn - 0.5) * 0.42);
                half3 c = lerp(tex2D(_Paper, uv).rgb, tex2D(_MainTex, uv).rgb, ink);
                // The rim of what is known is damp with ink.
                c *= 1 - 0.13 * saturate(1 - abs(ink - 0.5) * 2);
                // The paper has a worn edge.
                float2 rim = min(uv, 1 - uv);
                float inside = min(rim.x, rim.y) - 0.006 * Noise(uv * 38) - 0.004 * Noise(uv * 140);
                return half4(c * (0.72 + 0.28 * smoothstep(0, 0.05, inside)), smoothstep(0, 0.002, inside) * _Seen);
            }
            ENDHLSL
        }
    }
}
