using UnityEngine;

public class ObjectInteraction_JCY : MonoBehaviour, IObject_JCY, IObjectDescription_JCY
{
    [SerializeField] private ObjectDescriptionSO objectInfo;
    [SerializeField] private QuestStepData questStep;
    [SerializeField] private TalkManager talkManager;

    // 상호작용 키 하나로 처리: 퀘스트 신호가 있으면 보내고, 설명이 있으면 설명을 띄운다
    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (questStep != null && QuestManager.instance != null)
            QuestManager.instance.ReportSignal(questStep);

        if (objectInfo != null)
            ShowDescription();
    }

    public void ShowDescription()
    {
        if (objectInfo == null)
        {
            Debug.LogWarning($"Object description SO is not assigned on {name}.", this);
            return;
        }

        if (talkManager != null)
            talkManager.ShowObjectInfo(objectInfo.objectName, objectInfo.description);
    }
}
