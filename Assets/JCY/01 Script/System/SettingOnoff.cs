using UnityEngine;
using UnityEngine.InputSystem;

public class SettingOnoff : MonoBehaviour
{
    public GameObject panel;
    public bool on = false;

    // 설정창이 열려 있는지 (TalkManager 가 대사 끝날 때 시간을 되돌려도 되는지 확인용)
    public static bool AnyOn { get; private set; }

    void Start()
    {
        panel.SetActive(false);
        on = false;
        AnyOn = false;
    }

    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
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
