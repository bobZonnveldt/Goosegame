/// <summary>
/// Unlit + Cel-Shaded Receive Shadows (URP)
///
/// Looks like URP's Unlit shader (texture * color, no lighting), but the main
/// directional light's shadows are drawn as a flat, toon-style shadow band
/// instead of realistic soft gradients.
///
/// TWEAKING THE LOOK:
/// - Shadow Color: tint of the shadowed areas (try a dark purple/blue).
/// - Shadow Threshold / Softness: where the shadow cuts off and how hard the edge is.
///   Softness 0.001 = razor-sharp cel edge, higher = smoother edge.
/// - Light Angle Influence: 0 = only cast shadows (pure Unlit + shadows),
///   1 = surfaces facing away from the light also get the shadow band.
///
/// NOTE: Has its own ShadowCaster and DepthOnly passes, so objects using this
/// shader cast shadows as well.
/// </summary>
Shader "Custom/Unlit Cel Shadows (URP)"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)

        [Header(Cel Shadow)]
        _ShadowColor("Shadow Color", Color) = (0.35, 0.3, 0.5, 1)
        _ShadowThreshold("Shadow Threshold", Range(0, 1)) = 0.5
        _ShadowSoftness("Shadow Softness", Range(0.001, 0.5)) = 0.02
        _LightAngleInfluence("Light Angle Influence", Range(0, 1)) = 0

        [Header(Artifact Fix)]
        _ReceiverNormalBias("Receiver Normal Bias", Range(0, 0.2)) = 0.03
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowColor;
                half _ShadowThreshold;
                half _ShadowSoftness;
                half _LightAngleInfluence;
                half _ReceiverNormalBias;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 screenPos : TEXCOORD3;
            #endif
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = vertexInput.positionCS;
                OUT.positionWS = vertexInput.positionWS;
                OUT.normalWS = normalInput.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                OUT.screenPos = ComputeScreenPos(vertexInput.positionCS);
            #endif
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                float3 normalWS = normalize(IN.normalWS);

                // Light direction comes from the main light (shadow coord not needed for it)
                Light mainLightDir = GetMainLight();

                // Push the lookup position along the normal to kill self-shadow acne
                float3 biasedPosWS = IN.positionWS + normalWS * _ReceiverNormalBias;

                // Per-PIXEL shadow coordinate (per-vertex breaks with cascades = the glitching)
            #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = IN.screenPos;
            #else
                float4 shadowCoord = TransformWorldToShadowCoord(biasedPosWS);
            #endif

                Light mainLight = GetMainLight(shadowCoord);

                // Cel step on the cast shadow (1 = lit, 0 = shadowed)
                half castShadow = smoothstep(_ShadowThreshold - _ShadowSoftness,
                                             _ShadowThreshold + _ShadowSoftness,
                                             mainLight.shadowAttenuation);

                // Optional cel step on light angle (dark side of objects)
                half ndl = dot(normalWS, mainLightDir.direction) * 0.5h + 0.5h;
                half angleShadow = smoothstep(_ShadowThreshold - _ShadowSoftness,
                                              _ShadowThreshold + _ShadowSoftness,
                                              ndl);
                angleShadow = lerp(1.0h, angleShadow, _LightAngleInfluence);

                half lit = min(castShadow, angleShadow);

                half3 color = lerp(albedo.rgb * _ShadowColor.rgb, albedo.rgb, lit);
                return half4(color, albedo.a);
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

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);

            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
            #endif

                OUT.positionCS = positionCS;
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half DepthFrag(Varyings IN) : SV_Target
            {
                return IN.positionCS.z;
            }
            ENDHLSL
        }
    }
}