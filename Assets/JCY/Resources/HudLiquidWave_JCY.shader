// 눈 HUD 기력(피) 게이지용 '물결 모드' UI 셰이더. (기존 HudLiquidFill_JCY 는 그대로 두고 따로 만든 것)
// - 게이지 높이(수면)를 셰이더가 직접 자른다 : 위아래 출렁임(_Bob) + 기울기(_Tilt) + 수면 물결(_RippleAmp)
// - 수면 바로 아래 한 줄은 밝은 색(_SurfaceColor)으로 칠해 물 표면처럼 보이게 한다
// - 안쪽의 진한 색 / 밝은 색 일렁임 무늬는 HudLiquidFill_JCY 와 같은 방식 (_Intensity, _Phase)
// 값은 모두 스크립트(OrganHudPanel_JCY)가 매 프레임 넣어준다. 단위는 스프라이트 픽셀(줄).
Shader "JCY/HudLiquidWave"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        // 안쪽 일렁임 무늬 (HudLiquidFill_JCY 와 같음)
        _Intensity ("Intensity", Range(0, 1)) = 0
        _Phase ("Phase", Float) = 0
        _TexSize ("Texture Size (px)", Vector) = (64, 64, 0, 0)
        _DarkColor ("Dark Color (a = strength)", Color) = (0.32, 0.02, 0.07, 0.85)
        _LightColor ("Light Color (a = strength)", Color) = (1, 0.55, 0.55, 0.5)
        _WaveScale ("Wave Scale", Float) = 1
        _Levels ("Shade Levels", Float) = 2

        // 수면
        _SpriteUV ("Sprite UV Rect (xMin, yMin, xMax, yMax)", Vector) = (0, 0, 1, 1)
        _SpriteSize ("Sprite Size (px)", Vector) = (16, 16, 0, 0)
        _FillLevel ("Fill Level (rows)", Float) = 16
        _MinRows ("Min Rows (남은 기력이 있으면 최소 이만큼)", Float) = 1
        _Bob ("Bob (rows)", Float) = 0
        _Tilt ("Tilt (rows at edge)", Float) = 0
        _RippleAmp ("Ripple Amplitude (rows)", Float) = 0
        _RippleCount ("Ripple Count (across width)", Float) = 1.5
        _RipplePhase ("Ripple Phase", Float) = 0
        _Snap ("Snap To Pixels", Float) = 1
        _SurfaceColor ("Surface Line Color (a = strength)", Color) = (1, 0.6, 0.6, 0.6)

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
            #pragma target 3.0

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

            float4 _SpriteUV;
            float4 _SpriteSize;
            float _FillLevel;
            float _MinRows;
            float _Bob;
            float _Tilt;
            float _RippleAmp;
            float _RippleCount;
            float _RipplePhase;
            float _Snap;
            fixed4 _SurfaceColor;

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

                // ---- 수면 : 스프라이트 안 좌표(픽셀)로 바꿔서 기둥(세로 줄)마다 수면 높이를 구한다 ----
                float2 size = max(_SpriteSize.xy, 1.0);
                float2 local = (IN.texcoord - _SpriteUV.xy) / max(_SpriteUV.zw - _SpriteUV.xy, 1e-5);
                float2 pos = local * size;                       // 0 ~ size (아래 왼쪽 원점)
                float2 px = clamp(floor(pos), 0.0, size - 1.0);  // 픽셀 칸

                float snap = step(0.5, _Snap);
                float x = lerp(pos.x, px.x + 0.5, snap);         // 도트 모드면 칸 가운데 기준
                float u = x / size.x;                            // 0 ~ 1

                float k = 6.2831853 * _RippleCount;
                float ripple = 0.65 * sin(u * k - _RipplePhase)
                             + 0.35 * sin(u * k * 1.9 + _RipplePhase * 1.37 + 2.1);

                float surface = _FillLevel + _Bob + _Tilt * (u * 2.0 - 1.0) + _RippleAmp * ripple;
                surface = lerp(surface, floor(surface + 0.5), snap);
                surface = max(surface, _MinRows);

                float y = lerp(pos.y, px.y + 0.5, snap);         // 도트 모드면 칸 가운데 기준
                float depth = surface - y;                       // 수면에서 얼마나 아래인지 (줄)
                float inside = step(0.0, depth);
                float surfaceLine = inside * step(depth, 1.0);   // 수면 바로 아래 한 줄

                // ---- 안쪽 일렁임 무늬 (HudLiquidFill_JCY 와 같은 계산) ----
                float2 p = floor(IN.texcoord * _TexSize.xy) * _WaveScale;
                float t = _Phase;
                float w = sin(p.x * 0.45 + p.y * 0.25 + t * 2.0)
                        + sin(-p.x * 0.30 + p.y * 0.55 - t * 1.3 + 1.7)
                        + 0.6 * sin((p.x + p.y) * 0.2 + t * 0.7 + 4.1);
                w /= 2.6;

                float bias = (_Intensity - 0.5) * 0.4;
                float levels = max(1.0, _Levels);
                float dark = saturate((w + bias - 0.2) / 0.7);
                dark = floor(dark * levels + 0.5) / levels;
                float light = step(0.6 - bias * 0.5, -w);

                color.rgb = lerp(color.rgb, _DarkColor.rgb, dark * _DarkColor.a * _Intensity);
                color.rgb = lerp(color.rgb, _LightColor.rgb, light * _LightColor.a * _Intensity);

                // 수면 밝은 줄
                color.rgb = lerp(color.rgb, _SurfaceColor.rgb, surfaceLine * _SurfaceColor.a);

                // 수면 위는 보이지 않게
                color.a *= inside;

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
