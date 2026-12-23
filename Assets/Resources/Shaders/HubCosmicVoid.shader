Shader "HappyShoot/HubCosmicVoid"
{
    Properties
    {
        _DeepColor ("Deep Space Color", Color) = (0.030, 0.026, 0.082, 1)
        _NebulaA ("Nebula Violet", Color) = (0.34, 0.13, 0.54, 1)
        _NebulaB ("Nebula Cyan", Color) = (0.07, 0.28, 0.48, 1)
        _NebulaC ("Nebula Magenta", Color) = (0.44, 0.10, 0.36, 1)
        _StarTint ("Star Crisp Tint", Color) = (0.98, 0.98, 1.0, 1)
        _CamParallax ("Camera Parallax XY", Vector) = (0, 0, 0, 0)
        _TimeScale ("Animation Speed", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Background"
            "IgnoreProjector"="True"
            "RenderType"="Opaque"
            "PreviewType"="Plane"
            "RenderPipeline"="UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off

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
                half4 _DeepColor;
                half4 _NebulaA;
                half4 _NebulaB;
                half4 _NebulaC;
                half4 _StarTint;
                float4 _CamParallax;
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

            float Fbm3(float2 p)
            {
                float v = 0.0;
                float amp = 0.52;
                v += ValueNoise(p) * amp; p = p * 2.04 + float2(7.3, 4.1); amp *= 0.5;
                v += ValueNoise(p) * amp; p = p * 2.06 + float2(13.1, 8.7); amp *= 0.5;
                v += ValueNoise(p) * amp;
                return v;
            }

            // Razor-sharp pinpoint starfield (no blurry cotton balls!)
            half3 PinpointStarLayer(float2 uv, float scale, float parallax, float t, float threshold, float starRadius, float allowCross)
            {
                float2 p = uv * scale + _CamParallax.xy * parallax;
                float2 cell = floor(p);
                float2 f = frac(p) - 0.5;
                float rnd = Hash21(cell);
                if (rnd < threshold) return half3(0.0h, 0.0h, 0.0h);

                float2 offset = float2(Hash21(cell + 19.7) - 0.5, Hash21(cell + 73.1) - 0.5) * 0.72;
                float2 d = f - offset;
                float dist = length(d);

                float twinkle = 0.65 + 0.35 * sin(t * (1.6 + rnd * 2.8) + rnd * 62.8);
                float core = smoothstep(starRadius, starRadius * 0.22, dist) * twinkle;

                float crossRay = 0.0;
                if (allowCross > 0.5 && rnd > 0.992)
                {
                    float hx = smoothstep(0.022, 0.0, abs(d.y)) * smoothstep(0.24, 0.0, abs(d.x));
                    float vy = smoothstep(0.022, 0.0, abs(d.x)) * smoothstep(0.24, 0.0, abs(d.y));
                    crossRay = max(hx, vy) * twinkle * 0.85;
                }

                float hue = frac(rnd * 23.17);
                half3 tint = hue < 0.35
                    ? half3(0.76h, 0.92h, 1.0h)
                    : (hue < 0.72 ? half3(1.0h, 0.95h, 0.82h) : half3(0.90h, 0.74h, 1.0h));
                return tint * (half)(core + crossRay);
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
                float2 uv = (input.uv - 0.5) * float2(1.78, 1.0);

                // Layered deep-space nebulae matching Concept C violet-cyan sky
                float2 nebUvA = uv * 2.1 + _CamParallax.xy * 0.020 + float2(t * 0.008, -t * 0.005);
                float2 nebUvB = uv * 3.1 + _CamParallax.xy * 0.034 + float2(-t * 0.007, t * 0.006);
                float nA = Fbm3(nebUvA);
                float nB = Fbm3(nebUvB);
                float nDetail = ValueNoise(uv * 9.5 + _CamParallax.xy * 0.045);

                // Diagonal Milky Way stardust band
                float diag = abs((uv.x * 0.54 - uv.y * 0.84) + (nA - 0.5) * 0.42);
                float band = saturate(1.0 - diag * 2.15);
                band = band * band;

                half3 col = _DeepColor.rgb;
                col += _NebulaA.rgb * (half)(smoothstep(0.30, 0.84, nA) * (0.48 + band * 0.72));
                col += _NebulaB.rgb * (half)(smoothstep(0.36, 0.88, nB) * (0.42 + band * 0.58));
                col += _NebulaC.rgb * (half)(smoothstep(0.50, 0.90, nA * nB * 1.45) * 0.52);
                col += half3(0.14h, 0.16h, 0.28h) * (half)(band * smoothstep(0.45, 0.85, nDetail) * 0.45);

                // 3 sharp parallax pinpoint star layers (distant dust, mid stars, rare crisp hero stars)
                col += PinpointStarLayer(uv, 62.0, 0.025, t, 0.84, 0.068, 0.0) * 0.55h;
                col += PinpointStarLayer(uv, 36.0, 0.055, t, 0.90, 0.060, 0.0) * 0.85h;
                col += PinpointStarLayer(uv, 19.0, 0.095, t, 0.95, 0.052, 1.0) * _StarTint.rgb;

                return half4(saturate(col), 1.0h);
            }
            ENDHLSL
        }
    }
}
