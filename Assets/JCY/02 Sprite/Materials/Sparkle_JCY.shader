// 한 곳이 반짝 빛나는 표시용 스프라이트 셰이더 (URP 2D, 조명 영향 안 받음, 더하기 합성)
// - 조사할 수 있는 물건, 떨어진 아이템 위치 등을 알려 주는 반짝임
// - 흰색 사각형 스프라이트(Square)에 이 머티리얼을 넣고, 반짝일 자리에 정사각형으로 놓아 쓴다
// - _Style 로 모양을 고른다
//     0 X반짝     : 대각선 X 모양 빛줄기가 잠깐 번쩍 (예시 이미지 느낌)
//     1 회전별     : 8갈래 별이 천천히 돌며 숨쉬듯 밝아졌다 어두워짐
//     2 반짝이무리 : 작은 별 여러 개가 엇갈려 깜빡임
//     3 빛고리     : 가운데 빛점 + 밖으로 퍼지는 고리
// - _PixelGrid 로 도트 격자에 맞춰 끊을 수 있다 (0 이면 부드럽게)
// - SpriteRenderer 의 Color(알파 포함)로 전체 세기를 조절할 수 있다
Shader "JCY/Sparkle"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture (알파 = 모양 마스크)", 2D) = "white" {}
        [Enum(Cross,0,RotateStar,1,Cluster,2,Ring,3)] _Style ("모양 (0 X반짝, 1 회전별, 2 반짝이무리, 3 빛고리)", Float) = 0
        [HDR] _Color ("빛 색", Color) = (1, 0.93, 0.8, 1)
        _Intensity ("전체 세기", Range(0, 4)) = 1.6

        [Header(Shape)]
        _Angle ("빛줄기 기울기 (도)", Float) = 45
        _RayLength ("빛줄기 길이", Range(0.1, 1)) = 0.9
        _RayWidth ("빛줄기 굵기", Range(0.005, 0.3)) = 0.05
        _CoreSize ("가운데 빛점 크기", Range(0.01, 0.6)) = 0.08
        _Halo ("주변 은은한 빛", Range(0, 1)) = 0.2

        [Header(Timing)]
        _Period ("한 번 반짝이는 주기 (초)", Float) = 2.5
        _FlashDuration ("번쩍이는 시간 비율 (주기 대비)", Range(0.05, 1)) = 0.45
        _IdleBrightness ("쉬는 동안 밝기", Range(0, 1)) = 0.12
        _TimeOffset ("시간 어긋남 (여러 개 둘 때)", Float) = 0
        _RotateSpeed ("회전 속도 (회전별, 도/초)", Float) = 30

        [Header(Pixel Art)]
        _PixelGrid ("도트 격자 (가로 픽셀 수, 0 = 끔)", Float) = 0
        _Bands ("밝기 단계 (0 = 부드럽게)", Float) = 0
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
        Blend One One   // 더하기 합성: 아래 그림 위에 빛을 얹는다

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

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
                float4 vertex : SV_POSITION;
                fixed4 color  : COLOR;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Style;
            float4 _Color;
            float _Intensity;

            float _Angle;
            float _RayLength;
            float _RayWidth;
            float _CoreSize;
            float _Halo;

            float _Period;
            float _FlashDuration;
            float _IdleBrightness;
            float _TimeOffset;
            float _RotateSpeed;

            float _PixelGrid;
            float _Bands;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color;
                return OUT;
            }

            float2 Rotate(float2 p, float deg)
            {
                float a = radians(deg);
                float s = sin(a);
                float c = cos(a);
                return float2(c * p.x + s * p.y, -s * p.x + c * p.y);
            }

            // 끝으로 갈수록 가늘어지는 빛줄기 하나 (x 축 방향)
            float Ray(float2 q, float len, float width)
            {
                float taper = saturate(1.0 - abs(q.x) / max(len, 1e-4));
                float sharp = saturate(1.0 - abs(q.y) / max(width * taper, 1e-4));
                float soft = exp(-abs(q.y) / max(width * 2.0, 1e-4)) * taper * taper;
                return taper * sharp + soft * 0.5;
            }

            // 4갈래 별: 가로 + 세로 빛줄기 + 가운데 빛점
            float Star(float2 p, float angle, float len, float width, float core)
            {
                float2 q = Rotate(p, angle);
                float rays = Ray(q, len, width) + Ray(q.yx, len, width);
                float r2 = dot(p, p);
                float dot0 = exp(-r2 / max(core * core, 1e-5));
                return rays + dot0 * 0.9;
            }

            // 0 → 1 → 0 으로 잠깐 번쩍이는 곡선 (주기 안에서 앞쪽 _FlashDuration 동안만)
            float Flash(float phase)
            {
                float f = saturate(phase / _FlashDuration);
                float k = sin(f * UNITY_PI);
                return k * k;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float mask = tex2D(_MainTex, IN.uv).a;

                // ---- 도트 격자에 맞추기 ----
                float2 uv = IN.uv;
                if (_PixelGrid > 0.5)
                    uv = (floor(uv * _PixelGrid) + 0.5) / _PixelGrid;

                float2 p = (uv - 0.5) * 2.0;        // 가운데가 0, 가장자리가 ±1
                float t = _Time.y + _TimeOffset;
                float period = max(_Period, 0.05);
                float phase = frac(t / period);
                float light = 0.0;

                if (_Style < 0.5)
                {
                    // ---- 0: X 반짝 ----
                    float env = Flash(phase);
                    float e = lerp(_IdleBrightness, 1.0, env);
                    float len = _RayLength * lerp(0.35, 1.0, env);
                    light = Star(p, _Angle, len, _RayWidth, _CoreSize) * e;
                    light += exp(-length(p) * 4.0) * _Halo * e;
                }
                else if (_Style < 1.5)
                {
                    // ---- 1: 회전하는 8갈래 별 ----
                    float breathe = 0.5 + 0.5 * sin(t / period * UNITY_TWO_PI);
                    float e = lerp(max(_IdleBrightness, 0.35), 1.0, breathe);
                    float ang = _Angle + t * _RotateSpeed;
                    float len = _RayLength * lerp(0.7, 1.0, breathe);
                    light = Star(p, ang, len, _RayWidth, _CoreSize)
                          + Star(p, ang + 45.0, len * 0.5, _RayWidth * 0.7, 0.0001) * 0.6;
                    light = light * e + exp(-length(p) * 4.0) * _Halo * e;
                }
                else if (_Style < 2.5)
                {
                    // ---- 2: 작은 별 여러 개가 엇갈려 깜빡 ----
                    const float2 pos[4] = { float2(-0.38, 0.30), float2(0.34, 0.42), float2(0.10, -0.32), float2(-0.18, -0.02) };
                    const float sizes[4] = { 0.55, 0.40, 0.48, 0.32 };
                    [unroll]
                    for (int i = 0; i < 4; i++)
                    {
                        float ph = frac(phase + i * 0.27);
                        float env = Flash(ph);
                        float e = lerp(_IdleBrightness * 0.5, 1.0, env);
                        float2 local = (p - pos[i]) / sizes[i];
                        light += Star(local, _Angle - 45.0, _RayLength * lerp(0.3, 1.0, env), _RayWidth * 1.4, _CoreSize) * e;
                    }
                }
                else
                {
                    // ---- 3: 가운데 빛점 + 퍼지는 고리 ----
                    float r = length(p);
                    float breathe = 0.5 + 0.5 * sin(t / period * UNITY_TWO_PI * 2.0);
                    float coreLight = exp(-r * r / max(_CoreSize * _CoreSize * 1.5, 1e-5)) * lerp(0.8, 1.3, breathe);
                    float ringR = phase * _RayLength;
                    float ring = saturate(1.0 - abs(r - ringR) / max(_RayWidth * 1.2, 1e-4)) * (1.0 - phase) * (1.0 - phase);
                    float crossLight = Star(p, _Angle - 45.0, _CoreSize * 2.2, _RayWidth * 0.6, 0.0001) * 0.6;
                    light = coreLight + ring * 0.9 + crossLight + exp(-r * 4.0) * _Halo * 0.6;
                }

                // ---- 밝기 단계 나누기 (도트 느낌) ----
                if (_Bands > 0.5)
                    light = floor(light * _Bands) / _Bands;

                // 사각형 가장자리에서 확실히 0 이 되게
                float2 edge = smoothstep(0.0, 0.06, IN.uv) * smoothstep(0.0, 0.06, 1.0 - IN.uv);
                light *= edge.x * edge.y * mask;

                // 아주 밝은 곳은 흰색 쪽으로
                float3 col = _Color.rgb * light + saturate(light - 1.0) * 0.6;
                col *= _Intensity * IN.color.rgb * IN.color.a;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
