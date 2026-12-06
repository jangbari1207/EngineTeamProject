// 눈 변형으로 아직 드러나지 않은 물체에 씌우는 '희미한 파란 테두리 일렁임' 셰이더 (EyeWaveRevealable 이 사용)
// - 스프라이트 모양(알파)의 가장자리만 골라 선으로 그린다 (안쪽 + 바깥쪽 한 줄)
// - 읽는 위치를 물결처럼 흔들어 테두리가 일렁이고, 밝기가 테두리를 따라 흘러간다
// - 더하기 섞기(Additive)라서 어두운 곳에서도 은은하게 빛나 보인다
// - 색과 진하기는 SpriteRenderer.color 로 준다
Shader "JCY/NightVisionOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Thickness ("Thickness (texels)", Float) = 1.5
        _WaveAmp ("Wave Amount (texels)", Float) = 1
        _WaveFreq ("Wave Frequency", Float) = 25
        _WaveSpeed ("Wave Speed", Float) = 3
        _Seed ("Seed", Float) = 0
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
            float _Thickness;
            float _WaveAmp;
            float _WaveFreq;
            float _WaveSpeed;
            float _Seed;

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

            // 그림 바깥은 투명으로 본다 (그림이 가장자리까지 꽉 차 있어도 테두리가 생기도록)
            float SampleAlpha(float2 uv)
            {
                if (uv.x < 0 || uv.y < 0 || uv.x > 1 || uv.y > 1)
                    return 0;
                return tex2D(_MainTex, uv).a;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed + _Seed;
                float2 texel = _MainTex_TexelSize.xy;

                // 일렁임: 위치마다 다르게 흔들리는 물결로 읽는 위치를 살짝 비튼다
                float2 wobble = float2(sin(i.uv.y * _WaveFreq + t),
                                       cos(i.uv.x * _WaveFreq * 1.3 + t * 0.8)) * _WaveAmp * texel;
                float2 uv = i.uv + wobble;

                float center = SampleAlpha(uv);
                float maxA = 0;
                float minA = 1;

                [unroll]
                for (int k = 0; k < 8; k++)
                {
                    float angle = k * 0.785398;   // 45도씩
                    float2 dir = float2(cos(angle), sin(angle));
                    float a = SampleAlpha(uv + dir * texel * _Thickness);
                    maxA = max(maxA, a);
                    minA = min(minA, a);
                }

                // 바깥 줄(그림 밖인데 옆에 그림이 있음) + 안쪽 줄(그림인데 옆이 비어 있음)
                float edge = saturate(maxA * (1 - center) + center * (1 - minA));

                // 테두리를 따라 밝기가 흘러가듯 바뀐다
                float shimmer = 0.55 + 0.45 * sin((i.uv.x + i.uv.y) * _WaveFreq * 2 - t * 2);

                return fixed4(i.color.rgb, edge * shimmer * i.color.a);
            }
            ENDCG
        }
    }
}
