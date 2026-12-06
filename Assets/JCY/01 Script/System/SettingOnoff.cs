using UnityEngine;
using UnityEngine.InputSystem;

public class SettingOnoff : MonoBehaviour
{
    public GameObject panel;
    public bool on = false;

    // 설정창이 열려 있는지 (TalkManager 가 대사 끝날 때 시간을 되돌려도 되는지 확인용)
    public static bool AnyOn { get; private set; }

    [Tooltip("설정창 캔버스의 Sorting Order (설정창 700 < 세이브창 800 < 대사창 900)")]
    [SerializeField] private int canvasSortingOrder = 700;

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

    void Update()
    {
        // 세이브창이 열려 있으면 Esc 는 세이브창 닫기에 쓴다
        if (Keyboard.current.escapeKey.wasPressedThisFrame && !SaveMenuUI_JCY.BlocksEscape)
        {
            Set();
        }
    }

    public void Set()
    {
        on = !on;
        AnyOn = on;
        Time.timeScale = on ? 0 : 1;
        panel.SetActive(on);
    }

    void OnDestroy()
    {
        if (on)
            AnyOn = false;
    }
}
