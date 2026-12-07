using UnityEngine;

public class SettingOpenButton : MonoBehaviour
{
    public void Toggle()
    {
        SettingOnoff s = SettingOnoff.Current;
        if (s == null)
            s = FindFirstObjectByType<SettingOnoff>();
        if (s != null)
            s.Set();
    }
}
