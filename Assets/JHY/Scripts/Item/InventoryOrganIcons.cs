using UnityEngine;
using UnityEngine.UI;

// 인벤토리 창 왼쪽의 신체 변형 아이콘 (눈 / 다리).
//  - 능력을 얻기 전에는 칸을 통째로 숨긴다.
//  - 변형 단계 0 / 1 / 2 → 그림 Lv1 / Lv2 / Lv3.
// 인벤토리 창(InventoryMenu) 안에 두면 창이 열려 있을 때만 갱신된다.
public class InventoryOrganIcons : MonoBehaviour
{
    [Header("참조 (비우면 씬에서 찾는다)")]
    [SerializeField] private OragansManager_JCY organsManager;
    [SerializeField] private Eye_JCY eye;
    [SerializeField] private Leg_JCY leg;

    [Header("눈")]
    [Tooltip("눈 칸 전체 (테두리 포함). 눈을 얻기 전에는 꺼진다")]
    [SerializeField] private GameObject eyeSlot;
    [SerializeField] private Image eyeImage;
    [Tooltip("변형 단계 0, 1, 2 순서 (Eye_Lv1, Lv2, Lv3)")]
    [SerializeField] private Sprite[] eyeSprites = new Sprite[3];

    [Header("다리")]
    [Tooltip("다리 칸 전체 (테두리 포함). 다리를 얻기 전에는 꺼진다")]
    [SerializeField] private GameObject legSlot;
    [SerializeField] private Image legImage;
    [Tooltip("변형 단계 0, 1, 2 순서 (Foot_Lv1, Lv2, Lv3)")]
    [SerializeField] private Sprite[] legSprites = new Sprite[3];

    private void OnEnable()
    {
        FindRefs();
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void FindRefs()
    {
        if (organsManager == null) organsManager = FindFirstObjectByType<OragansManager_JCY>();
        if (eye == null) eye = FindFirstObjectByType<Eye_JCY>(FindObjectsInactive.Include);
        if (leg == null) leg = FindFirstObjectByType<Leg_JCY>(FindObjectsInactive.Include);
    }

    public void Refresh()
    {
        bool eyeOn = organsManager != null && organsManager.EyeUnlocked;
        bool legOn = organsManager != null && organsManager.LegUnlocked;

        Apply(eyeSlot, eyeImage, eyeSprites, eyeOn, eye != null ? eye.CurrentDegree : 0);
        Apply(legSlot, legImage, legSprites, legOn, leg != null ? leg.CurrentDegree : 0);
    }

    private static void Apply(GameObject slot, Image image, Sprite[] sprites, bool unlocked, int degree)
    {
        if (slot != null && slot.activeSelf != unlocked)
            slot.SetActive(unlocked);
        if (!unlocked || image == null || sprites == null || sprites.Length == 0)
            return;

        Sprite s = sprites[Mathf.Clamp(degree, 0, sprites.Length - 1)];
        if (s != null && image.sprite != s)
            image.sprite = s;
    }
}
