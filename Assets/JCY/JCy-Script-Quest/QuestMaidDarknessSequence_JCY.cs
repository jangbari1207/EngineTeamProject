using System.Collections;
using UnityEngine;

public class QuestMaidDarknessSequence_JCY : MonoBehaviour
{
    [SerializeField] private Eye_JCY playerEye;
    [SerializeField] private QuestStepData questStep4;
    [SerializeField] private QuestStepData questStep5;
    [SerializeField] private QuestStepData questStep6;
    [SerializeField] private TalkTextSO toolsPickedUpLine;
    [SerializeField] private TalkTextSO darknessLine;
    [SerializeField] private TalkTextSO restoredLightLine;
    [SerializeField, Min(0f)] private float darknessRadius = 7f;
    [SerializeField, Min(0f)] private float darknessDuration = 5f;
    [SerializeField] private bool waitForLampBeforeRestoringLight;
    [SerializeField, Min(0f)] private float delayBeforeLeaveQuest = 5f;
    [SerializeField, Min(0f)] private float finalLineHoldDuration = 1.5f;

    private bool hasStarted;
    private bool canTakeLamp;
    private bool lampTaken;

    public bool TryHandleDeskInteraction(GameObject target)
    {
        if (target == null)
            return false;

        QuestManager manager = QuestManager.instance;
        if (manager == null || manager.steps == null ||
            manager.currentStep < 0 || manager.currentStep >= manager.steps.Count ||
            manager.steps[manager.currentStep] == null)
            return false;

        if (target.name == "CleanerDesk")
        {
            if (hasStarted || questStep4 == null || manager.steps[manager.currentStep] != questStep4)
                return false;

            hasStarted = true;
            Helper butlerHelper = FindFirstObjectByType<Helper>();
            if (butlerHelper != null)
                butlerHelper.gameObject.SetActive(false);

            StartCoroutine(PlaySequence(manager));
            return true;
        }

        if (target.name == "LampDesk" && canTakeLamp && !lampTaken &&
            questStep5 != null && manager.steps[manager.currentStep] == questStep5)
        {
            lampTaken = manager.ReportSignal(questStep5);
            return true;
        }

        return false;
    }

    private IEnumerator PlaySequence(QuestManager manager)
    {
        TalkManager talkManager = TalkManager.Instance;
        yield return PlayLine(talkManager, toolsPickedUpLine);

        if (!manager.ReportSignal(questStep4))
            yield break;

        Helper butlerHelper = FindFirstObjectByType<Helper>();
        if (butlerHelper != null)
            butlerHelper.enabled = false;

        if (playerEye != null)
            playerEye.OverrideStoryLightRadius(darknessRadius);

        float darknessStartedAt = Time.time;
        yield return PlayLine(talkManager, darknessLine);

        if (!waitForLampBeforeRestoringLight)
        {
            float remainingDarkness = darknessDuration - (Time.time - darknessStartedAt);
            if (remainingDarkness > 0f)
                yield return new WaitForSeconds(remainingDarkness);

            if (playerEye != null)
                playerEye.RestoreStoryLightRadius();
        }

        canTakeLamp = true;
        while (!lampTaken)
            yield return null;

        if (waitForLampBeforeRestoringLight && playerEye != null)
            playerEye.RestoreStoryLightRadius();

        yield return PlayLine(talkManager, restoredLightLine);
        yield return new WaitForSeconds(delayBeforeLeaveQuest);
        manager.ReportSignal(questStep6);
    }

    private IEnumerator PlayLine(TalkManager talkManager, TalkTextSO line)
    {
        if (talkManager == null || line == null)
            yield break;

        yield return talkManager.ShowTalkRoutine(line, true);
        yield return talkManager.WaitForNextLine(finalLineHoldDuration);
        talkManager.CloseTalk();
    }

    private void OnDisable()
    {
        canTakeLamp = false;
        if (playerEye != null)
            playerEye.RestoreStoryLightRadius();
    }
}
