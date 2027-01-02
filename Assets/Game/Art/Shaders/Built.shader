// Houses: one light, a normal map, and what make_house.py has painted into the corners of the model:
// red = how much of the sky is seen from here, green = moss, blue = light of the hearth. So a dark room with a fire in it costs no lamp and no lightmap.
Shader "Game/Built"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour (alpha: smoothness)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _Smoothness("Smoothness", Range(0,1)) = 1
        [Toggle(_RELIEF)] _Relief("Alpha is height: stones stand out of the wall", Float) = 0
        _Depth("Height, in parts of the picture", Range(0,0.1)) = 0.027
        [HDR] _EmissionColor("Glow", Color) = (0,0,0,1)
        _MossColor("Moss", Color) = (0.25,0.31,0.11,1)
        [HDR] _FireColor("Light Of The Hearth", Color) = (2.6,1.15,0.42,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]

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
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _EmissionColor; half4 _MossColor; half4 _FireColor; half _Smoothness; half _Depth; half _Relief; float _Cull;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 paint : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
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
            #pragma shader_feature_local_fragment _RELIEF
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 normalFog : TEXCOORD2; half4 tangent : TEXCOORD3; half3 paint : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalFog = half4(TransformObjectToWorldNormal(v.normalOS), ComputeFogFactor(o.positionCS.z));
                o.tangent = half4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.paint = v.paint.rgb;
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                DISSOLVE(i.positionCS);
                half3 plain = normalize(i.normalFog.xyz) * (front ? 1 : -1);
                half3 side = cross(plain, i.tangent.xyz) * i.tangent.w;
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half open = 1, lit = 1;
                #if defined(_RELIEF)
                    // From near the look goes down between the stones until it meets one; far away nobody sees the difference.
                    half near = saturate((30 - distance(_WorldSpaceCameraPos, i.positionWS)) / 12);
                    float2 dx = ddx(i.uv), dy = ddy(i.uv);
                    UNITY_BRANCH if (near > 0)
                    {
                        float2 way = float2(dot(view, i.tangent.xyz), dot(view, side)) / max(dot(view, plain), 0.35) * (_Depth * near);
                        half high = 1, last = 1, was = 1;
                        for (int k = 0; k < 7; k++)
                        {
                            half here = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv - way * (1 - high), dx, dy).a;
                            if (here >= high) { half over = here - high, under = last - was; high += over / max(over + under, 1e-3) / 7; break; }
                            last = high; was = here; high -= 1.0 / 7;
                        }
                        i.uv -= way * (1 - high);
                        // A stone keeps the sun from the one beside it.
                        float2 up = float2(dot(sun.direction, i.tangent.xyz), dot(sun.direction, side)) / max(dot(sun.direction, plain), 0.25) * _Depth;
                        half at = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv, dx, dy).a;
                        half a = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv + up * 0.25, dx, dy).a - at - 0.25, b = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv + up * 0.55, dx, dy).a - at - 0.55;
                        lit = 1 - near * saturate(max(a, b) * 6);
                    }
                    half4 base = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv, dx, dy);
                    open = lerp(0.30, 1.08, smoothstep(0.1, 0.85, base.a)); // little of the sky is seen from between the stones
                    base.a = lerp(0.02, 0.42, base.a * base.a) * saturate(0.35 + base.g * 1.6); // worn smooth where it stands out, each stone in its own way, rough in the joints
                #else
                    half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #endif
                half3 albedo = base.rgb * _BaseColor.rgb;
                half tone = dot(base.rgb, half3(0.4, 0.4, 0.2));
                half moss = smoothstep(0.35, 0.75, i.paint.g + (0.3 - tone) * 0.5); // begins in the dark hollows between the reeds
                albedo = lerp(albedo, _MossColor.rgb * (0.45 + tone * 1.6), moss * 0.75);
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 normal = normalize(bump.x * i.tangent.xyz + bump.y * side + bump.z * plain);
                half3 sunlight = sun.color * (sun.shadowAttenuation * lit) * saturate(dot(normal, sun.direction)) * smoothstep(0.19, 0.30, i.paint.r); // where hardly any sky is seen there is no sun either: hides the pinholes of the shadow map
                half smooth = base.a * _Smoothness * (1 - moss);
                half shine = pow(saturate(dot(normal, normalize(view + sun.direction))), exp2(smooth * 9 + 1)) * smooth * smooth * 2;
                half rim = pow(1 - saturate(dot(normal, view)), 5) * smooth * 0.6;
                half flicker = 0.88 + 0.07 * sin(_Time.y * 7.3) + 0.05 * sin(_Time.y * 12.9 + 1.7);
                half3 sky = SampleSH(normal) * (i.paint.r * open);
                half3 light = sunlight + sky + _FireColor.rgb * (i.paint.b * flicker);
                half3 colour = albedo * light + sunlight * shine + sky * rim + _EmissionColor.rgb * base.rgb;
                return half4(MixFog(colour, i.normalFog.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull Front // the far side of a wall casts the shadow: no push away from the light is needed, and no sun creeps in along the floor
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 cs = TransformObjectToHClip(v.positionOS.xyz);
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { DISSOLVE(p); return 0; }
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
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { DISSOLVE(p); return p.z; }
            ENDHLSL
        }
    }
}
