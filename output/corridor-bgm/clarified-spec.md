# 가스등 복도 BGM · Suno 프롬프트

- 2026-12-05 KST · 기존 Unity 프로젝트 · 1라운드 · 준비 완료
- 인터뷰 ID e0b847a9-8417-4619-ba5b-5362831aa3d9
- 최종 모호도 9.6% · 기준 20%

| 항목 | 명확도 | 가중치 | 가중 점수 | 판단 사항 |
|---|---|---|---|---|
| 목표 | 0.98 | 0.35 | 0.343 | 가스등이 비추는 저택 복도용 BGM 두 버전 |
| 제약 | 0.82 | 0.25 | 0.205 | 악기, 템포, 반복 구조는 편곡 선택 |
| 검수 기준 | 0.86 | 0.25 | 0.215 | 같은 복도에서 잔잔하게 흐르며 두 분위기가 구분됨 |
| 프로젝트 맥락 | 0.94 | 0.15 | 0.141 | 기존 저택 복도와 황동 벽등 사양 참조 |

## 목표와 검수 기준

- 황동 벽등의 따뜻한 빛이 닿는 오래된 저택 복도를 공통 배경으로 쓴다.
- 첫 버전은 안도감, 두 번째 버전은 부드러운 호기심을 들려준다.
- 두 프롬프트 모두 보컬 없는 연주곡, 작은 음량 변화, 반복 재생을 염두에 둔 구조를 요청한다. 1번은 약 60 BPM, 2번은 박자 없이 드문 단음으로 흐른다.
- 각 프롬프트는 독립적으로 Suno에 입력할 수 있다.

## 범위와 가정

산출물은 영문 프롬프트 두 개다. 음원 생성과 Unity 적용은 범위 밖이다. 악기, 템포, 리버브와 반복 구조는 복도 탐색을 기준으로 정했다. 기존 공간은 `output/corridor-wall-lantern/clarified-spec.md`를 참조했다.

## 1. 따뜻한 적막

```text
Instrumental ambient chamber music for quiet exploration in an old manor hallway lit by warm amber gas lamps. Slow, around 60 BPM. Soft felt piano plays a small, gently recurring motif over warm major add9 chords, with a nearly whispered sustained cello underneath. Leave generous space between phrases and use a short, soft room reverb. Cozy, still, and intimate. Keep the dynamics low and even. Use a loop-friendly cyclic structure, returning to the opening texture without a final cadence.
```

## 2. 은은한 미스터리

《마녀의 집》 4층 오르골 장면의 고요한 긴장감을 참고한다. 하프시코드 한 대로 빈 복도의 침묵을 길게 두고, 간간이 들리는 따뜻한 고음으로 가스등 불빛을 표현한다. [《마녀의 집》 공식 음악 자료](https://majonoie.karou.jp/pic2.html)

```text
Sparse solo harpsichord for an empty, gaslit corridor in an 18th-century manor. Single notes in free time. Leave several seconds of near-silence between notes, letting each one decay fully. Let an occasional soft, warm upper-register note flicker like an amber flame in the cold hall. Keep the touch delicate, the mood quietly uncanny, and the same sparse spacing throughout the loop.
```

2번 Exclude 입력값

```text
Accompaniment, chords, arpeggios, bass lines, drones, strings, synth pads, steady beat, percussion, vocals, flame sound effects, horror stingers
```

1번 Exclude 입력값

```text
Vocals, choir, drums, percussion, sound effects, horror stingers, dramatic crescendos
```

## 핵심 요소와 인터뷰 기록

| 요소 | 유형 | 역할 |
|---|---|---|
| 가스등 복도 | 게임 공간 | 두 BGM 변형이 공유하는 배경 |
| 따뜻한 적막 | BGM 변형 | 펠트 피아노와 첼로로 안도감 표현 |
| 은은한 미스터리 | BGM 변형 | 하프시코드 단음과 긴 쉼으로 빈 복도와 불빛의 대비 표현 |
| Suno 프롬프트 | 산출물 | 두 변형에 사용할 영문 스타일 설명 |

첫 라운드에서 네 요소를 기록했다.

**질문** 복도를 걸을 때 음악이 어떤 감정을 가장 먼저 전달하면 좋을까요?

**응답** 1,2 번 두개 버전으로 써줘
