using TMPro;
using UnityEngine;

/// <summary>Displays the active quest content in the existing QuestCanvas.</summary>
public class QuestTestUI : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text contentText;
    [Tooltip("내용이 빈 단계(독백 전 숨김 단계)일 때 끌 오브젝트 (예: 퀘스트 배경 패널). 비워두면 글자만 비운다")]
    [SerializeField] private GameObject hideWhenEmpty;

    private QuestManager questManager;

    private void Start()
    {
        questManager = QuestManager.instance;
        if (questManager == null)
        {
            Debug.LogError("QuestManager is missing from this scene.", this);
            return;
        }

        if (titleText == null || contentText == null)
            return;

        questManager.OnQuestChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (questManager != null)
            questManager.OnQuestChanged -= Refresh;
    }

    private void Refresh()
    {
        if (questManager == null || titleText == null || contentText == null)
            return;

        string content = string.Empty;
        if (questManager.steps != null && questManager.currentStep >= 0 &&
            questManager.currentStep < questManager.steps.Count)
        {
            QuestStepData step = questManager.steps[questManager.currentStep];
            if (step != null && step.content != null)
                content = step.content;
        }

        // 내용이 빈 단계는 숨김 단계: 독백이 끝나 다음 단계가 올 때까지 목표를 띄우지 않는다
        bool hasContent = !string.IsNullOrWhiteSpace(content);
        titleText.text = hasContent ? "현재 목표" : string.Empty;
        contentText.text = content;

        if (hideWhenEmpty != null)
            hideWhenEmpty.SetActive(hasContent);
    }
}
