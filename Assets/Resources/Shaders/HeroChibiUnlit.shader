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
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _FlashColor;
            float _FlashAmount;
            fixed4 _RimColor;
            float _RimIntensity;
            fixed4 _GlintColor;
            float _GlintPhase;
            float _GlintStrength;
            float4 _ShearXY;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // Subtle clamped velocity directional shear (Zero-Blur vertex stretch)
                float4 pos = IN.vertex;
                pos.x += pos.y * _ShearXY.x;
                pos.y += pos.x * _ShearXY.y;

                OUT.vertex = UnityObjectToClipPos(pos);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;

                // 1) Crisp 1px Zero-Blur dynamic rim highlight on opaque silhouette edges
                if (_RimIntensity > 0.001 && c.a > 0.12)
                {
                    float aL = tex2D(_MainTex, IN.texcoord + float2(-_MainTex_TexelSize.x, 0)).a;
                    float aR = tex2D(_MainTex, IN.texcoord + float2( _MainTex_TexelSize.x, 0)).a;
                    float aU = tex2D(_MainTex, IN.texcoord + float2(0,  _MainTex_TexelSize.y)).a;
                    float aD = tex2D(_MainTex, IN.texcoord + float2(0, -_MainTex_TexelSize.y)).a;
                    float minNeighbor = min(min(aL, aR), min(aU, aD));
                    float edgeMask = step(minNeighbor, 0.15);
                    c.rgb = lerp(c.rgb, _RimColor.rgb, saturate(edgeMask * _RimIntensity * 0.85));
                }

                // 2) Crisp diagonal metallic/gem glint sweep across weapons & armor
                if (_GlintStrength > 0.001 && c.a > 0.12)
                {
                    float diag = IN.texcoord.x + IN.texcoord.y;
                    float band = 1.0 - saturate(abs(diag - _GlintPhase) * 7.5);
                    float crispGlint = step(0.35, band) * band;
                    c.rgb = saturate(c.rgb + (_GlintColor.rgb * crispGlint * _GlintStrength * 0.72));
                }

                // 3) 100% compatible LDR hit-flash override (HitFlashMaterialHelper)
                c.rgb = lerp(c.rgb, _FlashColor.rgb, saturate(_FlashAmount));
                return c;
            }
            ENDCG
        }
    }
}
