// 눈 HUD 기력(피) 게이지용 '물결 모드' UI 셰이더. (기존 HudLiquidFill_JCY 는 그대로 두고 따로 만든 것)
// - 수면 높이는 세로 기둥(픽셀 칸)마다 스크립트가 계산해서 _Heights 배열로 넣어준다 (HudWaterSim_JCY)
//   수면 = _FillLevel + _Bob + _Heights[기둥]. 그 위는 보이지 않게 자른다
// - 수면 바로 아래 한 줄은 밝은 색(_SurfaceColor)으로 칠해 물 표면처럼 보이게 한다
// - 튄 물방울(_Drops)은 게이지 모양(스프라이트 알파) 안에서만 보인다 → 통 밖으로 넘치지 않음
// - 안쪽의 진한 색 / 밝은 색 일렁임 무늬는 HudLiquidFill_JCY 와 같은 방식 (_Intensity, _Phase)
// 단위는 스프라이트 픽셀(줄 / 칸).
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
        _MinRows ("Min Rows", Float) = 1
        _Bob ("Bob (rows)", Float) = 0
        _ColumnCount ("Column Count", Float) = 16
        _Snap ("Snap To Pixels", Float) = 1
        _SurfaceColor ("Surface Line Color (a = strength)", Color) = (1, 0.6, 0.6, 0.6)
        _DropColor ("Droplet Color (a = strength)", Color) = (1, 0.5, 0.5, 0.5)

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

            #define MAX_COLUMNS 64   // OrganHudPanel_JCY.MaxWaveColumns 와 같아야 함
            #define MAX_DROPS 8      // HudWaterSim_JCY.MaxDrops 와 같아야 함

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
            float _ColumnCount;
            float _Snap;
            fixed4 _SurfaceColor;
            fixed4 _DropColor;

            float _Heights[MAX_COLUMNS];   // 기둥별 수면 높이 (줄)
            float4 _Drops[MAX_DROPS];      // 물방울 (x 칸, y 줄, z = 1 이면 보임)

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

            float ColumnHeight(float i)
            {
                return _Heights[(int)clamp(i, 0.0, _ColumnCount - 1.0)];
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // ---- 스프라이트 안 좌표(픽셀, 아래 왼쪽 원점) ----
                float2 size = max(_SpriteSize.xy, 1.0);
                float2 local = (IN.texcoord - _SpriteUV.xy) / max(_SpriteUV.zw - _SpriteUV.xy, 1e-5);
                float2 pos = local * size;
                float2 px = clamp(floor(pos), 0.0, size - 1.0);
                float snap = step(0.5, _Snap);

                // ---- 이 세로 줄의 수면 높이 ----
                float n = max(_ColumnCount, 1.0);
                float cx = lerp(pos.x, px.x + 0.5, snap) / size.x * n;   // 기둥 좌표
                float hSnap = ColumnHeight(floor(cx));
                float f = cx - 0.5;                                        // 도트가 아니면 이웃 기둥 사이를 부드럽게
                float i0 = floor(f);
                float hSmooth = lerp(ColumnHeight(i0), ColumnHeight(i0 + 1.0), saturate(f - i0));
                float h = lerp(hSmooth, hSnap, snap);

                float surface = _FillLevel + _Bob + h;
                surface = lerp(surface, floor(surface + 0.5), snap);
                surface = max(surface, _MinRows);

                float y = lerp(pos.y, px.y + 0.5, snap);
                float depth = surface - y;                       // 수면에서 얼마나 아래인지 (줄)
                float inside = step(0.0, depth);
                float surfaceLine = inside * step(depth, 1.0);   // 수면 바로 아래 한 줄

                // ---- 튄 물방울 (1픽셀) ----
                float drop = 0.0;
                [unroll]
                for (int d = 0; d < MAX_DROPS; d++)
                {
                    float4 dp = _Drops[d];
                    float2 diff = abs(px - floor(dp.xy));
                    float hitSnap = step(diff.x, 0.5) * step(diff.y, 0.5);
                    float hitSmooth = step(length(pos - dp.xy), 0.6);
                    drop = max(drop, lerp(hitSmooth, hitSnap, snap) * step(0.5, dp.z));
                }
                drop *= 1.0 - inside;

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

                color.rgb = lerp(color.rgb, _DarkColor.rgb, dark * _DarkColor.a * _Intensity * inside);
                color.rgb = lerp(color.rgb, _LightColor.rgb, light * _LightColor.a * _Intensity * inside);

                // 수면 밝은 줄 / 물방울 색
                color.rgb = lerp(color.rgb, _SurfaceColor.rgb, surfaceLine * _SurfaceColor.a);
                color.rgb = lerp(color.rgb, _DropColor.rgb, drop * _DropColor.a);

                // 수면 위는 물방울만 보이게 (게이지 모양 밖은 원래 알파가 0 이라 안 보임)
                color.a *= max(inside, drop);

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
