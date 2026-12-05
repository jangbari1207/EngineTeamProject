using UnityEngine;

[CreateAssetMenu(fileName = "TalkText", menuName = "Talk/Talk Text")]
public class TalkTextSO : ScriptableObject
{
    public string speakerName;
    [TextArea(2, 5)] public string dialogueText;

    [Header("대사 직전 효과음 (선택)")]
    [Tooltip("이 대사가 뜨기 바로 전에 낼 소리. None이면 소리 없음")]
    public SoundId soundBeforeLine = SoundId.None;
    [Tooltip("소리를 내고 대사가 뜨기까지 기다리는 시간(초)")]
    [Min(0f)] public float delayAfterSound = 0f;
}
