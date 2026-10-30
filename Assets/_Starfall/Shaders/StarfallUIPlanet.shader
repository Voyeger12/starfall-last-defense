// Cinematic planet for UI images: a real rotating globe rendered from equirectangular maps.
// Surface + clouds rotate at different speeds, a moving terminator splits day and night,
// city lights glow only on the night side, oceans get a soft specular, the atmosphere scatters at the rim.
// _Burn blends to the scorched surface (story shot "the fall").
Shader "Starfall/UIPlanet"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (unused)", 2D) = "white" {}
        _Surface ("Surface (equirect)", 2D) = "black" {}
        _Surface2 ("Burnt surface (equirect)", 2D) = "black" {}
        _Clouds ("Clouds (equirect, A)", 2D) = "black" {}
        _Lights ("Night lights (equirect)", 2D) = "black" {}
        _Lights2 ("Fires (equirect)", 2D) = "black" {}
        _Rotation ("Surface rotation (turns)", Float) = 0
        _CloudRotation ("Cloud rotation (turns)", Float) = 0
        _LightDir ("Light direction (view space)", Vector) = (-0.6, 0.35, 0.7, 0)
        _Burn ("Burn", Range(0, 1)) = 0
        _Radius ("Globe radius in quad", Range(0.5, 1)) = 0.86
        _Tilt ("Axial tilt (rad)", Float) = 0.35
        _AtmoColor ("Atmosphere", Color) = (0.35, 0.65, 1, 1)
        _AtmoColor2 ("Atmosphere (burnt)", Color) = (1, 0.42, 0.2, 1)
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

            TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
            TEXTURE2D(_Surface2); SAMPLER(sampler_Surface2);
            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            TEXTURE2D(_Lights); SAMPLER(sampler_Lights);
            TEXTURE2D(_Lights2); SAMPLER(sampler_Lights2);

            CBUFFER_START(UnityPerMaterial)
                float _Rotation, _CloudRotation, _Burn, _Radius, _Tilt, _Exposure;
                float4 _LightDir;
                half4 _AtmoColor, _AtmoColor2;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float2 Equirect(float3 n, float turns)
            {
                // tilt the spin axis, then convert to longitude / latitude
                float c = cos(_Tilt), s = sin(_Tilt);
                float3 p = float3(n.x * c - n.y * s, n.x * s + n.y * c, n.z);
                float lon = atan2(p.x, p.z) / (2.0 * PI) + turns;
                float lat = asin(clamp(p.y, -1.0, 1.0)) / PI + 0.5;
                return float2(lon, lat);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 q = (i.uv * 2.0 - 1.0) / _Radius;
                float r2 = dot(q, q);
                float3 L = normalize(_LightDir.xyz);
                // the blue air burns away first, then the smoke-orange glow rises (no purple mix in between)
                half3 atmo = _AtmoColor.rgb * (1.0 - smoothstep(0.0, 0.55, _Burn)) + _AtmoColor2.rgb * smoothstep(0.45, 1.0, _Burn);
                float aa = fwidth(sqrt(r2)) * 1.5;

                // halo outside the globe: scattered light, strongest on the lit limb
                float r = sqrt(r2);
                float2 dir2 = r > 1e-4 ? q / r : float2(0, 0);
                float litSide = saturate(dot(dir2, normalize(L.xy + 1e-4)) * 0.6 + 0.5);
                float halo = saturate(1.0 - (r - 1.0) / 0.10);
                halo = halo * halo * litSide;

                if (r2 >= 1.0)
                {
                    return half4(atmo * 1.2, halo * 0.75 * i.color.a);
                }

                float3 n = float3(q.x, q.y, sqrt(1.0 - r2));
                float2 uvS = Equirect(n, _Rotation);
                float2 uvC = Equirect(n, _CloudRotation);
                half3 day = lerp(SAMPLE_TEXTURE2D(_Surface, sampler_Surface, uvS).rgb, SAMPLE_TEXTURE2D(_Surface2, sampler_Surface2, uvS).rgb, _Burn);
                half cloud = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, uvC).a * (1.0 - 0.55 * _Burn);
                half3 nightLights = lerp(SAMPLE_TEXTURE2D(_Lights, sampler_Lights, uvS).rgb, SAMPLE_TEXTURE2D(_Lights2, sampler_Lights2, uvS).rgb * 1.6, _Burn);

                float ndl = dot(n, L);
                float diffuse = saturate(ndl);
                float terminator = smoothstep(-0.08, 0.22, ndl);
                // ocean specular: the surface map stores "water" as a blue-dominant colour
                float water = saturate((day.b - max(day.r, day.g)) * 4.0) * (1.0 - _Burn);
                float3 h = normalize(L + float3(0, 0, 1));
                float spec = pow(saturate(dot(n, h)), 60.0) * water * 0.55;

                half3 cloudCol = lerp(half3(0.95, 0.97, 1.0), half3(0.32, 0.24, 0.22), _Burn);
                half3 col = lerp(day, cloudCol, cloud * 0.85);
                col *= 0.04 + 1.05 * diffuse;
                col += spec * terminator;
                // city lights / fires on the dark side, dimmed by clouds
                col += nightLights * (1.0 - terminator) * (1.0 - cloud * 0.7) * 1.3;
                // fires stay visible on the day side too
                col += SAMPLE_TEXTURE2D(_Lights2, sampler_Lights2, uvS).rgb * _Burn * terminator * 0.45;

                // atmosphere: limb scattering on the lit side, faint blue fringe
                float limb = pow(1.0 - n.z, 2.6);
                col += atmo * limb * (0.25 + 0.9 * saturate(ndl + 0.25));
                col *= _Exposure;

                float edge = saturate((1.0 - r) / aa);
                half4 globe = half4(col, edge);
                // blend globe over its own halo at the very edge
                return half4(lerp(atmo * 1.2, globe.rgb, edge), max(edge, halo * 0.75) * i.color.a);
            }
            ENDHLSL
        }
    }
}
