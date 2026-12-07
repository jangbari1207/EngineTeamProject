using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SettingOnoff : MonoBehaviour
{
    public GameObject panel;
    public bool on = false;

    public static bool AnyOn { get; private set; }

    public static SettingOnoff Current { get; private set; }

    void Awake()
    {
        if (Current == null)
            Current = this;
    }

    [Tooltip("설정창 캔버스의 Sorting Order (설정창 700 < 세이브창 800 < 대사창 900)")]
    [SerializeField] private int canvasSortingOrder = 700;

    [Tooltip("설정창의 '타이틀' 버튼 (메뉴 씬에서는 숨김)")]
    [SerializeField] private GameObject titleButton;
    [Tooltip("설정창의 Save 버튼 (타이틀 버튼이 숨으면 가운데로 옮김)")]
    [SerializeField] private RectTransform saveButton;

    [Tooltip("메뉴 씬들(타이틀 등): 여기서는 Esc 로 설정창이 열리지 않고, 설정창을 열어도 게임 시간을 멈추지 않는다")]
    [SerializeField] private string[] menuScenes = { "Intro" };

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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            Close();
    }

    public void Close()
    {
        on = false;
        AnyOn = false;
        Time.timeScale = 1;
        if (panel != null)
            panel.SetActive(false);
    }

    public void GoTitle()
    {
        if (SceneFader.IsFading) return;
        Close();
        if (SceneMoveManager.Instance != null)
            SceneMoveManager.Instance.MoveSceneFade(0);
        else
            SceneFader.Load(0);
    }

    void Update()
    {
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
        Time.timeScale = (on && !InMenuScene) ? 0 : 1;
        if (on) RefreshButtons();
        panel.SetActive(on);
    }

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
        if (Current == this)
            Current = null;
        if (on)
            AnyOn = false;
    }
}
