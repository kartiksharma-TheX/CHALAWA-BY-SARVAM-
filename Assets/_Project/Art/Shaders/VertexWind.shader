// Chhalawa/VertexWind
// URP 17 (Unity 6) two-sided vegetation card shader: world space vertex sway driven by
// _WindVector, amplitude masked by vertex colour red or UV2.y, alpha clipped.
Shader "Chhalawa/VertexWind"
{
    Properties
    {
        [MainTexture] _BaseMap("Foliage Atlas", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        // xyz = wind direction, length = wind speed.
        _WindVector("Wind Vector", Vector) = (0.8, 0, 0.35, 0)
        _WindStrength("Wind Strength", Range(0.0, 1.0)) = 0.25
        _WindFrequency("Wind Frequency", Float) = 1.6

        // 0 = use vertex colour red, 1 = use UV2.y.
        _WindMaskSource("Wind Mask Source (0 = vertex colour R, 1 = UV2.y)", Range(0.0, 1.0)) = 0.0

        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
            "IgnoreProjector" = "True"
        }

        // Shared code for every pass. Textures stay outside UnityPerMaterial for SRP batching.
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _WindVector;
            float _Cutoff;
            float _WindStrength;
            float _WindFrequency;
            float _WindMaskSource;
            float _Smoothness;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        // Vertex colour red (baked wind weight) or UV2.y, selected per material.
        half WindMask(half4 vertexColor, float2 uv2)
        {
            half fromColor = vertexColor.r;
            half fromUv2 = (half)uv2.y;
            return saturate(lerp(fromColor, fromUv2, (half)_WindMaskSource));
        }

        // World space sway: a slow primary wave plus a faster harmonic for flutter.
        float3 WindOffset(float3 positionWS, half mask)
        {
            float2 windDir = _WindVector.xz;
            float speed = length(windDir);
            windDir = speed > 1e-4 ? windDir / speed : float2(1.0, 0.0);

            // Phase offset from world position keeps neighbouring cards out of lockstep.
            float phase = _Time.y * max(speed, 0.05) * _WindFrequency
                        + positionWS.x * 0.55 + positionWS.z * 0.37;

            float gust = sin(phase) * 0.75 + sin(phase * 2.17 + 1.3) * 0.25;
            float amount = gust * _WindStrength * mask;

            float3 offset = float3(windDir.x, 0.0, windDir.y) * amount;
            offset.y -= abs(amount) * 0.25; // tips droop while being pushed
            return offset;
        }

        half3 VegetationLighting(InputData inputData, half3 albedo, half3 normalWS)
        {
            Light mainLight = GetMainLight(inputData.shadowCoord);
            half ndl = saturate(dot(normalWS, mainLight.direction));
            half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

            half3 color = mainLight.color * (ndl * shadow);
            // Cards are thin, so lift the shadowed side with a wrap term.
            color += mainLight.color * (saturate(-dot(normalWS, mainLight.direction)) * 0.15 * shadow);
            color += SampleSH(normalWS);
            return albedo * color;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            ZTest LEqual
            Cull Off
            AlphaToMask Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WindVert
            #pragma fragment WindFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                float fogCoord : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings WindVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                half mask = WindMask(input.color, input.uv2);
                positionWS += WindOffset(positionWS, mask);

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.shadowCoord = TransformWorldToShadowCoord(positionWS);
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 WindFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = tex.a * _BaseColor.a;
                clip(alpha - _Cutoff);

                half3 albedo = tex.rgb * _BaseColor.rgb;

                // Two sided cards: flip the normal towards the viewer.
                float3 normalWS = normalize(input.normalWS);
                if (dot(normalWS, GetWorldSpaceNormalizeViewDir(input.positionWS)) < 0.0)
                {
                    normalWS = -normalWS;
                }

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogCoord;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                half3 color = VegetationLighting(inputData, albedo, normalWS);
                color = MixFog(color, input.fogCoord);

                return half4(color, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WindShadowVert
            #pragma fragment WindShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            // Set by URP (ShadowUtils.SetupShadowCasterConstantBuffer) before each shadow map.
            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 GetShadowPositionHClip(float3 positionWS, float3 normalWS)
            {
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            ShadowVaryings WindShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                half mask = WindMask(input.color, input.uv2);
                positionWS += WindOffset(positionWS, mask);

                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = GetShadowPositionHClip(positionWS, normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 WindShadowFrag(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
