using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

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
    [Tooltip("암전 동안 플레이어 시야 빛을 뺀 씬의 다른 조명(벽 등불 등)을 모두 끈다. 글로벌 라이트는 그대로 둔다")]
    [SerializeField] private bool turnOffSceneLights = true;

    private bool hasStarted;
    private bool canTakeLamp;
    private bool lampTaken;
    private readonly List<Light2D> turnedOffLights = new List<Light2D>();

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
            ButlerTrailFollow_JCY butlerFollow = FindFirstObjectByType<ButlerTrailFollow_JCY>();
            if (butlerFollow != null)
                butlerFollow.gameObject.SetActive(false);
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
        ButlerTrailFollow_JCY butlerFollow = FindFirstObjectByType<ButlerTrailFollow_JCY>();
        if (butlerFollow != null)
            butlerFollow.enabled = false;

        if (playerEye != null)
            playerEye.OverrideStoryLightRadius(darknessRadius);
        TurnOffSceneLights();

        float darknessStartedAt = Time.time;
        yield return PlayLine(talkManager, darknessLine);

        if (!waitForLampBeforeRestoringLight)
        {
            float remainingDarkness = darknessDuration - (Time.time - darknessStartedAt);
            if (remainingDarkness > 0f)
                yield return new WaitForSeconds(remainingDarkness);

            if (playerEye != null)
                playerEye.RestoreStoryLightRadius();
            RestoreSceneLights();
        }

        canTakeLamp = true;
        while (!lampTaken)
            yield return null;

        if (waitForLampBeforeRestoringLight)
        {
            if (playerEye != null)
                playerEye.RestoreStoryLightRadius();
            RestoreSceneLights();
        }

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

    // 플레이어 시야 빛·플레이어에 붙은 빛·글로벌 라이트를 뺀 켜진 Light2D 를 끄고 기억해 둔다
    private void TurnOffSceneLights()
    {
        if (!turnOffSceneLights)
            return;

        Light2D eyeLight = playerEye != null ? playerEye.StoryLight : null;
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        foreach (Light2D sceneLight in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
        {
            if (sceneLight == null || !sceneLight.enabled || sceneLight == eyeLight ||
                sceneLight.lightType == Light2D.LightType.Global)
                continue;
            if (player != null && sceneLight.transform.IsChildOf(player.transform))
                continue;
            if (KeepLightOnInBlackout_JCY.ShouldKeepOn(sceneLight))
                continue;

            sceneLight.enabled = false;
            turnedOffLights.Add(sceneLight);
        }
    }

    private void RestoreSceneLights()
    {
        foreach (Light2D sceneLight in turnedOffLights)
            if (sceneLight != null)
                sceneLight.enabled = true;
        turnedOffLights.Clear();
    }

    private void OnDisable()
    {
        canTakeLamp = false;
        if (playerEye != null)
            playerEye.RestoreStoryLightRadius();
        RestoreSceneLights();
    }
}
