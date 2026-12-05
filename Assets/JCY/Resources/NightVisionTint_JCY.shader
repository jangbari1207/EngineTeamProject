// 눈 변형 파동으로 드러난 물체 / 적 본체를 '야간 투시경' 화면처럼 파란 흑백으로 바꾸는 셰이더 (EyeWaveRevealable 이 사용)
// - 원래 색은 버리고 밝기만 읽어서 _DarkColor(어두운 곳) ~ _LightColor(밝은 곳) 사이 색으로 칠한다
// - 빛(Light2D)을 받지 않아서 어두운 곳에서도 스스로 빛나 보인다
// - SpriteRenderer.color 의 rgb = 밝기(반짝임), a = 드러난 정도
Shader "JCY/NightVisionTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _DarkColor ("Dark Color", Color) = (0.02, 0.1, 0.3, 1)
        _LightColor ("Light Color", Color) = (0.7, 0.95, 1, 1)
        _Contrast ("Contrast", Float) = 1.25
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
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _DarkColor;
            fixed4 _LightColor;
            float _Contrast;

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
                fixed4 tex = tex2D(_MainTex, i.uv);
                float lum = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                lum = saturate((lum - 0.5) * _Contrast + 0.5);
                fixed3 rgb = lerp(_DarkColor.rgb, _LightColor.rgb, lum) * i.color.rgb;
                return fixed4(rgb, tex.a * i.color.a);
            }
            ENDCG
        }
    }
}
