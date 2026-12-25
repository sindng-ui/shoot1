Shader "HappyShoot/BattleBiomeAtmosphere"
{
    Properties
    {
        _PrimaryColor ("Primary Light Color", Color) = (0.98, 0.82, 0.45, 1)
        _SecondaryColor ("Secondary Tint Color", Color) = (0.28, 0.68, 0.48, 1)
        _EdgeColor ("Subtle Edge Framing Color", Color) = (0.04, 0.10, 0.08, 1)
        _ParallaxXY ("World Parallax XY", Vector) = (0, 0, 0, 0)
        _BiomeMode ("Biome Mode (0:Forest 1:Bastion 2:Volcano 3:Void)", Float) = 0
        _Intensity ("Overlay Intensity", Range(0, 0.35)) = 0.16
        _TimeScale ("Animation Speed", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "RenderPipeline"="UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _PrimaryColor;
                half4 _SecondaryColor;
                half4 _EdgeColor;
                float4 _ParallaxXY;
                float _BiomeMode;
                float _Intensity;
                float _TimeScale;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.13, 311.71));
                p += dot(p, p + 41.27);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _TimeScale;
                float2 uv = input.uv;
                float2 centered = (uv - 0.5) * float2(1.78, 1.0);
                float edgeDist = saturate(length(centered) * 1.15 - 0.42);
                float edgeMask = edgeDist * edgeDist;

                float2 wp = uv * float2(5.2, 3.0) + _ParallaxXY.xy * 0.045;
                half3 lightCol = _PrimaryColor.rgb;
                float lightMask = 0.0;

                if (_BiomeMode < 0.5)
                {
                    // Act 1: Twilight forest diagonal god-rays & dappled canopy glow
                    float rayCoord = (uv.x * 0.82 - uv.y * 0.56) * 7.5 + _ParallaxXY.x * 0.035 + sin(t * 0.35) * 0.25;
                    float rays = pow(saturate(sin(rayCoord) * 0.5 + 0.5), 3.0);
                    float dapple = ValueNoise(wp * 1.45 + float2(t * 0.08, -t * 0.05));
                    float topFade = saturate(uv.y * 1.15 + 0.12);
                    lightMask = (rays * 0.65 + dapple * 0.35) * topFade;
                    lightCol = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, rays);
                }
                else if (_BiomeMode < 1.5)
                {
                    // Act 2: Arcane citadel diagonal crystalline sheen + subtle geometric shimmer
                    float sheen = pow(saturate(sin((uv.x * 0.65 + uv.y * 0.75) * 6.0 - t * 0.55 + _ParallaxXY.x * 0.04) * 0.5 + 0.5), 4.0);
                    float pulse = ValueNoise(wp * 1.8 + float2(-t * 0.06, t * 0.06));
                    lightMask = sheen * 0.60 + pulse * 0.28;
                    lightCol = lerp(_PrimaryColor.rgb, _SecondaryColor.rgb, saturate(pulse * 0.65));
                }
                else if (_BiomeMode < 2.5)
                {
                    // Act 3: Volcanic rising thermal glow from bottom + warm ember mist
                    float rise = ValueNoise(wp * float2(1.8, 1.4) + float2(sin(t * 0.4) * 0.2, -t * 0.35));
                    float bottomHeat = pow(saturate(1.0 - uv.y * 1.12), 1.8);
                    float pulse = 0.80 + 0.20 * sin(t * 1.8 + rise * 4.0);
                    lightMask = (bottomHeat * 0.75 + rise * 0.30) * pulse;
                    lightCol = lerp(_PrimaryColor.rgb, _SecondaryColor.rgb, saturate(rise * bottomHeat * 1.3));
                }
                else
                {
                    // Act 4: Cosmic void violet-cyan aurora waves + deep edge framing
                    float n1 = ValueNoise(wp * 1.35 + float2(t * 0.10, -t * 0.08));
                    float n2 = ValueNoise(wp * 2.25 + float2(-t * 0.09, t * 0.11));
                    float band = saturate(1.0 - abs((uv.x * 0.52 - uv.y * 0.85) + (n1 - 0.5) * 0.45) * 2.6);
                    lightMask = band * band * 0.72 + n2 * 0.25;
                    lightCol = lerp(_PrimaryColor.rgb, _SecondaryColor.rgb, n2);
                }

                float clampedIntensity = clamp(_Intensity, 0.0, 0.35);
                half lightAlpha = (half)(saturate(lightMask) * clampedIntensity);
                half edgeAlpha = (half)(edgeMask * clampedIntensity * 0.90);

                half totalAlpha = saturate(lightAlpha + edgeAlpha);
                half3 outRgb = (lightCol * lightAlpha + _EdgeColor.rgb * edgeAlpha) / max(totalAlpha, 0.001h);

                return half4(outRgb, totalAlpha);
            }
            ENDHLSL
        }
    }
}
