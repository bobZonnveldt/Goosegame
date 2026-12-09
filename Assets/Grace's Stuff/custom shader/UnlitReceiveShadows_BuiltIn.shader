/// <summary>
/// Unlit + Receive Shadows (Built-in Render Pipeline)
///
/// Looks like the Unlit/Texture shader (texture * color, no lighting), but
/// darkens where the main directional light's shadows fall on the surface.
///
/// SETUP:
/// 1. Create a material using Custom/Unlit Receive Shadows (Built-in).
/// 2. The Directional Light needs Shadow Type = Soft/Hard Shadows.
/// 3. Project Settings > Quality > Shadows must not be "Disable Shadows".
///
/// NOTE: Fallback "VertexLit" supplies the ShadowCaster pass, so objects using
/// this shader cast shadows too.
/// </summary>
Shader "Custom/Unlit Receive Shadows (Built-in)"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Color("Color", Color) = (1, 1, 1, 1)
        _ShadowStrength("Shadow Strength", Range(0, 1)) = 1
        _ShadowColor("Shadow Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase

            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed _ShadowStrength;
            fixed4 _ShadowColor;

            struct v2f
            {
                float4 pos : SV_POSITION; // must be named "pos" for the shadow macros
                float2 uv : TEXCOORD0;
                SHADOW_COORDS(1)
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                TRANSFER_SHADOW(o)
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 albedo = tex2D(_MainTex, i.uv) * _Color;

                // 1 = fully lit, 0 = fully in shadow
                fixed shadow = lerp(1.0, SHADOW_ATTENUATION(i), _ShadowStrength);

                fixed3 color = lerp(albedo.rgb * _ShadowColor.rgb, albedo.rgb, shadow);
                return fixed4(color, albedo.a);
            }
            ENDCG
        }
    }

    Fallback "VertexLit"
}
