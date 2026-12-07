using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SettingOnoff : MonoBehaviour
{
    public GameObject panel;
    public bool on = false;

    // 설정창이 열려 있는지 (TalkManager 가 대사 끝날 때 시간을 되돌려도 되는지 확인용)
    public static bool AnyOn { get; private set; }

    [Tooltip("설정창 캔버스의 Sorting Order (설정창 700 < 세이브창 800 < 대사창 900)")]
    [SerializeField] private int canvasSortingOrder = 700;

    [Tooltip("설정창의 '타이틀' 버튼 (메뉴 씬에서는 숨김)")]
    [SerializeField] private GameObject titleButton;
    [Tooltip("설정창의 Save 버튼 (타이틀 버튼이 숨으면 가운데로 옮김)")]
    [SerializeField] private RectTransform saveButton;

    [Tooltip("메뉴 씬들(타이틀 등): 여기서는 Esc 로 설정창이 열리지 않고, 설정창을 열어도 게임 시간을 멈추지 않는다")]
    [SerializeField] private string[] menuScenes = { "Intro" };

    // 지금 씬이 타이틀 같은 메뉴 씬인지
    private bool InMenuScene
    {
        get
        {
            string current = SceneManager.GetActiveScene().name;
            foreach (string s in menuScenes)
                if (s == current) return true;
            return false;
        }
    }

    void Start()
    {
        Canvas canvas = GetComponentInParent<Canvas>(true);
        if (canvas == null && panel != null)
            canvas = panel.GetComponentInParent<Canvas>(true);
        if (canvas != null)
            canvas.rootCanvas.sortingOrder = canvasSortingOrder;

        panel.SetActive(false);
        on = false;
        AnyOn = false;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // 이 캔버스는 SoundManager 와 같은 오브젝트라 씬이 바뀌어도 파괴되지 않고 따라간다.
    // 설정창을 연 채로 씬을 옮기면(타이틀로 버튼 등) 다음 씬에서도 열린 채 + 시간이 멈춘 채로 남으므로, 씬이 바뀔 때마다 닫는다.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            Close();
    }

    // 설정창을 닫고 시간을 되돌린다
    public void Close()
    {
        on = false;
        AnyOn = false;
        Time.timeScale = 1;
        if (panel != null)
            panel.SetActive(false);
    }

    // 설정창의 '타이틀' 버튼용: 설정창을 닫고 타이틀(Intro) 씬으로 이동
    public void GoTitle()
    {
        if (SceneFader.IsFading) return;
        Close();
        if (SceneMoveManager.Instance != null)
            SceneMoveManager.Instance.MoveSceneFade(0);   // Build Settings 0번 = Intro (페이드)
        else
            SceneFader.Load(0);
    }

    void Update()
    {
        // 세이브창이 열려 있으면 Esc 는 세이브창 닫기에 쓴다
        // 타이틀 같은 메뉴 씬에서는 Esc 로 열지 않는다 (Setting 버튼으로만 연다)
        if (InMenuScene && !on)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame && !SaveMenuUI_JCY.BlocksEscape)
        {
            Set();
        }
    }

    public void Set()
    {
        on = !on;
        AnyOn = on;
        // 인게임에서만 게임을 멈춘다 (타이틀에서는 인트로 애니메이션·BGM 이 계속 흐르게)
        Time.timeScale = (on && !InMenuScene) ? 0 : 1;
        if (on) RefreshButtons();
        panel.SetActive(on);
    }

    // 메뉴 씬(Intro)에서는 타이틀 버튼을 숨기고 Save 를 가운데로, 인게임에서는 둘을 나란히
    private void RefreshButtons()
    {
        bool menu = InMenuScene;
        if (titleButton != null) titleButton.SetActive(!menu);
        if (saveButton != null)
        {
            Vector2 p = saveButton.anchoredPosition;
            p.x = (menu || titleButton == null) ? 0f : -180f;
            saveButton.anchoredPosition = p;
        }
    }

    void OnDestroy()
    {
        if (on)
            AnyOn = false;
    }
}
