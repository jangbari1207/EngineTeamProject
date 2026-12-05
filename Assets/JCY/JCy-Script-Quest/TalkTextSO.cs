using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "TalkText", menuName = "Talk/Talk Text")]
public class TalkTextSO : ScriptableObject
{
    public string speakerName;

    [Tooltip("위에서부터 한 줄씩 차례로 나온다. 빈 줄은 건너뛴다")]
    [TextArea(2, 5)] public string[] dialogueLines = new string[1];

    [Tooltip("한 SO 안에서 다음 줄로 넘어가기까지 기다리는 시간(초). Space 로 바로 넘길 수 있다")]
    [Min(0f)] public float delayBetweenLines = 1.5f;

    // 예전 한 줄짜리 데이터. 에디터에서 열면 dialogueLines 로 옮겨진다
    [SerializeField, HideInInspector] private string dialogueText;

    [Header("대사 직전 효과음 (선택)")]
    [Tooltip("이 대사가 뜨기 바로 전에 낼 소리. None이면 소리 없음")]
    public SoundId soundBeforeLine = SoundId.None;
    [Tooltip("소리를 내고 대사가 뜨기까지 기다리는 시간(초)")]
    [Min(0f)] public float delayAfterSound = 0f;

    /// <summary>실제로 보여줄 줄들 (빈 줄 제외). 옮기기 전 예전 데이터면 그 한 줄</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            List<string> result = new List<string>();
            if (dialogueLines != null)
            {
                foreach (string line in dialogueLines)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        result.Add(line);
                }
            }

            if (result.Count == 0 && !string.IsNullOrWhiteSpace(dialogueText))
                result.Add(dialogueText);

            return result;
        }
    }

    public bool HasLine => Lines.Count > 0;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(dialogueText))
            return;

        bool linesEmpty = true;
        if (dialogueLines != null)
        {
            foreach (string line in dialogueLines)
            {
                if (!string.IsNullOrEmpty(line))
                {
                    linesEmpty = false;
                    break;
                }
            }
        }

        if (linesEmpty)
            dialogueLines = new[] { dialogueText };

        dialogueText = null;
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
