// Leaves and grass: alpha-tested, two-sided, one light, light shining through, and wind. Deliberately cheap.
Shader "Game/Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap("Leaves", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _RootColor("Root Tint", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.4
        _Wind("Wind Strength", Float) = 0.05
        _BendHeight("Height Of Full Bend", Float) = 3
        _UpNormal("Normal Points Up", Range(0,1)) = 0.5
        _Translucency("Light Through Leaves", Range(0,1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #pragma multi_compile_instancing
        #pragma multi_compile _ LOD_FADE_CROSSFADE // one version of a model dissolves into the next
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #define DISSOLVE(positionCS) LODFadeCrossFade(positionCS)
        #else
            #define DISSOLVE(positionCS)
        #endif
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _RootColor;
            half _Cutoff; float _Wind; float _BendHeight; half _UpNormal; half _Translucency;
        CBUFFER_END
        float4 _LaidDown; // where something is spread on the ground, and how far round it the grass is pressed down; w 0: nowhere

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 shade : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID }; // shade: darker inside the crown; white where a model has none

        float3 WindPosition(float3 positionOS, out float height)
        {
            float3 p = TransformObjectToWorld(positionOS);
            float3 origin = TransformObjectToWorld(float3(0, 0, 0));
            height = saturate((p.y - origin.y) / _BendHeight);
            float gust = sin(_Time.y * 0.9 + origin.x * 0.12 + origin.z * 0.09) * 0.6 + 0.7;
            float flutter = sin(_Time.y * 4.3 + p.x * 2.1 + p.z * 1.7) * 0.35;
            p.xz += float2(0.8, 0.55) * ((gust + flutter) * _Wind * height * height);
            float2 away = origin.xz - _LaidDown.xz;
            p.y -= saturate((_LaidDown.w * _LaidDown.w - dot(away, away)) * 6) * saturate(1.5 - (p.y - origin.y)) * max(0, p.y - origin.y);
            return p;
        }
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
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 normalFog : TEXCOORD2; half2 height : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float height; o.positionWS = WindPosition(v.positionOS.xyz, height); o.height = half2(height, v.shade.r);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalFog.xyz = normalize(lerp(TransformObjectToWorldNormal(v.normalOS), float3(0, 1, 0), _UpNormal));
                o.normalFog.w = ComputeFogFactor(o.positionCS.z);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                DISSOLVE(i.positionCS);
                half4 leaf = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(leaf.a - _Cutoff);
                half3 albedo = leaf.rgb * lerp(_RootColor.rgb, _BaseColor.rgb, i.height.x) * i.height.y;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half facing = dot(i.normalFog.xyz, sun.direction);
                half wrapped = saturate(facing * 0.7 + 0.3);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half through = pow(saturate(dot(-view, sun.direction)), 4) * _Translucency * 1.6 + _Translucency * 0.35;
                half3 light = sun.color * sun.shadowAttenuation * (wrapped + through) + SampleSH(i.normalFog.xyz) * lerp(0.55, 1, i.height.x);
                return half4(MixFog(albedo * light, i.normalFog.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float3 _LightDirection;
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v);
                float height; float3 p = WindPosition(v.positionOS.xyz, height);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs; o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { DISSOLVE(i.positionCS); clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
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
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); float h; o.positionCS = TransformWorldToHClip(WindPosition(v.positionOS.xyz, h)); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o; }
            half4 Frag(Varyings i) : SV_Target { DISSOLVE(i.positionCS); clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return i.positionCS.z; }
            ENDHLSL
        }
    }
}
