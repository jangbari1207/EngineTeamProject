// 수조에서 새어 나오는 푸른 빛 연출용 스프라이트 셰이더 (URP 2D, 조명 영향 안 받음, 더하기 합성)
// - 비스듬히 내려오는 스포트라이트 2개: 광원 → 부드러운 빛기둥 → 바닥의 동그란(타원) 빛웅덩이
// - 번개처럼 갈라지는 빛줄기 / 물빛 선 무늬는 없앴다
// - 흰색 사각형 스프라이트(Square)에 이 머티리얼을 넣고, 빛이 닿을 바닥 영역 크기로 늘려서 쓴다
// - 위치는 스프라이트 UV(0~1), 크기는 월드 유닛이라 스프라이트를 늘려도 원이 찌그러지지 않는다
// - _PixelsPerUnit 으로 월드 픽셀 격자에 맞춰 끊어서 도트 그림과 어울리게 한다 (0 이면 끔)
// - SpriteRenderer 의 Color(알파 포함)로 전체 세기를 조절할 수 있다
Shader "JCY/AquariumLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture (알파 = 모양 마스크)", 2D) = "white" {}
        [HDR] _Color ("빛 색", Color) = (0.35, 0.78, 1, 1)
        _Intensity ("전체 세기", Range(0, 3)) = 1

        [Header(Spot 1)]
        _Source1 ("광원 1 위치 (UV, 밖으로 나가도 됨)", Vector) = (1.05, 0.95, 0, 0)
        _Pool1 ("빛웅덩이 1 중심 (UV)", Vector) = (0.38, 0.32, 0, 0)
        _Pool1Size ("빛웅덩이 1 반지름 (월드, x = 가로, y = 세로)", Vector) = (1.3, 0.9, 0, 0)
        _Pool1Angle ("빛웅덩이 1 기울기 (도)", Float) = -25
        _Pool1Strength ("광원 1 세기", Range(0, 2)) = 1

        [Header(Spot 2)]
        _Source2 ("광원 2 위치 (UV, 밖으로 나가도 됨)", Vector) = (1.05, 1.1, 0, 0)
        _Pool2 ("빛웅덩이 2 중심 (UV)", Vector) = (0.62, 0.62, 0, 0)
        _Pool2Size ("빛웅덩이 2 반지름 (월드, x = 가로, y = 세로)", Vector) = (1.1, 0.75, 0, 0)
        _Pool2Angle ("빛웅덩이 2 기울기 (도)", Float) = -25
        _Pool2Strength ("광원 2 세기", Range(0, 2)) = 0.85

        [Header(Shape)]
        _PoolSoftness ("빛웅덩이 가장자리 부드러움", Range(0.01, 1)) = 0.55
        _PoolCore ("빛웅덩이 중심 밝기", Range(0, 2)) = 0.9
        _BeamStrength ("빛기둥 세기", Range(0, 1)) = 0.3
        _BeamStartWidth ("빛기둥 시작 폭 (월드)", Float) = 0.25
        _BeamSoftness ("빛기둥 가장자리 부드러움", Range(0.01, 1)) = 0.6
        _Glow ("바탕 빛 세기", Range(0, 0.5)) = 0.04

        [Header(Motion)]
        _PulseAmount ("숨쉬듯 밝기 변화", Range(0, 0.5)) = 0.12
        _PulseSpeed ("밝기 변화 속도", Float) = 0.6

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

            float4 _Source1;
            float4 _Pool1;
            float4 _Pool1Size;
            float _Pool1Angle;
            float _Pool1Strength;

            float4 _Source2;
            float4 _Pool2;
            float4 _Pool2Size;
            float _Pool2Angle;
            float _Pool2Strength;

            float _PoolSoftness;
            float _PoolCore;
            float _BeamStrength;
            float _BeamStartWidth;
            float _BeamSoftness;
            float _Glow;

            float _PulseAmount;
            float _PulseSpeed;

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

            // 기울어진 타원 빛웅덩이: 중심이 가장 밝고 가장자리로 부드럽게 사라진다
            float Pool(float2 q, float2 center, float2 radius, float angleDeg)
            {
                float a = radians(angleDeg);
                float s = sin(a);
                float c = cos(a);
                float2 d = q - center;
                float2 local = float2(c * d.x + s * d.y, -s * d.x + c * d.y);
                float r = length(local / max(radius, 0.01));
                float body = 1.0 - smoothstep(1.0 - _PoolSoftness, 1.0, r);
                float core = saturate(1.0 - r);
                return body * (1.0 + core * core * _PoolCore) / (1.0 + _PoolCore);
            }

            // 광원에서 빛웅덩이까지 비스듬히 내려오는 빛기둥 (웅덩이 쪽으로 갈수록 넓고 밝다)
            float Beam(float2 q, float2 from, float2 to, float endWidth)
            {
                float2 seg = to - from;
                float len2 = max(dot(seg, seg), 1e-4);
                float t = dot(q - from, seg) / len2;
                float tc = saturate(t);
                float perp = length(q - (from + seg * tc));
                float halfWidth = lerp(_BeamStartWidth, endWidth, tc);
                float side = 1.0 - smoothstep(halfWidth * (1.0 - _BeamSoftness), halfWidth, perp);
                float along = smoothstep(0.0, 0.25, t) * (1.0 - smoothstep(0.95, 1.1, t));
                return side * along * lerp(0.35, 1.0, tc);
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

                // ---- 월드 유닛 좌표 ----
                float2 q = uv * worldPerUV;
                float2 s1 = _Source1.xy * worldPerUV;
                float2 p1 = _Pool1.xy * worldPerUV;
                float2 s2 = _Source2.xy * worldPerUV;
                float2 p2 = _Pool2.xy * worldPerUV;

                float t = _Time.y * _PulseSpeed;
                float pulse1 = 1.0 + _PulseAmount * sin(t);
                float pulse2 = 1.0 + _PulseAmount * sin(t * 0.83 + 2.1);

                float spot1 = Pool(q, p1, _Pool1Size.xy, _Pool1Angle)
                            + Beam(q, s1, p1, min(_Pool1Size.x, _Pool1Size.y)) * _BeamStrength;
                float spot2 = Pool(q, p2, _Pool2Size.xy, _Pool2Angle)
                            + Beam(q, s2, p2, min(_Pool2Size.x, _Pool2Size.y)) * _BeamStrength;

                float light = _Glow
                            + spot1 * _Pool1Strength * pulse1
                            + spot2 * _Pool2Strength * pulse2;

                // ---- 밝기 단계 나누기 (도트 느낌, 원이 동심원 단계로 끊긴다) ----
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
