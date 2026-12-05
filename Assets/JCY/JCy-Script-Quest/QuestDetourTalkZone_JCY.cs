using System.Collections;
using UnityEngine;

/// <summary>
/// 퀘스트 예외처리 구역.
/// 지정한 퀘스트가 진행 중일 때 플레이어가 이 트리거에 들어오면 대사를 띄운다.
/// 막기 콜라이더를 넣으면 그 퀘스트 동안에는 더 나아가지 못하게 막는다.
///
/// 예) 1층 아버지 방 퀘스트(Quest_03) 중
///  - 집사의 방에 들어감 → 집사 대사 (한 번만)
///  - 창고 쪽 복도로 감  → 집사 대사 + 필리아 대사, 막기 콜라이더로 통과 불가
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class QuestDetourTalkZone_JCY : MonoBehaviour
{
    [Header("이 퀘스트가 진행 중일 때만 동작")]
    [Tooltip("지금 진행 중인 퀘스트가 이 목록에 있을 때만 대사가 나오고 길이 막힌다 (예: Quest_03)")]
    [SerializeField] private QuestStepData[] activeQuests;

    [Header("대사")]
    [Tooltip("처음 들어왔을 때 나오는 대사들 (순서대로)")]
    [SerializeField] private TalkTextSO[] dialogueLines;
    [Tooltip("두 번째부터 들어왔을 때 나오는 대사들. 비우면 위 대사를 다시 보여준다")]
    [SerializeField] private TalkTextSO[] repeatDialogueLines;
    [Tooltip("체크하면 한 번만 대사가 나온다 (집사의 방). 해제하면 들어올 때마다 나온다 (창고 복도)")]
    [SerializeField] private bool playOnlyOnce = true;
    [SerializeField, Min(0f)] private float delayBetweenLines = 3f;

    [Header("길 막기 (선택)")]
    [Tooltip("퀘스트 동안 켜 두는 벽 콜라이더 (Is Trigger 해제). 퀘스트가 넘어가면 꺼진다. 비우면 막지 않는다")]
    [SerializeField] private Collider2D blockerCollider;

    private bool hasPlayed;
    private bool isPlaying;
    private bool playerInside;

    private void Reset()
    {
        Collider2D zone = GetComponent<Collider2D>();
        if (zone != null)
            zone.isTrigger = true;
    }

    private void Update()
    {
        // 막기 벽은 해당 퀘스트 동안에만 켠다
        if (blockerCollider != null)
        {
            bool shouldBlock = IsActiveQuest();
            if (blockerCollider.enabled != shouldBlock)
                blockerCollider.enabled = shouldBlock;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = true;
        TryPlay();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // 구역 안에 서 있는 동안 퀘스트가 바뀌어 조건이 맞게 되는 경우 대비
        if (!playerInside && other.CompareTag("Player"))
        {
            playerInside = true;
            TryPlay();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerInside = false;
    }

    private void TryPlay()
    {
        if (isPlaying || !IsActiveQuest())
            return;

        if (hasPlayed && playOnlyOnce)
            return;

        TalkTextSO[] lines = hasPlayed && HasAnyLine(repeatDialogueLines)
            ? repeatDialogueLines
            : dialogueLines;

        if (!HasAnyLine(lines))
            return;

        hasPlayed = true;
        StartCoroutine(PlayDialogue(lines));
    }

    private bool IsActiveQuest()
    {
        if (activeQuests == null || activeQuests.Length == 0)
            return false;

        QuestManager manager = QuestManager.instance;
        if (manager == null || manager.steps == null ||
            manager.currentStep < 0 || manager.currentStep >= manager.steps.Count)
            return false;

        QuestStepData current = manager.steps[manager.currentStep];
        if (current == null)
            return false;

        foreach (QuestStepData quest in activeQuests)
        {
            if (quest == current)
                return true;
        }
        return false;
    }

    private IEnumerator PlayDialogue(TalkTextSO[] lines)
    {
        isPlaying = true;

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null)
        {
            // 다른 대사가 떠 있으면 끝날 때까지 잠깐 기다린다
            float waited = 0f;
            while ((talkManager._isDisplay || talkManager.IsSelecting) && waited < 5f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            for (int i = 0; i < lines.Length; i++)
            {
                TalkTextSO line = lines[i];
                if (line == null)
                    continue;

                bool isLastLine = true;
                for (int nextIndex = i + 1; nextIndex < lines.Length; nextIndex++)
                {
                    if (lines[nextIndex] != null)
                    {
                        isLastLine = false;
                        break;
                    }
                }

                yield return talkManager.ShowTalkRoutine(line, isLastLine);
                if (!isLastLine)
                    yield return talkManager.WaitForNextLine(delayBetweenLines);
            }

            yield return talkManager.WaitForNextLine(1.5f);
            if (talkManager._isDisplay)
                talkManager.CloseTalk();
        }

        isPlaying = false;
    }

    private static bool HasAnyLine(TalkTextSO[] lines)
    {
        if (lines == null)
            return false;

        foreach (TalkTextSO line in lines)
        {
            if (line != null)
                return true;
        }
        return false;
    }
}
