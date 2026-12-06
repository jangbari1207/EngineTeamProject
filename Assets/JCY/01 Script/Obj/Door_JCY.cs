using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class Door_JCY : MonoBehaviour , IObject_JCY , IObjectDescription_JCY , ISaveable_JCY
{
    [Header("세이브")]
    [Tooltip("문마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    [Header("이동 (도착 문 / 카메라)")]
    [SerializeField] private Door_JCY _endDoor;
    public Transform _doorTfm;
    public BoxCollider2D _collider2D;
    [SerializeField] private CinemachineConfiner2D _camera;

    [Header("양방향 문")]
    [SerializeField] private bool two_Way;
    [Tooltip("체크: 좌우 이동 / 해제: 상하 이동")]
    [SerializeField] private bool x;
    [SerializeField] private float _offset = 5f;

    [Header("잠금")]
    public bool _isKey = false;
    [SerializeField] private DoorKnob _knob;
    [Tooltip("체크: 이 문으로 지나가면 연결된 도착 문(_endDoor)의 잠금이 풀린다.\n반대쪽 문은 잠가 두고, 이쪽(안쪽) 문에 체크하면 '안에서만 열 수 있는 문'이 된다")]
    [SerializeField] private bool _unlockEndDoorOnUse;

    [Header("일방통행 (이 문에서 먼저 지나가야 반대쪽 문이 열림)")]
    [Tooltip("체크: 이 문으로 한 번 지나가기 전까지 연결된 도착 문(_endDoor)에서는 열 수 없다.\n이 문(출발 문)에만 체크하면 된다")]
    [SerializeField] private bool _oneWayStart;
    [Tooltip("반대쪽 문에서 막혔을 때 대사. 비우면 기본 대사(필리아 - 이 문은 이쪽에선 못 열 거 같아)")]
    [SerializeField] private TalkTextSO oneWayBlockedTalkText;
    private bool _oneWayPassed;
    private const string OneWayBlockedDialogue = "이 문은 이쪽에선 못 열 거 같아";

    [Header("열쇠 아이템 (넣으면 열쇠가 있어야 열림)")]
    [Tooltip("인벤토리에 이 아이템이 있으면 1개 소모하고 문이 열린다")]
    [SerializeField] private ItemSO _keyItem;
    [Tooltip("비워두면 기본 대사(필리아 - 이 문은 잠겨있는 것 같아)가 나온다")]
    [SerializeField] private TalkTextSO noKeyTalkText;
    private bool _keyUnlocked;
    private const string LockedSpeakerName = TalkManager.PlayerName;
    private const string LockedDialogue = "이 문은 잠겨있는 것 같아";

    [Header("비밀번호")]
    [SerializeField] private bool _isPassword;
    [Tooltip("이 문의 비밀번호. 비워두면 비밀번호 UI에 적힌 기본 비밀번호를 쓴다")]
    [SerializeField] private string _password;
    [SerializeField] private bool _passwordUnlocked;
    [SerializeField] private PasswordDoorUI passwordDoorUI;

    [Header("퀘스트 / 대화")]
    [SerializeField] private QuestStepData questStepOnUse;
    [SerializeField] private QuestStepData minimumQuestForTalk;
    [SerializeField] private TalkTextSO talkTextOnUse;
    [SerializeField] private TalkTextSO followupTalkTextOnUse;
    [SerializeField] private TalkTextSO lockedTalkText;

    [Header("특정 퀘스트 동안 임시로 잠김")]
    [Tooltip("지금 진행 중인 퀘스트가 이 목록에 있으면 잠긴 문처럼 열리지 않는다. 퀘스트가 넘어가면 다시 열린다.\n연결된 도착 문(_endDoor)에 넣어도 이 문까지 같이 잠긴다")]
    [SerializeField] private QuestStepData[] tempLockQuests;
    [Tooltip("이 목록의 퀘스트를 끝낼 때까지 잠긴다 (그 퀘스트 전에도, 진행 중에도). 끝나면 열린다")]
    [SerializeField] private QuestStepData[] lockUntilDoneQuests;
    [Tooltip("임시로 잠겼을 때 대사. 비우면 기본 대사(필리아 - 이 문은 잠겨있는 것 같아)")]
    [SerializeField] private TalkTextSO tempLockTalkText;

    [Header("설명")]
    [SerializeField] private ObjectDescriptionSO objectInfo;

    [Header("사운드 (SoundLibrary에 등록된 이름표)")]
    [SerializeField] private SoundId _openSound = SoundId.DoorOpen;
    [SerializeField] private SoundId _lockedSound = SoundId.DoorLocked;
    [Tooltip("열쇠 아이템으로 잠금을 풀 때. 끝난 뒤에 문 열리는 소리가 이어서 난다")]
    [SerializeField] private SoundId _unlockSound = SoundId.DoorUnlock;

    // 잠금 해제 소리가 끝나는 시각(unscaled). 그 전에 문이 열리면 열리는 소리를 이 시각까지 미룬다
    private float _openSoundDelayUntil;

    public static float _time;

    // 문을 지난 뒤 다음 문을 쓸 수 있을 때까지 (초)
    private const float ChaseDoorCooldown = 3f;   // 추격 중
    private const float NormalDoorCooldown = 0.5f; // 평소
    // 3층 씬(이름에 이 글자가 들어간 씬)에서는 추격 중 쿨타임을 이 값으로 나눈다
    private const string ThirdFloorSceneKeyword = "Third_Floor";
    private const float ThirdFloorChaseCooldownDivisor = 3f;

    private bool hasPlayedUseDialogue;
    private bool isPlayingUnlockDialogue;

    /// <summary>문에 정한 비밀번호 (비어 있으면 비밀번호 UI의 기본값 사용)</summary>
    public string Password => _password != null ? _password.Trim() : string.Empty;

    public void SetLocked(bool locked)
    {
        _isKey = locked;
    }

    /// <summary>아직 잠겨 있는지 (잠금 / 열쇠 아이템 / 비밀번호 중 하나라도 남았으면 true)</summary>
    public bool IsLocked =>
        _isKey ||
        (_keyItem != null && !_keyUnlocked) ||
        (_isPassword && !_passwordUnlocked);

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (Time.time < _time)
        {
            return;
        }

        if (TryBlockOneWay())
            return;

        if (TryTempLockForCurrentQuest())
            return;

        if (_keyItem != null && !_keyUnlocked && !TryUnlockWithKeyItem())
            return;

        if (_isPassword && !_passwordUnlocked)
        {
            if (passwordDoorUI != null)
                passwordDoorUI.Open(this, player, fadePanelJcy);
            else
                Debug.LogError($"{name}: 비밀번호 UI가 연결되지 않았습니다.", this);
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
                PlayLockedSound();

                // 손잡이 퍼즐은 잠금을 푸는 수단이라 그대로 열고, 그 외엔 설명을 우선 띄운다
                if (_knob != null)
                    _knob.Open();
                else if (TryShowLockedDescription())
                {
                    // 설명 출력으로 끝
                }
                else if (lockedTalkText != null && TalkManager.Instance != null)
                    TalkManager.Instance.ShowTalk(lockedTalkText);
                else if (TalkManager.Instance != null)
                    TalkManager.Instance.ShowTalk(LockedSpeakerName, LockedDialogue);
                else
                    Debug.Log("열쇠필요");

                return;
            }
        }

        PlayOpenSound();

        // 일방통행 출발 문으로 지나갔으면 이제 반대쪽 문에서도 올 수 있다
        if (_oneWayStart)
            _oneWayPassed = true;

        // 안쪽에서 열었으면 반대쪽 문도 열어 둔다
        if (_unlockEndDoorOnUse && _endDoor != null)
            _endDoor.UnlockFromOtherSide();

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
                ButlerTrailFollow_JCY.FindActive()?.WarpTo(player.transform.position);
            }
        }
        else
        {
            Transform exitTransform = _endDoor != null ? _endDoor._doorTfm : _doorTfm;
            if (exitTransform == null)
            {
                Debug.LogError($"{name}: 이동할 문 위치(endPos)가 연결되지 않았습니다.", this);
                return;
            }

            player.transform.position = exitTransform.position;
            if (_endDoor != null && _endDoor._collider2D != null && _camera != null)
                _camera.BoundingShape2D = _endDoor._collider2D;

            Helper butlerHelper = FindFirstObjectByType<Helper>();
            if (butlerHelper != null && butlerHelper.enabled)
                butlerHelper.transform.position = exitTransform.position;
            ButlerTrailFollow_JCY.FindActive()?.WarpTo(exitTransform.position);
        }

        
       
      

        if (questStepOnUse != null && QuestManager.instance != null)
            QuestManager.instance.ReportSignal(questStepOnUse);
        TryShowUseDialogue();

        if (GameManager.Instance._enemyManager._isChase)
        {
            _time = Time.time + GetChaseDoorCooldown();
            Transform chaseDestination = _endDoor != null ? _endDoor._doorTfm : _doorTfm;
            if (chaseDestination != null)
                GameManager.Instance._enemyManager.PlayerMove(chaseDestination);
        }
        else
        {
             _time = Time.time + NormalDoorCooldown;
        }
    }

    // 추격 중 문 쿨타임. 3층이면 3초 / 3 = 1초
    private float GetChaseDoorCooldown()
    {
        string sceneName = gameObject.scene.name;
        bool isThirdFloor = !string.IsNullOrEmpty(sceneName) && sceneName.Contains(ThirdFloorSceneKeyword);
        return isThirdFloor ? ChaseDoorCooldown / ThirdFloorChaseCooldownDivisor : ChaseDoorCooldown;
    }

    public void UnlockWithPassword(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        _passwordUnlocked = true;
        _isKey = false;
        Interaction(player, fadePanelJcy);
    }

    // 인벤토리에 열쇠가 있으면 1개 소모하고 잠금 해제. 없으면 false.
    private bool TryUnlockWithKeyItem()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || !inventory.HasItem(_keyItem))
        {
            PlayLockedSound();

            if (TryShowLockedDescription())
                return false;

            if (TalkManager.Instance == null)
            {
                Debug.Log($"{name}: 열쇠({_keyItem.itemName})가 필요합니다.", this);
                return false;
            }

            if (noKeyTalkText != null)
                TalkManager.Instance.ShowTalk(noKeyTalkText);
            else
                TalkManager.Instance.ShowTalk(LockedSpeakerName, LockedDialogue);
            return false;
        }

        inventory.UseItem(_keyItem);
        UnlockByKey();
        PlayUnlockSound();

        // 연결된 도착 문이 같은 열쇠를 쓰면 함께 열어서 열쇠가 두 번 소모되지 않게 한다
        if (_endDoor != null && _endDoor._keyItem == _keyItem)
            _endDoor.UnlockByKey();

        return true;
    }

    private void UnlockByKey()
    {
        _keyUnlocked = true;
        _isKey = false;
    }

    /// <summary>반대쪽(연결된 문)에서 열었을 때 잠금·열쇠·비밀번호를 모두 푼다. 퀘스트 임시 잠금은 그대로 둔다</summary>
    public void UnlockFromOtherSide()
    {
        _isKey = false;
        _keyUnlocked = true;
        _passwordUnlocked = true;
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

    /// <summary>지금 퀘스트 때문에 임시로 잠겨 있는지 (이 문 또는 연결된 도착 문의 목록 기준)</summary>
    public bool IsTempLocked =>
        OwnTempLocked || (_endDoor != null && _endDoor.OwnTempLocked);

    // 이 문 자신의 목록만 본 임시 잠금
    private bool OwnTempLocked => IsCurrentQuestIn(tempLockQuests) || IsNotDoneYet(lockUntilDoneQuests);

    // 목록 중 하나라도 아직 끝나지 않았으면 true (퀘스트가 단계 목록에 없으면 무시)
    private static bool IsNotDoneYet(QuestStepData[] quests)
    {
        if (quests == null || quests.Length == 0)
            return false;

        QuestManager manager = QuestManager.instance;
        if (manager == null || manager.steps == null)
            return false;

        foreach (QuestStepData quest in quests)
        {
            if (quest == null)
                continue;

            int index = manager.steps.IndexOf(quest);
            if (index >= 0 && manager.currentStep <= index)
                return true;
        }
        return false;
    }

    private static bool IsCurrentQuestIn(QuestStepData[] quests)
    {
        if (quests == null || quests.Length == 0)
            return false;

        QuestManager manager = QuestManager.instance;
        if (manager == null || manager.steps == null ||
            manager.currentStep < 0 || manager.currentStep >= manager.steps.Count)
            return false;

        QuestStepData current = manager.steps[manager.currentStep];
        if (current == null)
            return false;

        foreach (QuestStepData quest in quests)
            if (quest == current)
                return true;
        return false;
    }

    // 임시 잠금 퀘스트 중이면 잠긴 문처럼 소리와 대사만 내고 열지 않는다
    private bool TryTempLockForCurrentQuest()
    {
        if (!IsTempLocked)
            return false;

        PlayLockedSound();

        TalkTextSO talk = tempLockTalkText;
        if (talk == null && _endDoor != null && _endDoor.OwnTempLocked)
            talk = _endDoor.tempLockTalkText;

        if (TalkManager.Instance != null)
        {
            if (talk != null)
                TalkManager.Instance.ShowTalk(talk);
            else
                TalkManager.Instance.ShowTalk(LockedSpeakerName, LockedDialogue);
        }
        return true;
    }

    // 연결된 문이 일방통행 출발 문인데 아직 그쪽으로 지나가지 않았으면 막는다
    private bool TryBlockOneWay()
    {
        if (_endDoor == null || !_endDoor._oneWayStart || _endDoor._oneWayPassed)
            return false;

        PlayLockedSound();

        TalkTextSO talk = oneWayBlockedTalkText != null ? oneWayBlockedTalkText : _endDoor.oneWayBlockedTalkText;
        if (TalkManager.Instance != null)
        {
            if (talk != null)
                TalkManager.Instance.ShowTalk(talk);
            else
                TalkManager.Instance.ShowTalk(LockedSpeakerName, OneWayBlockedDialogue);
        }
        else
        {
            Debug.Log($"{name}: {OneWayBlockedDialogue}", this);
        }
        return true;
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
        if (objectInfo != null && TalkManager.Instance != null)
            TalkManager.Instance.ShowObjectInfo(objectInfo.objectName, objectInfo.description);
    }

    // 잠긴 문을 상호작용했을 때 독백(ItemTalk_JCY)이나 설명(objectInfo)이 있으면 잠김 대사 대신 그것을 띄운다
    private bool TryShowLockedDescription()
    {
        if (TryGetComponent(out ItemTalk_JCY itemTalk) && itemTalk.TryShow())
            return true;

        if (objectInfo == null || TalkManager.Instance == null)
            return false;

        ShowDescription();
        return true;
    }

    // ───────── 사운드 ─────────
    private void PlayOpenSound()
    {
        float wait = _openSoundDelayUntil - Time.unscaledTime;
        if (wait > 0f && isActiveAndEnabled)
            StartCoroutine(PlaySoundAfter(wait, _openSound));
        else
            PlaySound(_openSound);
    }

    private void PlayLockedSound()
    {
        PlaySound(_lockedSound);
    }

    private void PlayUnlockSound()
    {
        AudioSource source = PlaySound(_unlockSound);
        if (source != null && source.clip != null)
            _openSoundDelayUntil = Time.unscaledTime + source.clip.length / Mathf.Max(0.01f, Mathf.Abs(source.pitch));
    }

    private IEnumerator PlaySoundAfter(float delay, SoundId id)
    {
        yield return new WaitForSecondsRealtime(delay);
        PlaySound(id);
    }

    private static AudioSource PlaySound(SoundId id)
    {
        if (id != SoundId.None && SoundManager.Instance != null)
            return SoundManager.Instance.PlaySFX(id);
        return null;
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new DoorSaveData_JCY
        {
            isLocked = _isKey,
            keyUnlocked = _keyUnlocked,
            passwordUnlocked = _passwordUnlocked,
            hasPlayedUseDialogue = hasPlayedUseDialogue,
            oneWayPassed = _oneWayPassed
        });
    }

    public void RestoreState(string json)
    {
        DoorSaveData_JCY data = JsonUtility.FromJson<DoorSaveData_JCY>(json);
        _isKey = data.isLocked;
        _keyUnlocked = data.keyUnlocked;
        _passwordUnlocked = data.passwordUnlocked;
        hasPlayedUseDialogue = data.hasPlayedUseDialogue;
        _oneWayPassed = data.oneWayPassed;
        isPlayingUnlockDialogue = false;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}
