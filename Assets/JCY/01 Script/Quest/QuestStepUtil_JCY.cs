public static class QuestStepUtil_JCY
{
    public static bool IsCurrent(QuestStepData step)
    {
        QuestManager manager = QuestManager.instance;
        return step != null && manager != null && manager.steps != null &&
               manager.currentStep >= 0 && manager.currentStep < manager.steps.Count &&
               manager.steps[manager.currentStep] == step;
    }

    public static bool Complete(QuestStepData step)
    {
        return IsCurrent(step) && QuestManager.instance.ReportSignal(step);
    }
}
