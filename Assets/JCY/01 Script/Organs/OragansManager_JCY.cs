using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class OragansManager_JCY : MonoBehaviour
{
    public Hart_JCY _hart;
    public Eye_JCY _eye;
    [SerializeField] private Leg_JCY _leg;

    [Header("눈 변형 해금")]
    [Tooltip("이 노트를 읽어야 눈 변형(Q)을 쓸 수 있다. 비우면 처음부터 쓸 수 있다")]
    [SerializeField] private LetterItemSO_JCY eyeUnlockNote;
    [Tooltip("눈 변형이 해금될 때 같이 켜지는 오브젝트 (기력 HUD 등). 해금 전에는 꺼 둔다")]
    [SerializeField] private GameObject[] showOnEyeUnlock;
    [Tooltip("켜 두면 이 씬에서는 눈을 쓸 수 없다 (3층처럼 눈이 다리로 바뀐 씬)")]
    [SerializeField] private bool eyeDisabled;

    [Header("다리 변형 해금 (3스테이지에 올라갈 때 UnlockLeg() 호출)")]
    [Tooltip("다리 변형이 해금될 때 같이 켜지는 오브젝트. 해금 전에는 꺼 둔다")]
    [SerializeField] private GameObject[] showOnLegUnlock;
    [Tooltip("켜 두면 이 씬은 다리를 얻은 상태로 시작한다 (3스테이지 이후 씬)")]
    [SerializeField] private bool legUnlockedAtStart;

    private bool eyeUnlocked;
    private bool legUnlocked;

    public bool EyeUnlocked => !eyeDisabled && (eyeUnlockNote == null || eyeUnlocked);
    public bool LegUnlocked => legUnlocked;
    public Leg_JCY Leg => _leg;

    // 3스테이지 진입 시 호출 (LegUnlockTrigger, UnityEvent, 다른 스크립트 어디서든)
    public void UnlockLeg()
    {
        if (legUnlocked)
            return;
        legUnlocked = true;
        Debug.Log("[OragansManager_JCY] 다리 변형 해금", this);
        RefreshUnlockObjects();
    }

    public void UnlockEye()
    {
        if (eyeUnlocked)
            return;
        eyeUnlocked = true;
        Debug.Log("[OragansManager_JCY] 눈 변형 해금", this);
        RefreshUnlockObjects();
    }

    private void Awake()
    {
        if (legUnlockedAtStart)
            legUnlocked = true;
    }

    private void Start()
    {
        RefreshUnlockObjects();
    }

    private void RefreshUnlockObjects()
    {
        SetActiveAll(showOnEyeUnlock, EyeUnlocked);
        SetActiveAll(showOnLegUnlock, LegUnlocked);
    }

    private static void SetActiveAll(GameObject[] targets, bool show)
    {
        if (targets == null)
            return;
        foreach (GameObject target in targets)
            if (target != null && target.activeSelf != show)
                target.SetActive(show);
    }

    private void OnEnable()
    {
        LetterUI_JCY.Opened += OnLetterOpened;
    }

    private void OnDisable()
    {
        LetterUI_JCY.Opened -= OnLetterOpened;
    }

    private void OnLetterOpened(LetterItemSO_JCY letter)
    {
        if (eyeUnlockNote != null && letter == eyeUnlockNote)
            UnlockEye();
    }

    private bool TryUnlockEye()
    {
        if (eyeDisabled || _eye == null)
            return false;
        if (EyeUnlocked)
            return true;
        if (ButlerDeathCutscene_JCY.AnyPlaying)
            return false;

        InventoryManager inventory = InventoryManager.instance;
        if (inventory != null && inventory.HasItem(eyeUnlockNote))
            UnlockEye();
        return eyeUnlocked;
    }

    [Header("디버그")]
    [SerializeField] private bool showStaminaDebug = true;

    private void Update()
    {
        IOrgansEffects_JCY.TickSharedStamina(Time.deltaTime);

        if (!EyeUnlocked)
            TryUnlockEye();

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.tKey.wasPressedThisFrame && _hart != null)
        {
            _hart.Deformation(1);
        }
        
        if (Keyboard.current.qKey.wasPressedThisFrame && TryUnlockEye())
        { 
            _eye.Deformation(1);
        }
    }

    private void OnGUI() //테스트용 UI
    {
        if (!showStaminaDebug)
            return;

        GUI.Label(new Rect(10, 10, 400, 22), $"공용 기력 {IOrgansEffects_JCY.SharedStamina:0.0}/{IOrgansEffects_JCY.SharedMaxStamina:0}");
        GUI.Label(new Rect(10, 30, 400, 22), Line("눈", _eye));
        GUI.Label(new Rect(10, 50, 400, 22), Line("다리", _leg));
        GUI.Label(new Rect(10, 70, 400, 22), Line("심장", _hart));
    }

    private string Line(string label, IOrgansEffects_JCY organ)
    {
        if (organ == null) return label + ": 없음";
        return $"{label}  변형 {organ.CurrentDegree}단계";
    }
}
