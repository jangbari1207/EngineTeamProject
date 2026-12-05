using System.Collections;
using UnityEngine;

/// <summary>
/// 상호작용하면 대사를 출력한 뒤 연결된 문의 잠금을 푼다. (예: 기록지 → Room_Door(5) (11))
/// </summary>
public class DoorUnlockInteraction_JCY : MonoBehaviour, IObject_JCY, IObjectDescription_JCY
{
    [Header("열 문")]
    [SerializeField] private Door_JCY targetDoor;
    [Tooltip("체크하면 게임 시작 시 문을 잠가둔다")]
    [SerializeField] private bool lockDoorOnStart = true;

    [Header("대사")]
    [Tooltip("넣으면 아래 문자열 대신 이 대사를 쓴다")]
    [SerializeField] private TalkTextSO unlockTalkText;
    [SerializeField] private string speakerName = TalkManager.PlayerName;
    [SerializeField] private string unlockDialogue = "어딘가로 향하는 문이 열린 것 같다.";

    [Header("퀘스트 / 설명 (선택)")]
    [SerializeField] private QuestStepData questStepOnUse;
    [SerializeField] private ObjectDescriptionSO objectInfo;

    private bool _used;

    private void Start()
    {
        if (lockDoorOnStart && targetDoor != null)
            targetDoor.SetLocked(true);
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (_used)
            return;

        _used = true;

        if (questStepOnUse != null && QuestManager.instance != null)
            QuestManager.instance.ReportSignal(questStepOnUse);

        StartCoroutine(ShowTalkThenUnlock());
    }

    private IEnumerator ShowTalkThenUnlock()
    {
        // 같은 오브젝트에 ViewObject(그림 보기)가 있으면 그 창이 닫힌 뒤에 대사를 출력
        yield return null;
        yield return new WaitUntil(() => !ViewObject.IsOpen && Time.timeScale > 0f);

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null)
        {
            if (unlockTalkText != null)
                yield return talkManager.ShowTalkRoutine(unlockTalkText);
            else
                yield return talkManager.ShowTalkRoutine(speakerName, unlockDialogue);
        }

        if (targetDoor != null)
            targetDoor.SetLocked(false);
        else
            Debug.LogError($"{name}: 열 문(targetDoor)이 연결되지 않았습니다.", this);
    }

    public void ShowDescription()
    {
        if (objectInfo != null && TalkManager.Instance != null)
            TalkManager.Instance.ShowObjectInfo(objectInfo.objectName, objectInfo.description);
    }
}
