// Running water, seen from above: how deep it is stands in the corners of the mesh (red), the texture runs with the stream. Nothing is read back from the picture, so it is as cheap as the ground.
Shader "Game/Stream"
{
    Properties
    {
        [Normal] _BumpMap("Ripples", 2D) = "bump" {}
        _Bed("Stones Of The Bed", Color) = (0.17,0.145,0.105,1)
        _Deep("Deep Water", Color) = (0.030,0.052,0.045,1)
        _Speed("Metres A Second", Float) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _Bed; half4 _Deep; float _Speed;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 paint : COLOR; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #pragma multi_compile_fog
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half2 depthFog : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv; o.depthFog = half2(v.paint.r, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float run = _Time.y * _Speed * 0.25;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * float2(1.1, 0.8) - float2(0, run)));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.yx * float2(1.9, 2.3) - float2(run * 2.6, run * 0.25)));
                half2 slope = a.xy + b.xy * 0.7;
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half calm = saturate(1.2 - length(_WorldSpaceCameraPos - i.positionWS) * 0.018); // far away the ripples are too small to be seen one by one
                half3 normal = normalize(half3(slope.x, 1.9, slope.y) * half3(calm, 1, calm));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 sunlight = sun.color * sun.shadowAttenuation;

                // Below: the bed, darker the deeper it lies, broken by the ripples.
                half deep = saturate(i.depthFog.x + slope.x * 0.25);
                half3 below = lerp(_Bed.rgb * (0.8 + slope.y * 0.9), _Deep.rgb, smoothstep(0.05, 0.9, deep)) * (sunlight * 0.8 + SampleSH(half3(0, 1, 0)));
                // Above: the sky between the crowns, and at a flat angle the dark wood.
                half3 mirrored = reflect(-view, normal);
                half3 sky = SampleSH(half3(0, 1, 0)) * lerp(half3(0.10, 0.13, 0.10), half3(0.85, 0.92, 1.0), smoothstep(0.25, 0.85, mirrored.y + slope.y * 0.5));
                half fresnel = 0.10 + 0.85 * pow(1 - saturate(dot(normal, view)), 2.6);
                half3 colour = lerp(below, sky, fresnel);
                colour += sunlight * pow(saturate(dot(normal, normalize(view + sun.direction))), 220) * 2.5;
                // A little foam where it runs thin over the stones.
                half thin = (1 - smoothstep(0.04, 0.34, i.depthFog.x)) * smoothstep(0.30, 0.75, a.y + b.x + 0.35);
                colour = lerp(colour, half3(0.55, 0.58, 0.56) * (sunlight * 0.7 + SampleSH(normal)), thin * 0.45);
                return half4(MixFog(colour, i.depthFog.y), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
