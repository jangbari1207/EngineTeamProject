using System;
using System.Collections.Generic;
using UnityEngine;

public enum SoundId
{
    None = 0,

    DoorOpen = 1,
    DoorLocked = 2,
    DoorUnlock = 3,
    DoorKnobTurn = 4,

    FootstepButler = 10,
    FootstepPlayer = 11,

    KeyPickup = 30,

    AmpouleBreak = 40,
    FrameFall = 41,
    LadderPlace = 42,
    MatchBurn = 43,

    EyePulse = 50,

    GardenGrass = 100,
    MansionAmbience = 101,
    ParlorMusicBox = 102,
    TensePianoMusicBox = 103,

    HeartbeatB = 20,
    HeartBeat1 = 21,
    HeartBeat2 = 22,
}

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
