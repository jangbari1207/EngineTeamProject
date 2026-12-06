using UnityEngine;

public class MangoneGyeong : MonoBehaviour , IObject_JCY
{
    [SerializeField] private GameObject panel;
    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        panel.SetActive(!panel.activeInHierarchy);
        Time.timeScale = panel.activeInHierarchy ? 0 : 1;
    }
}
