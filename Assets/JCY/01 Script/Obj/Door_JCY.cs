using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class Door_JCY : MonoBehaviour , IObject_JCY , IObjectDescription_JCY
{
    [SerializeField] private Door_JCY _endDoor;
    [SerializeField] private CinemachineConfiner2D _camera;
    public BoxCollider2D _collider2D;
    public Transform _doorTfm;
    public static float _time;
    public bool _isKey = false;
    [SerializeField] private QuestStepData questStepOnUse;
    [SerializeField] private TalkTextSO talkTextOnUse;
    [SerializeField] private TalkTextSO followupTalkTextOnUse;
    [SerializeField] private QuestStepData minimumQuestForTalk;
    [SerializeField] private TalkTextSO lockedTalkText;
    private bool hasPlayedUseDialogue;
    private bool isPlayingUnlockDialogue;
    [SerializeField] private DoorKnob _knob;
    [SerializeField] private ObjectDescriptionSO objectInfo;
    [SerializeField] private bool two_Way;
    [SerializeField] private bool x;
    [SerializeField] private float _offset = 5f; 
    public void SetLocked(bool locked)
    {
        _isKey = locked;
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (Time.time < _time)
        {
            return;
        }

        if (_isKey)
        {
            if (isPlayingUnlockDialogue)
                return;

            if (CanUnlockForCurrentQuest() && talkTextOnUse != null && TalkManager.Instance != null)
            {
                isPlayingUnlockDialogue = true;
                hasPlayedUseDialogue = true;
                StartCoroutine(ShowUnlockDialogueThenOpen(player, fadePanelJcy));
                return;
            }
            else if (CanUnlockForCurrentQuest())
            {
                _isKey = false;
            }
            else
            {
                if (lockedTalkText != null && TalkManager.Instance != null)
                    TalkManager.Instance.ShowTalk(lockedTalkText);
                else if (_knob != null)
                    _knob.Open();
                else
                    Debug.Log("열쇠필요");

                return;
            }
        }

        if (fadePanelJcy != null)
        {
            fadePanelJcy.Fade();
        }
        
        if (two_Way)
        {
            Transform doorTfm = gameObject.transform;
            Transform pivot = doorTfm.parent != null ? doorTfm.parent : doorTfm;   // 부모가 없으면 문 자신을 기준으로
            Vector3 doorPos = pivot.position;
            Vector3 playerPos = player.transform.position;

            if (x)
            {
                // 좌우: 플레이어가 기준의 오른쪽이면 왼쪽으로, 왼쪽이면 오른쪽으로
                float side = playerPos.x > doorPos.x ? -1f : 1f;
                player.transform.position = new Vector3(doorPos.x + side * _offset, doorPos.y, playerPos.z);
            }
            else
            {
                // 상하: 플레이어가 기준의 위쪽이면 아래로, 아래쪽이면 위로
                float side = playerPos.y > doorPos.y ? -1f : 1f;
                player.transform.position = new Vector3(doorPos.x, doorPos.y + side * _offset, playerPos.z);
                
                Helper butlerHelper = FindFirstObjectByType<Helper>();
                if (butlerHelper != null && butlerHelper.enabled)
                    butlerHelper.transform.position = player.transform.position;
            }
        }
        else
        {
            player.transform.position = _endDoor._doorTfm.position;
            if (_endDoor._collider2D != null && _camera != null)
            {
                _camera.BoundingShape2D = _endDoor._collider2D;
            }
            Helper butlerHelper = FindFirstObjectByType<Helper>();
            if (butlerHelper != null && butlerHelper.enabled)
                butlerHelper.transform.position = _endDoor._doorTfm.position;
        }

        
       
      

        if (questStepOnUse != null && QuestManager.instance != null)
            QuestManager.instance.ReportSignal(questStepOnUse);
        TryShowUseDialogue();
        //문 열리는 사운드 출력
        //이동
       
        if (GameManager.Instance._enemyManager._isChase)
        {
            _time = Time.time + 3f;
            GameManager.Instance._enemyManager.PlayerMove(_endDoor._doorTfm);
        }
        else
        {
             _time = Time.time + 0.5f;
        }
    }

    private void TryShowUseDialogue()
    {
        if (hasPlayedUseDialogue || talkTextOnUse == null || minimumQuestForTalk == null ||
            QuestManager.instance == null || QuestManager.instance.steps == null)
            return;

        int minimumQuestIndex = QuestManager.instance.steps.IndexOf(minimumQuestForTalk);
        if (minimumQuestIndex < 0 || QuestManager.instance.currentStep < minimumQuestIndex)
            return;

        TalkManager talkManager = TalkManager.Instance;
        if (talkManager == null)
            return;

        hasPlayedUseDialogue = true;
        talkManager.ShowTalk(talkTextOnUse);
    }

    private bool CanUnlockForCurrentQuest()
    {
        if (minimumQuestForTalk == null || QuestManager.instance == null ||
            QuestManager.instance.steps == null)
            return false;

        int unlockQuestIndex = QuestManager.instance.steps.IndexOf(minimumQuestForTalk);
        return unlockQuestIndex >= 0 && QuestManager.instance.currentStep >= unlockQuestIndex;
    }

    private IEnumerator ShowUnlockDialogueThenOpen(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy)
    {
        TalkManager talkManager = TalkManager.Instance;
        if (talkManager != null && talkTextOnUse != null)
        {
            yield return PlayUseDialogueLine(talkManager, talkTextOnUse);
            yield return PlayUseDialogueLine(talkManager, followupTalkTextOnUse);
        }

        _isKey = false;
        isPlayingUnlockDialogue = false;
        Interaction(player, fadePanelJcy);
    }

    private IEnumerator PlayUseDialogueLine(TalkManager talkManager, TalkTextSO dialogueLine)
    {
        if (talkManager == null || dialogueLine == null)
            yield break;

        yield return talkManager.ShowTalkRoutine(dialogueLine);
        yield return talkManager.WaitForNextLine(1.5f);
        talkManager.CloseTalk();
    }

    public void ShowDescription()
    {
        TalkManager.Instance.ShowObjectInfo(objectInfo.objectName, objectInfo.description);
    }
}
