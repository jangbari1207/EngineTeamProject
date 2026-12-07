using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class QuestStartTalkPlayer_JCY : MonoBehaviour
{
    private static QuestStartTalkPlayer_JCY _instance;

    private QuestManager subscribedManager;
    private readonly Queue<QuestStepData> pending = new Queue<QuestStepData>();
    private bool playing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null)
            return;

        GameObject go = new GameObject(nameof(QuestStartTalkPlayer_JCY));
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<QuestStartTalkPlayer_JCY>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        Unsubscribe();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Subscribe(QuestManager.instance);
    }

    private void Update()
    {
        if (QuestManager.instance != subscribedManager)
            Subscribe(QuestManager.instance);
    }

    private void Subscribe(QuestManager manager)
    {
        if (manager == subscribedManager)
            return;

        Unsubscribe();
        pending.Clear();
        subscribedManager = manager;
        if (subscribedManager != null)
            subscribedManager.OnQuestChanged += HandleQuestChanged;
    }

    private void Unsubscribe()
    {
        if (subscribedManager != null)
            subscribedManager.OnQuestChanged -= HandleQuestChanged;
        subscribedManager = null;
    }

    private static SaveManager_JCY FindSaveManager() => FindFirstObjectByType<SaveManager_JCY>();

    private void HandleQuestChanged()
    {
        SaveManager_JCY save = FindSaveManager();
        if (save != null && save.IsLoading)
            return;

        QuestManager manager = subscribedManager;
        if (manager == null || manager.steps == null ||
            manager.currentStep < 0 || manager.currentStep >= manager.steps.Count)
            return;

        QuestStepData step = manager.steps[manager.currentStep];
        QuestStartTalkSO_JCY data = QuestStartTalkSO_JCY.Default;
        if (step == null || data == null || !data.HasTalks(step) || IsHandledByIntroTalk(step))
            return;

        pending.Enqueue(step);
        if (!playing)
            StartCoroutine(PlayQueue());
    }

    private static bool IsHandledByIntroTalk(QuestStepData step)
    {
        foreach (QuestIntroTalk_JCY intro in FindObjectsByType<QuestIntroTalk_JCY>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (intro.IntroStep == step)
                return true;
        }
        return false;
    }

    private IEnumerator PlayQueue()
    {
        playing = true;

        while (pending.Count > 0)
        {
            QuestStepData step = pending.Dequeue();
            QuestStartTalkSO_JCY data = QuestStartTalkSO_JCY.Default;
            if (data == null)
                continue;

            yield return null;
            yield return null;
            SaveManager_JCY save = FindSaveManager();
            while (save != null && (save.WaitingForStartChoice || save.IsLoading))
                yield return null;

            if (!QuestStepUtil_JCY.IsCurrent(step))
                continue;

            TalkManager talkManager = TalkManager.Instance;
            if (talkManager == null)
                continue;

            float waited = 0f;
            while ((talkManager._isDisplay || talkManager.IsSelecting || Time.timeScale == 0f) &&
                   waited < data.maxWaitOtherTalk)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!QuestStepUtil_JCY.IsCurrent(step) || !data.TryGetTalks(step, out List<TalkTextSO> talks))
                continue;

            yield return PlayTalks(talkManager, talks, data.delayBetweenTalks);
        }

        playing = false;
    }

    public static IEnumerator PlayTalks(TalkManager talkManager, IReadOnlyList<TalkTextSO> talks, float delayBetweenTalks)
    {
        for (int i = 0; i < talks.Count; i++)
        {
            bool isLast = i == talks.Count - 1;
            yield return talkManager.ShowTalkRoutine(talks[i], isLast);

            if (!isLast)
                yield return talkManager.WaitForNextLine(delayBetweenTalks);
        }

        yield return talkManager.WaitForNextLine(1.5f);
        talkManager.CloseTalk();
    }
}
