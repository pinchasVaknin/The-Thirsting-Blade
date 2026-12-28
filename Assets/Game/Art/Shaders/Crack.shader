// The skin of a cursed blade: cracks one can look down into, with fire at the bottom, and wet blood that runs along the steel and is drunk by them.
// uv.x runs along the blade from guard to point, uv.y across it from the back to the edge. Where the cracks are: crack_map.png (make_sword_textures.py).
Shader "Game/Crack"
{
    Properties
    {
        [NoScaleOffset] _Map("Cracks", 2D) = "white" {}
        _Grown("How Far It Reaches", Range(0,1)) = 0
        _Heat("Light In It", Range(0,3)) = 0
        _Blood("Blood On The Steel", Range(0,1)) = 0
        _Drunk("How Much Of It Is Drunk", Range(0,1)) = 0
        _Flow("How Far The Blood Has Run, mm", Float) = 0
        [HDR] _HeatColor("Light", Color) = (6,0.42,0.06,1)
        _BloodColor("Blood", Color) = (0.20,0.004,0.004,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _HeatColor, _BloodColor; float _Grown, _Heat, _Blood, _Drunk, _Flow;
            CBUFFER_END
            TEXTURE2D(_Map); SAMPLER(sampler_Map);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            static const float2 Size = float2(720, 31); // millimetres
            static const float Deep = 2.6;

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            float4 Read(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Map, sampler_Map, uv, 0); }
            /// Millimetres to the rim of the nearest open crack; below 0 is inside.
            float Rim(float4 m)
            {
                float open = saturate((_Grown - m.b) * 9);
                return open <= 0 ? 8 : m.r * 8 - m.g * 1.5 * open * (1 + 0.22 * saturate(_Heat - 0.5)) + 0.02;
            }
            /// How thick the blood lies here: it runs in streams along the steel, gathers in beads, and goes to the cracks when it is drunk.
            float Wet(float2 mm, float toCrack)
            {
                float bend = Noise(mm * float2(0.045, 0.10));
                float streams = Noise(float2(mm.x * 0.014 - _Flow * 0.014, mm.y * 0.30 + bend * 2.2)), beads = Noise(float2(mm.x * 0.13 - _Flow * 0.05, mm.y * 0.42 + bend)), fine = Noise(mm * float2(0.45, 0.8) + 9);
                float much = _Blood * smoothstep(0.02, 0.45, mm.x / Size.x);
                float thick = streams * 0.56 + beads * 0.34 + fine * 0.10 - lerp(0.92, 0.38, much);
                // The point is empty first, and what is left creeps nearer and nearer to the cracks.
                float front = lerp(1.25, 0.02, _Drunk) + 0.16 * (bend - 0.5), near = lerp(34, 0, smoothstep(0.1, 1, _Drunk));
                thick -= 1.6 * smoothstep(front - 0.10, front + 0.06, mm.x / Size.x) + 0.10 * max(0, toCrack - near) * step(0.001, _Drunk);
                return thick * step(0.001, _Blood);
            }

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
                float2 mm = i.uv * Size;
                float3 along = TransformObjectToWorldDir(float3(0, 0, 1)), across = -TransformObjectToWorldDir(float3(0, 1, 0));
                float3 normal = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 seen = float3(dot(view, along), dot(view, across), max(0.18, dot(view, normal)));
                float pixel = max(length(fwidth(mm)), 0.03);

                float4 here = Read(i.uv);
                float rim = Rim(here), gap = saturate(0.5 - rim / pixel);
                // Down into the crack until its wall is met.
                float down = 0;
                if (gap > 0)
                {
                    float2 step = -seen.xy / seen.z * (Deep / 8) / Size;
                    for (int s = 1; s <= 8; s++)
                    {
                        float4 m = Read(i.uv + step * s);
                        if (Rim(m) > -m.g * 1.5 * 0.7 * (s / 8.0) * (s / 8.0)) break;
                        down = s / 8.0;
                    }
                }
                float boil = 0.65 + 0.7 * Noise(float2(mm.x * 0.16 - _Time.y * 0.9, mm.y * 0.3 + _Time.y * 0.35));
                half3 hot = lerp(half3(_HeatColor.r * 0.45, _HeatColor.g * 0.12, 0), _HeatColor.rgb * half3(1.25, 1.9, 1.6), down * down * boil);
                half3 inside = hot * _Heat * (0.16 + 1.15 * down) * boil + half3(0.012, 0.009, 0.008);

                // The lips are chipped and bent outwards, so they catch the light; the steel round them has changed its colour like steel in a fire.
                float2 px = float2(0.4, 0), slope = float2(Rim(Read(i.uv + px.xy / Size)) - rim, Rim(Read(i.uv + px.yx / Size)) - rim) / 0.4;
                float lip = _Grown > 0 ? exp(-max(rim, 0) * 2.4) : 0, burnt = _Grown > 0 ? exp(-max(rim, 0) * 0.55) : 0;
                float3 bent = normalize(normal + (along * slope.x + across * slope.y) * (-0.95 * lip) + along * (here.a - 0.5) * 0.7 * lip);
                Light sun = GetMainLight();
                half3 steel = GlossyEnvironmentReflection(reflect(-view, bent), 0.32, 1) * 0.75 + sun.color * pow(saturate(dot(bent, normalize(view + sun.direction))), 60) * 1.6;
                half3 temper = lerp(half3(0.62, 0.40, 0.20), half3(0.20, 0.15, 0.30), smoothstep(0.35, 0.75, burnt));
                half cover = burnt * 0.62;
                half3 colour = steel * temper * cover;
                // Its light lies on the steel, more at a flare.
                colour += _HeatColor.rgb * half3(0.55, 0.30, 0.2) * _Heat * (0.10 * exp(-max(rim, 0) * 0.9) + 0.030 * exp(-max(rim, 0) * 0.22)) * boil * step(0.001, _Grown);

                float wet = Wet(mm, max(rim, 0));
                if (wet > -0.05)
                {
                    float2 rise = float2(Wet(mm + float2(0.5, 0), max(rim, 0)) - wet, Wet(mm + float2(0, 0.5), max(rim, 0)) - wet) / 0.5;
                    float body = saturate(wet * 6), film = saturate(wet * 18);
                    float3 round = normalize(normal - (along * rise.x + across * rise.y) * 5.5 * (1 - body * 0.5));
                    float edge = pow(1 - saturate(dot(round, view)), 5);
                    half3 lit = sun.color * saturate(dot(round, sun.direction)) + SampleSH(round);
                    half3 blood = _BloodColor.rgb * lerp(2.1, 0.55, body) * lit
                        + GlossyEnvironmentReflection(reflect(-view, round), 0.08, 1) * (0.05 + 0.9 * edge) + sun.color * pow(saturate(dot(round, normalize(view + sun.direction))), 260) * 1.2
                        + _HeatColor.rgb * _Heat * 0.05 * exp(-max(rim, 0) * 0.5);
                    half over = film * lerp(0.80, 0.97, body);
                    colour = lerp(colour, blood, over);
                    cover = lerp(cover, 1, over);
                }
                // What runs in glistens on its way down.
                inside += _BloodColor.rgb * 1.4 * saturate(_Blood * 2) * smoothstep(0.02, 0.3, _Drunk) * (1 - _Drunk) * (1 - down);
                return half4(lerp(colour, inside, gap), lerp(cover, 1, gap));
            }
            ENDHLSL
        }
    }
}
