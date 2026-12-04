// 눈 HUD 기력(피) 게이지용 UI 셰이더.
// 게이지 높이는 그대로 두고, 진한 색 / 밝은 색 물결 무늬가 픽셀 단위로 천천히 흘러가며 액체가 일렁이는 느낌을 낸다.
// _Intensity(0~1)가 클수록 무늬가 넓고 진해지며, 흐르는 속도(_Phase 증가량)는 스크립트(OrganHudPanel_JCY)가 정한다.
Shader "JCY/HudLiquidFill"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Intensity ("Intensity", Range(0, 1)) = 0.35
        _Phase ("Phase", Float) = 0
        _TexSize ("Texture Size (px)", Vector) = (64, 64, 0, 0)
        _DarkColor ("Dark Color (a = strength)", Color) = (0.32, 0.02, 0.07, 0.85)
        _LightColor ("Light Color (a = strength)", Color) = (1, 0.55, 0.55, 0.5)
        _WaveScale ("Wave Scale", Float) = 1
        _Levels ("Shade Levels", Float) = 2

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            float _Intensity;
            float _Phase;
            float4 _TexSize;
            fixed4 _DarkColor;
            fixed4 _LightColor;
            float _WaveScale;
            float _Levels;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // 스프라이트 픽셀 단위로 끊어서 계산 (도트 느낌 유지)
                float2 p = floor(IN.texcoord * _TexSize.xy) * _WaveScale;
                float t = _Phase;

                // 서로 다른 방향 / 속도의 물결 세 개를 겹쳐서 액체처럼 불규칙하게 (-1 ~ 1)
                float w = sin(p.x * 0.45 + p.y * 0.25 + t * 2.0)
                        + sin(-p.x * 0.30 + p.y * 0.55 - t * 1.3 + 1.7)
                        + 0.6 * sin((p.x + p.y) * 0.2 + t * 0.7 + 4.1);
                w /= 2.6;

                // 세기가 클수록 진한 부분이 넓어진다
                float bias = (_Intensity - 0.5) * 0.4;
                float levels = max(1.0, _Levels);
                float dark = saturate((w + bias - 0.2) / 0.7);
                dark = floor(dark * levels + 0.5) / levels;
                float light = step(0.6 - bias * 0.5, -w);

                color.rgb = lerp(color.rgb, _DarkColor.rgb, dark * _DarkColor.a * _Intensity);
                color.rgb = lerp(color.rgb, _LightColor.rgb, light * _LightColor.a * _Intensity);

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
