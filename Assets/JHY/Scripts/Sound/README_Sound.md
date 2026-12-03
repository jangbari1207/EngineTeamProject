# 사운드 시스템 사용법 (Assets/JHY/Scripts/Sound)

## 1. 소리 데이터 만들기
Project 창 우클릭 → Create → Sound → SoundSO
- type: BGM / SFX
- clips: 여러 개 넣으면 랜덤 재생 (발소리 추천)
- pitchRandom: 0.05~0.1 정도 주면 반복음이 덜 어색함
- cooldown: 같은 소리가 너무 자주 겹치지 않게
- BGM은 loop 체크

## 2. 코드에서 재생
```csharp
SoundManager.Instance.PlaySFX(clickSO);                       // 그냥 재생
SoundManager.Instance.PlaySFX(doorSO, transform.position);    // 위치 기준 (거리 감쇠 + 좌우 패닝)
SoundManager.Instance.PlayBGM(bgmSO, 1f);                     // 1초 크로스페이드
SoundManager.Instance.StopBGM(1f);
SoundManager.Instance.PlayLoop("Heart", heartSO, 0.5f);       // 키 이름으로 반복 소리
SoundManager.Instance.StopLoop("Heart", 1f);
SoundManager.Instance.SetVolume(SoundChannel.BGM, 0.5f);      // PlayerPrefs에 저장됨
```
SoundManager는 씬에 안 놔도 처음 호출될 때 자동 생성되고 DontDestroyOnLoad 된다.
Loop 소리는 씬이 바뀌면 자동으로 꺼진다.

## 3. 붙이기만 하면 되는 컴포넌트
| 컴포넌트 | 어디에 | 하는 일 |
|---|---|---|
| SceneBGM | 각 씬에 빈 오브젝트 | 씬 시작 시 BGM 변경 (비우면 BGM 끔 → Death 씬) |
| FootstepSound | Player | 실제 이동 속도 기준 발소리, 대시 소리 |
| PlayerSoundEvents | Player | 투명 적 피격음, 잡힘 효과음 |
| EnemyChaseSound | EnemyDirector 오브젝트 | 추적 BGM 전환/복귀, 적 등장음, 추적 중 심장박동 |
| SoundPlayer | 아무 오브젝트 | Inspector/Button/Animation Event에서 Play() 호출 |
| SoundVolumeLink | FrenzyEnemy, InvisibleEnemy 등 | 기존 AudioSource 볼륨을 설정 볼륨에 연동 |
| SoundVolumeSlider | 설정 UI Slider | Master/BGM/SFX 볼륨 조절 |

기존 스크립트는 하나도 수정하지 않았다. (static 이벤트 구독 / 상태 관찰 방식)
