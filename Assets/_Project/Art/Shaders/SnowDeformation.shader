// Chhalawa/SnowDeformation
// URP 17 (Unity 6) snow shader: heightmap driven vertex displacement, wind normal
// perturbation and a footprint carve strength. Drives the Himalayan drift meshes.
Shader "Chhalawa/SnowDeformation"
{
    Properties
    {
        [MainTexture] _BaseMap("Snow Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Snow Color", Color) = (0.92, 0.95, 1.0, 1.0)

        // Global height map: R = snow height (0-1), G = footprint mask (0-1).
        // Set once per level with Shader.SetGlobalTexture("_SnowHeightMap", tex)
        // or assign a baked map on the material to override it locally.
        _SnowHeightMap("Snow Height Map (R height, G footprint)", 2D) = "black" {}
        _SnowOrigin("Height Map Origin (XZ world)", Vector) = (0, 0, 0, 0)
        _SnowSize("Height Map Size (XZ world metres)", Vector) = (32, 32, 0, 0)
        _SnowDepth("Snow Depth (m)", Float) = 0.35
        _FootprintStrength("Footprint Strength", Range(0.0, 1.0)) = 0.6

        // xyz = wind direction, length = wind speed.
        _WindVector("Wind Vector", Vector) = (0.8, 0, 0.35, 0)
        _WindStrength("Wind Strength", Range(0.0, 1.0)) = 0.35
        _WindScale("Wind Ripple Scale", Float) = 2.5

        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.15
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        // Shared code for every pass: material CBUFFER, textures, helpers.
        // Textures and samplers stay outside UnityPerMaterial so SRP batching stays valid.
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _SnowOrigin;
            float4 _SnowSize;
            float4 _WindVector;
            float _SnowDepth;
            float _FootprintStrength;
            float _WindStrength;
            float _WindScale;
            float _Smoothness;
            float _Metallic;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_SnowHeightMap);
        SAMPLER(sampler_SnowHeightMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 normalWS : TEXCOORD2;
            float3 viewDirWS : TEXCOORD3;
            float4 shadowCoord : TEXCOORD4;
            float fogCoord : TEXCOORD5;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // R = snow height, G = footprint mask, both sampled in world space.
        float SampleSnowHeight(float2 worldXZ, out float footprintMask)
        {
            float2 size = max(_SnowSize.xy, float2(0.0001, 0.0001));
            float2 uv = (worldXZ - _SnowOrigin.xy) / size;
            float4 texel = SAMPLE_TEXTURE2D_LOD(_SnowHeightMap, sampler_SnowHeightMap, uv, 0.0);
            footprintMask = texel.g;
            return texel.r;
        }

        float3 DisplaceSnow(float3 positionWS, float3 normalWS)
        {
            float footprintMask;
            float height = SampleSnowHeight(positionWS.xz, footprintMask);
            float carve = footprintMask * _FootprintStrength;
            float offset = (height - carve) * _SnowDepth;
            return positionWS + normalWS * offset;
        }

        // Wind ripples roll along _WindVector and tilt the shading normal.
        float3 PerturbSnowNormal(float3 normalWS, float3 positionWS)
        {
            float2 windDir = _WindVector.xz;
            float speed = length(windDir);
            windDir = speed > 1e-4 ? windDir / speed : float2(1.0, 0.0);
            float3 windTangent = float3(-windDir.y, 0.0, windDir.x);

            float phase = dot(positionWS.xz, windDir) * _WindScale + _Time.y * max(speed, 0.05);
            float slope = cos(phase) * _WindStrength;

            return normalize(normalWS + windTangent * (slope * 0.35));
        }

        half3 SnowLighting(InputData inputData, half3 albedo, half3 normalWS, half3 viewDirWS)
        {
            Light mainLight = GetMainLight(inputData.shadowCoord);
            half ndl = saturate(dot(normalWS, mainLight.direction));
            half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

            half3 color = mainLight.color * (ndl * shadow);

            // Blinn-Phong highlight scaled by smoothness, snow is very diffuse.
            half3 halfDir = normalize(mainLight.direction + viewDirWS);
            half specPower = exp2(_Smoothness * 10.0 + 1.0);
            half spec = pow(saturate(dot(normalWS, halfDir)), specPower) * _Smoothness * shadow;
            color += mainLight.color * (spec * 0.35);

            color += SampleSH(normalWS);
            return albedo * color * (1.0 - _Metallic);
        }

        half3 AdditionalSnowLights(InputData inputData, half3 albedo, half3 normalWS)
        {
        #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
            half3 result = half3(0.0, 0.0, 0.0);
            uint pixelLightCount = GetAdditionalLightsCount();
            LIGHT_LOOP_BEGIN(pixelLightCount)
                Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS);
                half atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                half ndl = saturate(dot(normalWS, addLight.direction));
                result += addLight.color * (ndl * atten);
            LIGHT_LOOP_END
            return albedo * result;
        #else
            return half3(0.0, 0.0, 0.0);
        #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SnowVert
            #pragma fragment SnowFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            Varyings SnowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                positionWS = DisplaceSnow(positionWS, normalWS);

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.shadowCoord = TransformWorldToShadowCoord(positionWS);
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 SnowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 albedoSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = albedoSample.rgb * _BaseColor.rgb;

                float3 normalWS = PerturbSnowNormal(normalize(input.normalWS), input.positionWS);
                float3 viewDirWS = normalize(input.viewDirWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogCoord;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                half3 color = SnowLighting(inputData, albedo, normalWS, viewDirWS);
                color += AdditionalSnowLights(inputData, albedo, normalWS);
                color = MixFog(color, input.fogCoord);

                return half4(color, 1.0);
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SnowShadowVert
            #pragma fragment SnowShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            // Set by URP (ShadowUtils.SetupShadowCasterConstantBuffer) before each shadow map.
            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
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

            ShadowVaryings SnowShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                positionWS = DisplaceSnow(positionWS, normalWS);

                output.positionCS = GetShadowPositionHClip(positionWS, normalWS);
                return output;
            }

            half4 SnowShadowFrag(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
