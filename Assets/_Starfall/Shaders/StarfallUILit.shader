// Normal-mapped lighting for cinematic UI sprites (asteroid, rocks, ships).
// The light direction is given in screen space; _Angle (the image's own rotation) turns it into
// the sprite's local space, so a rotating asteroid really shows its terminator sweep across the craters.
// Optional emission (city lights, engine and alien glow) is added unlit.
Shader "Starfall/UILit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Albedo (sprite)", 2D) = "white" {}
        _NormalMap ("Normal map (linear, RGB = xyz*0.5+0.5)", 2D) = "bump" {}
        _Emission ("Emission", 2D) = "black" {}
        _LightDir ("Key light (screen space)", Vector) = (-0.6, 0.45, 0.55, 0)
        _LightColor ("Key light colour", Color) = (1, 0.96, 0.9, 1)
        _RimDir ("Rim light (screen space)", Vector) = (0.7, -0.2, -0.3, 0)
        _RimColor ("Rim light colour", Color) = (0.35, 0.5, 0.8, 1)
        _Ambient ("Ambient", Color) = (0.05, 0.055, 0.075, 1)
        _Angle ("Image rotation (rad)", Float) = 0
        _EmissionStrength ("Emission strength", Float) = 1
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "False" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_Emission); SAMPLER(sampler_Emission);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _LightDir, _RimDir;
                half4 _LightColor, _RimColor, _Ambient;
                float _Angle, _EmissionStrength, _Exposure;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float3 ToLocal(float3 d)
            {
                float c = cos(-_Angle), s = sin(-_Angle);
                return normalize(float3(d.x * c - d.y * s, d.x * s + d.y * c, d.z));
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float3 n = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv).xyz * 2.0 - 1.0;
                n = normalize(n);
                float3 L = ToLocal(_LightDir.xyz);
                float3 R = ToLocal(_RimDir.xyz);
                float key = saturate(dot(n, L));
                // wrap the key light a little so the shadow side keeps some form
                float wrapKey = saturate((dot(n, L) + 0.12) / 1.12);
                float rim = pow(saturate(dot(n, R)), 2.0);
                half3 col = albedo.rgb * (_Ambient.rgb + _LightColor.rgb * lerp(key, wrapKey, 0.35) * 1.15 + _RimColor.rgb * rim);
                col += SAMPLE_TEXTURE2D(_Emission, sampler_Emission, i.uv).rgb * _EmissionStrength;
                col *= _Exposure * i.color.rgb;
                return half4(col, albedo.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
