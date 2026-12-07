using System.Collections;
using UnityEngine;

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
