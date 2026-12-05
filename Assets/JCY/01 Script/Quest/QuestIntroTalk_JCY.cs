using System.Collections;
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
    [Tooltip("순서대로 보여 줄 독백")]
    [SerializeField] private TalkTextSO[] lines;
    [SerializeField, Min(0f)] private float delayBetweenLines = 3f;
    [Tooltip("다른 대사창이 닫히길 기다리는 최대 시간(초)")]
    [SerializeField, Min(0f)] private float maxWaitOtherTalk = 5f;
    [SerializeField] private string actorTag = "Player";

    private bool playerInRange;
    private bool playing;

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

        if (talkManager != null && lines != null && lines.Length > 0)
        {
            // 다른 대사·선택지·멈춤이 끝날 때까지 잠깐 기다린다 (대화를 덮어쓰지 않게)
            float waited = 0f;
            while ((talkManager._isDisplay || talkManager.IsSelecting || Time.timeScale == 0f) &&
                   waited < maxWaitOtherTalk)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            int last = LastLineIndex();
            for (int i = 0; i <= last; i++)
            {
                if (lines[i] == null)
                    continue;

                bool isLastLine = i == last;
                yield return talkManager.ShowTalkRoutine(lines[i], isLastLine);

                if (!isLastLine)
                    yield return talkManager.WaitForNextLine(delayBetweenLines);
            }

            yield return talkManager.WaitForNextLine(1.5f);
            talkManager.CloseTalk();
        }

        QuestStepUtil_JCY.Complete(introStep);
        playing = false;
    }

    private int LastLineIndex()
    {
        for (int i = lines.Length - 1; i >= 0; i--)
            if (lines[i] != null)
                return i;
        return -1;
    }
}
