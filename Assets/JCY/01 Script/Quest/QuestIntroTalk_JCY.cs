using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 퀘스트를 띄우기 전 독백. "숨김 단계"(content 가 빈 단계)에 붙여서 쓴다.
/// 숨김 단계가 진행 중일 때 시작 조건을 만족하면 독백을 보여 주고, 끝나면 그 단계를 완료해 다음 퀘스트가 화면에 뜬다.
/// 예) 미술관 입구 트리거 → "이 초상화 6점 중에 가짜가…" → "미술관에서 가짜 초상화를 찾아내자"
/// </summary>
public class QuestIntroTalk_JCY : MonoBehaviour
{
    public enum StartMode
    {
        [Tooltip("플레이어가 이 오브젝트의 트리거 콜라이더 안에 있으면")]
        TriggerEnter,
        [Tooltip("이 단계가 시작되자마자 (앞 단계를 끝낸 직후)")]
        OnStepActive,
        [Tooltip("다른 스크립트·애니메이션·UnityEvent 에서 Play() 를 부를 때")]
        Manual
    }

    [Tooltip("이 독백이 끝나면 완료할 (숨김) 단계")]
    [SerializeField] private QuestStepData introStep;
    [SerializeField] private StartMode startMode = StartMode.TriggerEnter;
    [Tooltip("퀘스트 시작 대사 표(QuestStartTalkData)에 이 단계 대사가 없을 때만 쓰는 독백 (표가 우선)")]
    [SerializeField] private TalkTextSO[] lines;
    [SerializeField, Min(0f)] private float delayBetweenLines = 3f;
    [Tooltip("다른 대사창이 닫히길 기다리는 최대 시간(초)")]
    [SerializeField, Min(0f)] private float maxWaitOtherTalk = 5f;
    [SerializeField] private string actorTag = "Player";

    private bool playerInRange;
    private bool playing;

    /// <summary>이 독백이 맡은 (숨김) 단계</summary>
    public QuestStepData IntroStep => introStep;

    private void Update()
    {
        if (playing || !QuestStepUtil_JCY.IsCurrent(introStep))
            return;

        if (startMode == StartMode.OnStepActive ||
            (startMode == StartMode.TriggerEnter && playerInRange))
            Play();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(actorTag))
            playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag(actorTag))
            playerInRange = false;
    }

    /// <summary>독백을 시작한다. 연결된 단계가 진행 중이 아니면 무시</summary>
    public void Play()
    {
        if (playing || !QuestStepUtil_JCY.IsCurrent(introStep))
            return;

        playing = true;
        StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        TalkManager talkManager = TalkManager.Instance;
        List<TalkTextSO> talks = GetTalks();

        if (talkManager != null && talks.Count > 0)
        {
            // 다른 대사·선택지·멈춤이 끝날 때까지 잠깐 기다린다 (대화를 덮어쓰지 않게)
            float waited = 0f;
            while ((talkManager._isDisplay || talkManager.IsSelecting || Time.timeScale == 0f) &&
                   waited < maxWaitOtherTalk)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return QuestStartTalkPlayer_JCY.PlayTalks(talkManager, talks, delayBetweenLines);
        }

        QuestStepUtil_JCY.Complete(introStep);
        playing = false;
    }

    // 퀘스트 시작 대사 표에 이 단계 대사가 있으면 그걸, 없으면 Lines 칸을 쓴다
    private List<TalkTextSO> GetTalks()
    {
        QuestStartTalkSO_JCY data = QuestStartTalkSO_JCY.Default;
        if (data != null && data.TryGetTalks(introStep, out List<TalkTextSO> fromTable))
            return fromTable;

        List<TalkTextSO> result = new List<TalkTextSO>();
        if (lines != null)
        {
            foreach (TalkTextSO line in lines)
                if (line != null)
                    result.Add(line);
        }
        return result;
    }
}
