// The skin of a cursed blade: a hairline crack that grows from the guard, light under it like lava under a crust, and blood that creeps into it.
// uv.x runs along the blade from guard to point, uv.y across it from the back to the edge.
Shader "Game/Crack"
{
    Properties
    {
        _Grown("How Far It Reaches", Range(0,1)) = 0
        _Heat("Light In It", Range(0,3)) = 0
        _Blood("Blood On The Steel", Range(0,1)) = 0
        [HDR] _HeatColor("Light", Color) = (7,0.75,0.12,1)
        _BloodColor("Blood", Color) = (0.34,0.008,0.006,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _HeatColor, _BloodColor; float _Grown, _Heat, _Blood;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            // Where the crack runs across the blade: broken steel goes in short straight pieces.
            float Broken(float x, float step, float seed) { float i = floor(x * step); return lerp(Hash(float2(i, seed)), Hash(float2(i + 1, seed)), frac(x * step)) - 0.5; }
            float Way(float x) { return 0.42 + 0.30 * Broken(x, 11, 3.1) + 0.13 * Broken(x, 37, 7.7); }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y;
                float off = abs(y - Way(x)) * 31; // millimetres
                float left = saturate((_Grown - x) / max(_Grown, 0.001)); // 1 at the guard, 0 at its end
                float wide = 0.75 * sqrt(left) * (0.65 + 0.7 * Noise(float2(x * 60, 1)));
                // Short side branches.
                float b = floor(x * 9), start = (b + 0.3 + 0.4 * Hash(float2(b, 5))) / 9, way = Hash(float2(b, 9)) > 0.5 ? 1 : -1, along = (x - start) * 9;
                float branch = along > 0 && along < 0.55 ? abs(y - Way(start) - way * along * 0.5 - 0.06 * Broken(x, 80, 2)) * 31 : 99;
                float thin = 0.34 * sqrt(left) * saturate(1 - along / 0.55);
                float fine = max(fwidth(y) * 31, 0.05);
                float gap = _Grown > 0 ? saturate((wide - off) / fine + 0.5) * step(0.001, left) : 0;
                gap = max(gap, _Grown > 0 && left > 0 ? saturate((thin - branch) / fine + 0.5) : 0);
                float near = min(off - wide, branch - thin);
                float glow = _Heat * exp(-max(near, 0) * 0.55) * saturate(left * 6);
                float pulse = 0.8 + 0.2 * Noise(float2(x * 24 - _Time.y * 0.7, _Time.y * 0.5));
                half3 light = _HeatColor.rgb * (glow * 0.30 + gap * _Heat) * pulse;

                // The blood draws itself together into threads that run to the crack, and is gone.
                float streams = Noise(float2(x * 13 + 1.5 * Noise(float2(x * 40, y * 5)), y * 13 + 3)), drops = Noise(float2(x * 120, y * 5 + 11)), pools = Noise(float2(x * 6, y * 1.5 + 5));
                float reach = _Blood * 1.35, wet = saturate((streams * 0.5 + drops * 0.22 + pools * 0.4 - lerp(0.95, 0.52, _Blood)) * 5) * saturate((reach - off / 31) * 7) * step(0.001, _Blood) * smoothstep(0.03, 0.3, x);
                wet = max(wet, _Blood > 0 ? gap * saturate(_Blood * 3) : 0);
                float3 normal = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                normal *= dot(normal, view) < 0 ? -1 : 1;
                Light sun = GetMainLight();
                half3 lit = sun.color * saturate(dot(normal, sun.direction)) + SampleSH(normal);
                half shine = pow(saturate(dot(normal, normalize(view + sun.direction))), 90) * 0.9 + 0.10;
                half3 blood = _BloodColor.rgb * lit + shine * 0.25 * SampleSH(reflect(-view, normal));
                half3 colour = blood * wet * (1 - gap * (1 - saturate(_Blood * 3))) + light;
                half cover = saturate(max(wet, gap * 0.94)); // the open crack is black
                return half4(colour, cover);
            }
            ENDHLSL
        }
    }
}
