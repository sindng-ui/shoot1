Shader "HappyShoot/ScreenShockwaveDistortion"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "ShockwaveDistortionPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            int _ActiveWaveCount;
            float4 _WaveData[4];   // xy = viewport center UV, z = radius, w = distortion strength
            float4 _WaveStyle[4];  // x = ring width, y = aspect (w/h), z = crest highlight, w = unused

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 totalOffset = float2(0.0, 0.0);
                float totalCrest = 0.0;

                int count = min(_ActiveWaveCount, 4);
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    if (i >= count) break;

                    float2 center = _WaveData[i].xy;
                    float radius = _WaveData[i].z;
                    float strength = _WaveData[i].w;

                    float width = max(0.005, _WaveStyle[i].x);
                    float aspect = max(0.1, _WaveStyle[i].y);
                    float highlight = _WaveStyle[i].z;

                    float2 diff = uv - center;
                    float2 aspectDiff = float2(diff.x * aspect, diff.y);
                    float dist = length(aspectDiff);

                    float inner = smoothstep(radius - width, radius, dist);
                    float outer = 1.0 - smoothstep(radius, radius + width, dist);
                    float ring = inner * outer;

                    float2 dir = aspectDiff / max(dist, 0.0001);
                    dir.x /= aspect;

                    // Sample inward along the wave ring so pixels visually bulge outward (Zero-Blur 1-tap UV offset)
                    totalOffset -= dir * (ring * strength);
                    totalCrest += ring * highlight;
                }

                float2 sampleUV = saturate(uv + totalOffset);
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sampleUV);
                col.rgb = saturate(col.rgb + (half)(totalCrest * 0.14));
                return col;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
