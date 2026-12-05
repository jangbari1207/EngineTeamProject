// 눈 변형 파동으로 드러난 물체 / 적에 씌우는 '형광 번짐' 셰이더 (EyeWaveRevealable 이 사용)
// - 스프라이트 모양(알파)을 여러 방향으로 흩뿌려 읽어 흐릿하게 번진 빛을 만든다
// - 더하기 섞기(Additive)라서 어두운 곳에서도 형광등처럼 빛나 보인다
// - 색과 진하기는 SpriteRenderer.color 로 준다 (스크립트가 반짝임에 맞춰 바꿈)
Shader "JCY/NightVisionGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _BlurSize ("Blur Size (texels)", Float) = 3
        _Intensity ("Intensity", Float) = 1.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _BlurSize;
            float _Intensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 blurStep = _MainTex_TexelSize.xy * _BlurSize;
                float alpha = tex2D(_MainTex, i.uv).a * 0.2;

                // 안쪽 고리 8방향 + 바깥 고리 8방향을 섞어 부드럽게 번지게
                [unroll]
                for (int k = 0; k < 8; k++)
                {
                    float angle = k * 0.785398;   // 45도씩
                    float2 dir = float2(cos(angle), sin(angle));
                    alpha += tex2D(_MainTex, i.uv + dir * blurStep).a * 0.06;
                    alpha += tex2D(_MainTex, i.uv + dir * blurStep * 2.2).a * 0.04;
                }

                return fixed4(i.color.rgb * _Intensity, saturate(alpha) * i.color.a);
            }
            ENDCG
        }
    }
}
