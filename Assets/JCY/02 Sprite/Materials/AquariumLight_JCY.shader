// 수조에서 새어 나오는 푸른 빛 연출용 스프라이트 셰이더 (URP 2D, 조명 영향 안 받음, 더하기 합성)
// - 빛 근원(_Origin)에서 부채꼴로 퍼지는 빛줄기 + 바닥에 일렁이는 물빛(코스틱) + 은은한 바탕 빛
// - 흰색 사각형 스프라이트(Square)에 이 머티리얼을 넣고, 빛이 닿을 바닥 영역 크기로 늘려서 쓴다
// - 좌표 계산은 월드 단위라서 스프라이트를 길쭉하게 늘려도 무늬가 찌그러지지 않는다
// - _PixelsPerUnit 으로 월드 픽셀 격자에 맞춰 끊어서 도트 그림과 어울리게 한다 (0 이면 끔)
// - SpriteRenderer 의 Color(알파 포함)로 전체 세기를 조절할 수 있다
Shader "JCY/AquariumLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture (알파 = 모양 마스크)", 2D) = "white" {}
        [HDR] _Color ("빛 색", Color) = (0.35, 0.78, 1, 1)
        _Intensity ("전체 세기", Range(0, 3)) = 1

        [Header(Source)]
        _Origin ("빛 근원 위치 (스프라이트 UV, 0~1 / 밖으로 나가도 됨)", Vector) = (1.0, 0.6, 0, 0)
        _Direction ("빛이 퍼지는 방향 (도, 0 = 오른쪽, 180 = 왼쪽)", Float) = 180
        _Spread ("퍼지는 각도 (도, 한쪽 기준)", Range(5, 180)) = 70
        _Reach ("빛이 닿는 거리 (월드 유닛)", Float) = 9
        _Falloff ("거리 감쇠 (클수록 빨리 어두워짐)", Range(0.2, 4)) = 1.4
        _Glow ("바탕 빛 세기", Range(0, 1)) = 0.25

        [Header(Rays)]
        _RayStrength ("빛줄기 세기", Range(0, 2)) = 0.7
        _RayDensity ("빛줄기 개수", Float) = 9
        _RaySharpness ("빛줄기 선명도", Range(0.5, 8)) = 2.5
        _RaySpeed ("빛줄기 흔들림 속도", Float) = 0.25

        [Header(Caustics)]
        _CausticStrength ("물빛 무늬 세기", Range(0, 2)) = 0.55
        _CausticScale ("물빛 무늬 크기 (월드 유닛)", Float) = 1.3
        _CausticWidth ("물빛 선 두께", Range(0.01, 0.5)) = 0.12
        _CausticSpeed ("물빛 일렁임 속도", Float) = 0.8

        [Header(Pixel Art)]
        _PixelsPerUnit ("픽셀 격자 (PPU, 0 = 끔)", Float) = 16
        _Bands ("밝기 단계 (0 = 부드럽게)", Float) = 6
        _EdgeFade ("가장자리 페이드 (UV)", Range(0.001, 0.5)) = 0.08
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
        Blend One One   // 더하기 합성: 아래 그림을 밝혀 준다 (검은 곳은 빛 색만 보임)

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
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
                float2 worldPos : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Intensity;

            float4 _Origin;
            float _Direction;
            float _Spread;
            float _Reach;
            float _Falloff;
            float _Glow;

            float _RayStrength;
            float _RayDensity;
            float _RaySharpness;
            float _RaySpeed;

            float _CausticStrength;
            float _CausticScale;
            float _CausticWidth;
            float _CausticSpeed;

            float _PixelsPerUnit;
            float _Bands;
            float _EdgeFade;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.worldPos = mul(unity_ObjectToWorld, v.vertex).xy;
                OUT.color = v.color;
                return OUT;
            }

            float Hash11(float n)
            {
                return frac(sin(n * 12.9898) * 43758.5453);
            }

            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // 1차원 값 노이즈 (0~1)
            float Noise1(float x)
            {
                float i = floor(x);
                float f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(Hash11(i), Hash11(i + 1.0), f);
            }

            // 움직이는 보로노이: 칸 경계까지의 거리 (F2 - F1). 0 에 가까울수록 물빛 선 위
            float VoronoiEdge(float2 x, float t)
            {
                float2 n = floor(x);
                float2 f = frac(x);
                float f1 = 8.0;
                float f2 = 8.0;
                [unroll]
                for (int j = -1; j <= 1; j++)
                {
                    [unroll]
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2(i, j);
                        float2 o = Hash22(n + g);
                        o = 0.5 + 0.45 * sin(t + 6.2831 * o);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < f1) { f2 = f1; f1 = d; }
                        else if (d < f2) { f2 = d; }
                    }
                }
                return sqrt(f2) - sqrt(f1);
            }

            // -PI ~ PI 로 감기
            float WrapAngle(float a)
            {
                return a - 6.2831853 * floor((a + 3.1415927) / 6.2831853);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float mask = tex2D(_MainTex, IN.uv).a;

                // ---- 스프라이트 한 장이 월드에서 차지하는 크기 (UV 1 당 월드 유닛) ----
                float2 wpDx = ddx(IN.worldPos);
                float2 wpDy = ddy(IN.worldPos);
                float2 uvDx = ddx(IN.uv);
                float2 uvDy = ddy(IN.uv);
                float2 worldPerUV;
                worldPerUV.x = length(float2(wpDx.x, wpDy.x)) / max(length(float2(uvDx.x, uvDy.x)), 1e-6);
                worldPerUV.y = length(float2(wpDx.y, wpDy.y)) / max(length(float2(uvDx.y, uvDy.y)), 1e-6);

                // ---- 도트 격자에 맞추기 (월드 기준이라 타일과 줄이 맞는다) ----
                float2 wp = IN.worldPos;
                float2 uv = IN.uv;
                if (_PixelsPerUnit > 0.0)
                {
                    float2 snapped = (floor(wp * _PixelsPerUnit) + 0.5) / _PixelsPerUnit;
                    uv += (snapped - wp) / max(worldPerUV, 1e-6);
                    wp = snapped;
                }

                // ---- 빛 근원 기준 좌표 (월드 유닛) ----
                float2 q = uv * worldPerUV;
                float2 q0 = _Origin.xy * worldPerUV;
                float2 d = q - q0;
                float dist = length(d);

                float dirRad = radians(_Direction);
                float rel = WrapAngle(atan2(d.y, d.x) - dirRad);   // 퍼지는 방향 기준 각도 (뒤쪽이 이음매)
                float spreadRad = radians(_Spread);
                float cone = 1.0 - smoothstep(spreadRad * 0.55, spreadRad, abs(rel));

                float atten = pow(saturate(1.0 - dist / max(_Reach, 0.01)), _Falloff);
                float area = cone * atten;

                float t = _Time.y;

                // ---- 빛줄기: 각도 방향 노이즈 두 겹 + 줄기를 따라 흐르는 밝기 ----
                float a = rel * _RayDensity;
                float r1 = Noise1(a + t * _RaySpeed);
                float r2 = Noise1(a * 2.3 - t * _RaySpeed * 1.7 + 13.0);
                float rays = pow(saturate(r1 * 0.6 + r2 * 0.4), _RaySharpness);
                float flow = 0.65 + 0.35 * Noise1(dist * 1.5 - t * _RaySpeed * 3.0 + rel * 5.0);
                rays *= flow;

                // ---- 물빛(코스틱): 크기가 다른 보로노이 두 겹 ----
                float2 cq = q / max(_CausticScale, 0.01);
                float ct = t * _CausticSpeed;
                float c1 = 1.0 - smoothstep(0.0, _CausticWidth, VoronoiEdge(cq, ct));
                float c2 = 1.0 - smoothstep(0.0, _CausticWidth, VoronoiEdge(cq * 1.7 + 5.3, ct * 1.3 + 2.0));
                float caustics = saturate(c1 + c2 * 0.6);

                float light = (_Glow + rays * _RayStrength + caustics * _CausticStrength) * area;

                // ---- 밝기 단계 나누기 (도트 느낌) ----
                if (_Bands > 0.5)
                    light = floor(light * _Bands + 0.5) / _Bands;

                // ---- 스프라이트 가장자리 부드럽게 ----
                float2 e = smoothstep(0.0, _EdgeFade, IN.uv) * smoothstep(0.0, _EdgeFade, 1.0 - IN.uv);
                light *= e.x * e.y * mask;

                float3 col = _Color.rgb * light * _Intensity * IN.color.rgb * IN.color.a;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
