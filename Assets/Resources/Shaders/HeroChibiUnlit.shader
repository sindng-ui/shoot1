Shader "HappyShoot/HeroChibiUnlit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0, 1)) = 0
        _RimColor ("Rim Color", Color) = (1, 0.92, 0.55, 1)
        _RimIntensity ("Rim Intensity", Range(0, 1.25)) = 0
        _GlintColor ("Glint Color", Color) = (1, 1, 1, 1)
        _GlintPhase ("Glint Phase", Float) = -2
        _GlintStrength ("Glint Strength", Range(0, 1.25)) = 0
        _ShearXY ("Velocity Shear XY", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color       : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color       : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _FlashColor;
                half _FlashAmount;
                half4 _RimColor;
                half _RimIntensity;
                half4 _GlintColor;
                float _GlintPhase;
                half _GlintStrength;
                float4 _ShearXY;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // Subtle clamped velocity directional shear (Zero-Blur vertex stretch)
                float3 posOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                posOS.x += posOS.y * _ShearXY.x;
                posOS.y += posOS.x * _ShearXY.y;

                output.positionCS = TransformObjectToHClip(posOS);
                output.uv = input.uv;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;

                // 1) Crisp 1px Zero-Blur dynamic rim highlight on opaque silhouette edges (mip0-locked)
                UNITY_BRANCH
                if (_RimIntensity > 0.001h && c.a > 0.12h)
                {
                    float texW = 1.0;
                    float texH = 1.0;
                    _MainTex.GetDimensions(texW, texH);
                    float2 texel = rcp(max(float2(texW, texH), float2(1.0, 1.0)));

                    half aL = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + float2(-texel.x, 0.0), 0.0).a;
                    half aR = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + float2( texel.x, 0.0), 0.0).a;
                    half aU = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + float2(0.0,  texel.y), 0.0).a;
                    half aD = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + float2(0.0, -texel.y), 0.0).a;
                    half minNeighbor = min(min(aL, aR), min(aU, aD));
                    half edgeMask = step(minNeighbor, 0.15h);
                    c.rgb = lerp(c.rgb, _RimColor.rgb, saturate(edgeMask * _RimIntensity * 0.85h));
                }

                // 2) Crisp diagonal metallic/gem glint sweep across weapons & armor
                UNITY_BRANCH
                if (_GlintStrength > 0.001h && c.a > 0.12h)
                {
                    float diag = input.uv.x + input.uv.y;
                    half band = (half)(1.0 - saturate(abs(diag - _GlintPhase) * 7.5));
                    half crispGlint = step(0.35h, band) * band;
                    c.rgb = saturate(c.rgb + (_GlintColor.rgb * crispGlint * _GlintStrength * 0.72h));
                }

                // 3) 100% compatible LDR hit-flash override (HitFlashMaterialHelper)
                c.rgb = lerp(c.rgb, _FlashColor.rgb, saturate(_FlashAmount));
                return c;
            }
            ENDHLSL
        }
    }
}
