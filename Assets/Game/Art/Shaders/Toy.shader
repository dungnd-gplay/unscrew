// One cheap lit shader for parts, screws, boxes and glass.
// Vertex color: rgb multiplies the base color, (1 - a) blends toward white (used for the symbols on screw heads).
Shader "Unscrew/Toy"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = 0.35
        _FlashColor ("Flash Color", Color) = (1,0.1,0.1,1)
        _Flash ("Flash", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _FlashColor;
            half _Gloss;
            half _Flash;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));

                half3 albedo = lerp(half3(1, 1, 1), _BaseColor.rgb, i.color.a) * i.color.rgb;
                half ndl = saturate(dot(n, light.direction)) * light.shadowAttenuation;
                half sky = n.y * 0.5 + 0.5;
                half3 ambient = lerp(half3(0.34, 0.33, 0.40), half3(0.56, 0.60, 0.66), sky);
                half3 color = albedo * (ambient + light.color * ndl * 0.72);

                half3 h = normalize(light.direction + view);
                half spec = pow(saturate(dot(n, h)), lerp(12, 90, _Gloss)) * _Gloss * light.shadowAttenuation;
                half rim = pow(1 - saturate(dot(n, view)), 3);
                color += spec * 0.7 + rim * 0.10;
                color = lerp(color, _FlashColor.rgb, _Flash * saturate(0.45 + rim));

                half alpha = saturate(_BaseColor.a + (rim * 0.5 + spec * 0.6 + _Flash * 0.4) * step(_BaseColor.a, 0.99));
                return half4(color, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 vert(Attributes v) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
