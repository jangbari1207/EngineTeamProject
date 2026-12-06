using System;
using System.Collections.Generic;
using UnityEngine;

// 코드에서 소리를 부를 때 쓰는 이름표.
// 새 소리를 추가하면 여기에 값을 하나 추가하고 SoundLibrary 에셋에 SoundSO와 짝지어 넣는다.
// 숫자는 에셋에 저장되므로 이미 있는 값의 숫자는 바꾸지 말 것 (새 값은 뒤에 이어서).
public enum SoundId
{
    None = 0,

    // 문
    DoorOpen = 1,
    DoorLocked = 2,
    DoorUnlock = 3,       // 열쇠로 잠긴 문을 열 때 (열쇠 넣고 돌리는 소리 이어붙임)
    DoorKnobTurn = 4,     // 문고리 퍼즐에서 손잡이를 한 번 돌릴 때 (DoorLocked 앞부분만 잘라 냄)

    // 캐릭터
    FootstepButler = 10,
    FootstepPlayer = 11,

    // 아이템
    KeyPickup = 30,       // 열쇠 획득

    // 물건
    AmpouleBreak = 40,    // 앰플(유리병) 깨질 때
    FrameFall = 41,       // 액자가 떨어질 때
    LadderPlace = 42,     // 사다리를 설치할 때 (나무 내려놓는 소리)
    MatchBurn = 43,       // 성냥을 긋고 불꽃이 타들어가는 소리

    // 장기
    EyePulse = 50,        // 눈 파동이 퍼질 때 (단발성 띵)

    // BGM · 환경음 (PlayBGM으로 재생)
    GardenGrass = 100,    // 정원 안에서 깔리는 바람에 풀 흔들리는 소리
    MansionAmbience = 101,// 저택 기본 사운드 (빈 공간의 공허한 소리, 평소에 깔림)
    ParlorMusicBox = 102, // 응접실 BGM (차이콥스키 6월 뱃노래 오르골)
    TensePianoMusicBox = 103,// 긴박한 BGM (공포 피아노 루프 + 오르골 겹친 버전, 정원 밖 소란 연출)

    // 심장박동
    HeartbeatB = 20,
    HeartBeat1 = 21,
    HeartBeat2 = 22,
}

// 게임에서 쓰는 SoundSO를 한 곳에 모아두는 목록. SoundManager가 이걸 들고 있고
// 다른 스크립트는 SoundSO 없이 SoundId 또는 이름으로 소리를 부른다.
//   SoundManager.Instance.PlaySFX(SoundId.DoorOpen);
//   SoundManager.Instance.PlaySFX("SFX_DoorOpen");
// 이 에셋은 Resources 폴더에 "SoundLibrary" 라는 이름으로 두면 SoundManager가 자동으로 불러온다.
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Sound/SoundLibrary")]
public class SoundLibrarySO : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("코드에서 부를 이름표. None이면 이름(SoundSO 에셋 이름)으로만 부를 수 있다")]
        public SoundId id;
        public SoundSO sound;
    }

    [SerializeField] private List<Entry> sounds = new List<Entry>();

    private Dictionary<SoundId, SoundSO> _byId;
    private Dictionary<string, SoundSO> _byName;

    public IReadOnlyList<Entry> Sounds => sounds;

    public SoundSO Get(SoundId id)
    {
        if (id == SoundId.None) return null;
        BuildCache();
        SoundSO sound;
        return _byId.TryGetValue(id, out sound) ? sound : null;
    }

    // SoundSO 에셋 이름 또는 SoundId 이름으로 찾는다 (대소문자 무시)
    public SoundSO Get(string soundName)
    {
        if (string.IsNullOrEmpty(soundName)) return null;
        BuildCache();
        SoundSO sound;
        return _byName.TryGetValue(soundName, out sound) ? sound : null;
    }

    private void BuildCache()
    {
        if (_byId != null) return;

        _byId = new Dictionary<SoundId, SoundSO>();
        _byName = new Dictionary<string, SoundSO>(StringComparer.OrdinalIgnoreCase);

        foreach (Entry entry in sounds)
        {
            if (entry == null || entry.sound == null) continue;

            if (entry.id != SoundId.None)
            {
                if (_byId.ContainsKey(entry.id))
                    Debug.LogWarning($"[SoundLibrary] {entry.id}가 두 번 등록되어 있습니다. 처음 것만 씁니다.", this);
                else
                    _byId.Add(entry.id, entry.sound);

                if (!_byName.ContainsKey(entry.id.ToString()))
                    _byName.Add(entry.id.ToString(), entry.sound);
            }

            if (!_byName.ContainsKey(entry.sound.name))
                _byName.Add(entry.sound.name, entry.sound);
        }
    }

    // 인스펙터에서 목록을 고치면 캐시를 다시 만든다
    private void OnValidate()
    {
        _byId = null;
        _byName = null;
    }

    private void OnEnable()
    {
        _byId = null;
        _byName = null;
    }
}
