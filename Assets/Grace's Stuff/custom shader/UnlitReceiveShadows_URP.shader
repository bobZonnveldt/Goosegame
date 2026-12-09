/// <summary>
/// Unlit + Receive Shadows (URP)
///
/// Looks like URP's Unlit shader (texture * color, no lighting), but darkens
/// where the main directional light's shadows fall on the surface.
///
/// SETUP:
/// 1. Create a material using Custom/Unlit Receive Shadows (URP).
/// 2. In your URP Asset: Lighting > Main Light > Cast Shadows must be enabled.
/// 3. The Directional Light needs Shadow Type = Soft/Hard Shadows.
/// 4. The material's renderer needs Receive Shadows enabled (default).
///
/// NOTE: This pass also includes ShadowCaster + DepthOnly, so objects using
/// this shader cast shadows too.
/// </summary>
Shader "Custom/Unlit Receive Shadows (URP)"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _ShadowStrength("Shadow Strength", Range(0, 1)) = 1
        _ShadowColor("Shadow Color", Color) = (0, 0, 0, 1)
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
                half _ShadowStrength;
                half4 _ShadowColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 shadowCoord : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = vertexInput.positionCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.shadowCoord = GetShadowCoord(vertexInput);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                // 1 = fully lit, 0 = fully in shadow
                Light mainLight = GetMainLight(IN.shadowCoord);
                half shadow = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);

                half3 color = lerp(albedo.rgb * _ShadowColor.rgb, albedo.rgb, shadow);
                return half4(color, albedo.a);
            }
            ENDHLSL
        }

        // Lets objects with this shader cast shadows and write depth
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
