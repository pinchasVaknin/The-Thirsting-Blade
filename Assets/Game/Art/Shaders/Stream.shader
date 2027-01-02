// Running water, seen from above. One looks through it to the real bed, which fades with the depth of the water (red in the corners of the mesh);
// it mirrors trees and sky (_StreamMirror, taken by Brook) the more, the flatter one looks at it; where it is thin, falls or meets a stone (green) it foams.
Shader "Game/Stream"
{
    Properties
    {
        [Normal] _BumpMap("Ripples", 2D) = "bump" {}
        _Water("Colour Of Deep Water", Color) = (0.045,0.085,0.070,1)
        _Flow("Metres A Second", Float) = 0.9
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_StreamMirror); SAMPLER(sampler_StreamMirror);
            float _StreamMirrors;
            CBUFFER_START(UnityPerMaterial)
                half4 _Water; float _Flow;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 paint : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 paintFog : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv; o.paintFog = half3(v.paint.rg, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half3 Ripple(float2 uv) { return UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv)); }

            half4 Frag(Varyings i) : SV_Target
            {
                half deep = i.paintFog.x, wild = i.paintFog.y;
                clip(deep - 0.002);
                float run = _Time.y * _Flow * 0.25; // the texture counts in fours of metres
                // Long waves that go with the water, and short ones that go a little slower and across.
                half3 a = Ripple(i.uv * float2(1.0, 0.55) - float2(0, run * 0.55));
                half3 b = Ripple(i.uv.yx * float2(1.7, 2.1) + float2(-run * 1.45, run * 0.18));
                half3 c = Ripple(i.uv * float2(3.6, 2.4) - float2(run * 0.3, run * 2.1));
                half2 slope = a.xy * 0.55 + b.xy * 0.45 + c.xy * (0.25 + wild * 0.8);
                float away = length(_WorldSpaceCameraPos - i.positionWS);
                half3 view = (_WorldSpaceCameraPos - i.positionWS) / away;
                half calm = 0.30 + 0.70 * saturate(1.25 - away * 0.035); // far away they are too small to be seen one by one
                half3 normal = normalize(half3(slope.x * calm, 2.6 - wild, slope.y * calm));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 sunlight = sun.color * sun.shadowAttenuation, day = SampleSH(half3(0, 1, 0));

                // Through it: red goes first, then the rest. A flat look goes a longer way through the water.
                half metres = deep * 0.6;
                half way = metres * (1.0 + 0.55 / max(view.y, 0.22));
                half3 passes = exp(-way * half3(3.4, 1.7, 2.1));
                half opaque = 1 - dot(passes, half3(0.33, 0.34, 0.33));
                half3 colour = _Water.rgb * (sunlight * 0.7 + day) * (1 - passes);
                // The sun, gathered by the waves, plays over the bed.
                half net = pow(saturate(1 - abs(a.x + b.y + c.x * 0.6) * 1.7), 7);
                colour += sunlight * net * passes * half3(0.15, 0.14, 0.10) * smoothstep(0.02, 0.3, deep);

                // On it: what stands over the water, drawn out by the waves.
                half fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(normal, view)), 4.2);
                float2 at = GetNormalizedScreenSpaceUV(i.positionCS) + slope * calm * float2(0.035, 0.075) / (1 + away * 0.06);
                half up = saturate(reflect(-view, normal).y);
                half3 sky = day * lerp(half3(0.16, 0.20, 0.17), half3(0.85, 0.93, 1.0), smoothstep(0.15, 0.8, up));
                half3 mirrored = lerp(sky, SAMPLE_TEXTURE2D(_StreamMirror, sampler_StreamMirror, saturate(at)).rgb, _StreamMirrors);
                mirrored = min(mirrored, 1.1); // the sun itself would be a white patch
                colour = lerp(colour, mirrored, fresnel);
                half alpha = lerp(opaque, 1, fresnel);
                half glint = pow(saturate(dot(normal, normalize(view + sun.direction))), 900);
                colour += min(sunlight * glint, 0.45);

                // Foam: a thin line at the bank, more where it falls and round the stones, torn by the waves.
                half torn = saturate(0.5 + (a.x + b.x) * 0.9 + c.y * 1.1);
                half bank = (1 - smoothstep(0.03, 0.16, deep)) * 0.42;
                half much = max(bank, wild * 0.72);
                half foam = smoothstep(1 - much, 1.25 - much * 0.6, torn) * 0.8;
                colour = lerp(colour, half3(0.55, 0.59, 0.58) * (sunlight * 0.45 + day * 0.8), foam);
                alpha = lerp(alpha, 1, foam);

                half edge = smoothstep(0.002, 0.05, deep); // it has no rim
                colour = MixFogColor(colour, unity_FogColor.rgb * alpha, i.paintFog.z);
                return half4(colour * edge, alpha * edge);
            }
            ENDHLSL
        }
    }
}
