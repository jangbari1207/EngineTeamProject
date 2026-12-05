/// <summary>퀘스트 단계 확인용 공용 함수</summary>
public static class QuestStepUtil_JCY
{
    /// <summary>지금 진행 중인 단계가 step 이면 true</summary>
    public static bool IsCurrent(QuestStepData step)
    {
        QuestManager manager = QuestManager.instance;
        return step != null && manager != null && manager.steps != null &&
               manager.currentStep >= 0 && manager.currentStep < manager.steps.Count &&
               manager.steps[manager.currentStep] == step;
    }

    /// <summary>step 이 진행 중일 때만 완료 신호를 보낸다. 완료했으면 true</summary>
    public static bool Complete(QuestStepData step)
    {
        return IsCurrent(step) && QuestManager.instance.ReportSignal(step);
    }
}
