using UnityEngine;
using UnityEngine.InputSystem;

public class SettingOnoff : MonoBehaviour
{
    public GameObject panel;
    public bool on = false;
    void Start()
    {
        panel.SetActive(false);
        on = false;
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
        Time.timeScale = on ? 0 : 1;
        panel.SetActive(on);
    }
}
