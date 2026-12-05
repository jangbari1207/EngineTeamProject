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

    private bool hasStarted;
    private Transform playerTransform;

    private void OnTriggerStay2D(Collider2D other)
    {
        if (hasStarted || triggerPoint != null || !other.CompareTag("Player"))
            return;

        if (IsMainHallQuestActive(out QuestManager manager))
            Begin(manager);
    }

    private void Update()
    {
        if (hasStarted || triggerPoint == null || !IsMainHallQuestActive(out QuestManager manager))
            return;

        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;
            playerTransform = player.transform;
        }

        Vector2 offset = playerTransform.position - triggerPoint.position;
        if (offset.sqrMagnitude <= triggerRadius * triggerRadius)
            Begin(manager);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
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
            yield return deathCutscene.PlayRoutine(holdPlayerAtPoint ? triggerPoint : null);
        else
            yield return PlayLastWords();

        if (manager != null && findButlerQuest != null && manager.steps != null &&
            manager.currentStep < manager.steps.Count && manager.steps[manager.currentStep] == findButlerQuest)
            manager.ReportSignal(findButlerQuest);
    }

    // 컷신을 넣지 않았을 때 쓰는 기존 연출: 집사를 세우고 유언 한 줄 뒤 사라짐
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
