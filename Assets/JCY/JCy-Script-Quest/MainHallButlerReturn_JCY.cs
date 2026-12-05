using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class MainHallButlerReturn_JCY : MonoBehaviour
{
    [SerializeField] private QuestStepData mainHallQuest;
    [SerializeField] private QuestStepData findButlerQuest;
    [SerializeField] private GameObject butlerPrefab;
    [SerializeField] private Transform butlerSpawnPoint;
    [SerializeField] private TalkTextSO butlerLastWords;
    [SerializeField, Min(0f)] private float deathDelayAfterLine = 1.5f;
    [Header("사망 컷신 (넣으면 위 집사 생성·유언 대신 타임라인을 재생)")]
    [SerializeField] private ButlerDeathCutscene_JCY deathCutscene;

    [Header("기준점 (넣으면 콜라이더 대신, 플레이어가 이 위치 근처에 오면 시작)")]
    [FormerlySerializedAs("triggerLine")]
    [SerializeField] private Transform triggerPoint;
    [Tooltip("기준점에서 이 거리 안에 들어오면 시작")]
    [SerializeField, Min(0.1f)] private float triggerRadius = 1.5f;
    [Tooltip("시작할 때 플레이어를 기준점 위치로 옮겨 컷신이 끝날 때까지 고정")]
    [SerializeField] private bool holdPlayerAtPoint = true;

    [Header("컷신 고정 위치 (켜면 위 기준점보다 우선)")]
    [Tooltip("컷신이 재생되는 동안 플레이어를 아래 월드 위치에 세워 두고 끝날 때까지 고정")]
    [SerializeField] private bool useHoldPosition = true;
    [SerializeField] private Vector2 holdPosition = new Vector2(3f, 1f);
    [Tooltip("플레이어가 위 컷신 위치에서 이 거리 안에 도착하면 컷신 시작 (콜라이더·기준점 대신 사용)")]
    [SerializeField, Min(0.05f)] private float holdArriveRadius = 0.5f;
    [Tooltip("플레이어가 이 위치에 도착하면 컷신 시작 (화면 암전 뒤 Hold Position 으로 옮겨짐)")]
    [SerializeField] private Vector2 startPosition = new Vector2(3f, 1f);

    private bool hasStarted;
    private Transform playerTransform;

    private void OnTriggerStay2D(Collider2D other)
    {
        // 컷신 위치를 쓰면 콜라이더가 아니라 그 위치에 도착했을 때 시작한다 (Update)
        if (hasStarted || useHoldPosition || triggerPoint != null || !other.CompareTag("Player"))
            return;

        if (IsMainHallQuestActive(out QuestManager manager))
            Begin(manager);
    }

    private void Update()
    {
        if (hasStarted || (!useHoldPosition && triggerPoint == null) ||
            !IsMainHallQuestActive(out QuestManager manager))
            return;

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;
            playerTransform = player.transform;
        }

        Vector2 center = useHoldPosition ? startPosition : (Vector2)triggerPoint.position;
        float radius = useHoldPosition ? holdArriveRadius : triggerRadius;
        Vector2 offset = (Vector2)playerTransform.position - center;
        if (offset.sqrMagnitude <= radius * radius)
            Begin(manager);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (useHoldPosition)
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireSphere(holdPosition, 0.3f);
            Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(startPosition, holdArriveRadius);
            return;
        }

        if (triggerPoint == null)
            return;
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
        Gizmos.DrawWireSphere(triggerPoint.position, triggerRadius);
    }
#endif

    private bool IsMainHallQuestActive(out QuestManager manager)
    {
        manager = QuestManager.instance;
        return manager != null && mainHallQuest != null && manager.steps != null &&
               manager.currentStep >= 0 && manager.currentStep < manager.steps.Count &&
               manager.steps[manager.currentStep] == mainHallQuest;
    }

    private void Begin(QuestManager manager)
    {
        hasStarted = true;
        StartCoroutine(PlaySequence(manager));
    }

    private IEnumerator PlaySequence(QuestManager manager)
    {
        if (!manager.ReportSignal(mainHallQuest))
            yield break;

        if (deathCutscene != null)
        {
            if (useHoldPosition)
                yield return deathCutscene.PlayRoutineAt(holdPosition);
            else
                yield return deathCutscene.PlayRoutine(holdPlayerAtPoint ? triggerPoint : null);
        }
        else
            yield return PlayLastWords();

        EnemyUnlock.Unlock();

        if (manager != null && findButlerQuest != null && manager.steps != null &&
            manager.currentStep < manager.steps.Count && manager.steps[manager.currentStep] == findButlerQuest)
            manager.ReportSignal(findButlerQuest);
    }

    private IEnumerator PlayLastWords()
    {
        GameObject butler = null;
        if (butlerPrefab != null && butlerSpawnPoint != null)
        {
            butler = Instantiate(butlerPrefab, butlerSpawnPoint.position, butlerSpawnPoint.rotation);
            Rigidbody2D body = butler.GetComponent<Rigidbody2D>();
            if (body != null)
                body.simulated = false;
        }

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null && butlerLastWords != null)
        {
            yield return talkManager.ShowTalkRoutine(butlerLastWords, true);
            yield return talkManager.WaitForNextLine(deathDelayAfterLine);
            talkManager.CloseTalk();
        }

        if (butler != null)
            Destroy(butler);
    }
}
