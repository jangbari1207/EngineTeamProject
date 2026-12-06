using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 퀘스트 단계가 시작되면 QuestStartTalkSO_JCY 표에 적힌 대사를 보여 준다.
/// 씬에 따로 둘 필요 없이 게임이 시작되면 스스로 만들어진다.
///  · 불러오기로 단계가 복원될 때는 보여 주지 않는다
///  · QuestIntroTalk_JCY 가 맡은 단계는 그 컴포넌트가 보여 주므로 건너뛴다
/// </summary>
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
        // 씬의 Awake 가 끝나고 Start 전에 불린다 → 첫 단계 시작(QuestManager.Start)도 놓치지 않는다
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
        // 씬 로드 뒤에 QuestManager 가 바뀐 경우 대비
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

    // SaveManager_JCY.Instance 는 없으면 새로 만들어 버려서 찾기만 한다
    private static SaveManager_JCY FindSaveManager() => FindFirstObjectByType<SaveManager_JCY>();

    private void HandleQuestChanged()
    {
        // 불러오기 중에는 단계가 복원만 되는 것이라 대사를 보여 주지 않는다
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

            // 게임을 켜자마자 이어하기로 복원될 수도 있으니 몇 프레임 기다리고,
            // 시작 창(이어하기/처음부터)이 떠 있거나 불러오는 중이면 끝날 때까지 기다린다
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

            // 다른 대사·선택지·멈춤이 끝날 때까지 잠깐 기다린다 (대화를 덮어쓰지 않게)
            float waited = 0f;
            while ((talkManager._isDisplay || talkManager.IsSelecting || Time.timeScale == 0f) &&
                   waited < data.maxWaitOtherTalk)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            // 기다리는 사이 이미 다음 단계로 넘어갔으면 보여 주지 않는다
            if (!QuestStepUtil_JCY.IsCurrent(step) || !data.TryGetTalks(step, out List<TalkTextSO> talks))
                continue;

            yield return PlayTalks(talkManager, talks, data.delayBetweenTalks);
        }

        playing = false;
    }

    /// <summary>대사들을 차례로 보여 주고 대사창을 닫는다 (QuestIntroTalk_JCY 와 같은 방식)</summary>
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
