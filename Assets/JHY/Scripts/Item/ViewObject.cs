using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ViewObject : MonoBehaviour , IObject_JCY
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject viewPanel;  // 전체 화면 패널
    [SerializeField] private Image viewImage;       // 패널의 자식 이미지
    [SerializeField] private Sprite viewSprite;     // 크게 보여줄 그림

    [Header("가짜 그림 퍼즐")]
    [SerializeField] private bool isFakePicture;
    [SerializeField] private ItemSO rewardItem;
    [SerializeField, Min(1)] private int knocksToFall = 3;
    [SerializeField] private GameObject hiddenKeyVisual;
    [SerializeField, Min(0.05f)] private float fallDuration = 0.4f;

    private bool isViewing;
    private int knockCount;
    private bool puzzleCompleted;
    private Collider2D pictureCollider;
    private Tween fallTween;

    private void Awake()
    {
        pictureCollider = GetComponent<Collider2D>();
        if (isFakePicture && hiddenKeyVisual == null && rewardItem != null && rewardItem.sprite != null)
        {
            hiddenKeyVisual = new GameObject("HiddenKeyVisual");
            hiddenKeyVisual.transform.SetParent(transform.parent, true);
            hiddenKeyVisual.transform.position = transform.position + Vector3.forward * 0.01f;
            SpriteRenderer keyRenderer = hiddenKeyVisual.AddComponent<SpriteRenderer>();
            keyRenderer.sprite = rewardItem.sprite;

            SpriteRenderer pictureRenderer = GetComponent<SpriteRenderer>();
            if (pictureRenderer != null)
            {
                keyRenderer.sortingLayerID = pictureRenderer.sortingLayerID;
                keyRenderer.sortingOrder = pictureRenderer.sortingOrder - 1;
            }
        }

        if (hiddenKeyVisual != null)
            hiddenKeyVisual.SetActive(false);

        if (isFakePicture && viewImage != null)
        {
            viewImage.raycastTarget = true;
            ViewObjectClickRelay clickRelay = viewImage.GetComponent<ViewObjectClickRelay>();
            if (clickRelay == null)
                clickRelay = viewImage.gameObject.AddComponent<ViewObjectClickRelay>();
            clickRelay.Initialize(this);
        }
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (isViewing)
        {
            SetView(false);   // 다시 E를 누르면 닫기
            return;
        }

        if (Time.timeScale == 0 || IsOpen) return;

        SetView(true);
    }

    public void OnViewClicked(PointerEventData eventData)
    {
        if (!isFakePicture || !isViewing || puzzleCompleted || eventData.button != PointerEventData.InputButton.Left)
            return;

        knockCount++;
        Debug.Log($"[ViewObject] 가짜 그림 클릭 {knockCount}/{knocksToFall}", this);
        if (knockCount < knocksToFall)
            return;

        if (rewardItem == null || InventoryManager.instance == null)
        {
            Debug.LogWarning("[ViewObject] 보상 ItemSO 또는 InventoryManager가 연결되지 않았습니다.", this);
            knockCount = knocksToFall - 1;
            return;
        }

        int remaining = InventoryManager.instance.AddItem(rewardItem, 1);
        if (remaining > 0)
        {
            Debug.LogWarning("[ViewObject] 인벤토리에 빈 칸이 없어 보상을 넣지 못했습니다.", this);
            knockCount = knocksToFall - 1;
            return;
        }

        SetView(false);
        puzzleCompleted = true;
        if (pictureCollider != null)
            pictureCollider.enabled = false;

        if (hiddenKeyVisual != null)
            hiddenKeyVisual.SetActive(true);

        fallTween?.Kill();
        fallTween = DOTween.Sequence()
            .Join(transform.DOMoveY(transform.position.y - 0.35f, fallDuration).SetEase(Ease.InQuad))
            .Join(transform.DORotate(new Vector3(0f, 0f, -80f), fallDuration).SetEase(Ease.InQuad))
            .SetLink(gameObject);

        Debug.Log($"[ViewObject] 가짜 그림이 떨어졌고 {rewardItem.itemName}을 인벤토리에 넣었습니다.", this);
    }

    private void SetView(bool open)
    {
        isViewing = open;
        IsOpen = open;
        if (open) viewImage.sprite = viewSprite;
        viewPanel.SetActive(open);
        Time.timeScale = open ? 0 : 1;      // 보는 동안 게임 정지
    }

    private void OnDisable()
    {
        fallTween?.Kill();
        if (isViewing) SetView(false);
    }


}

public sealed class ViewObjectClickRelay : MonoBehaviour, IPointerClickHandler
{
    private ViewObject owner;

    public void Initialize(ViewObject viewObject) => owner = viewObject;

    public void OnPointerClick(PointerEventData eventData)
    {
        owner?.OnViewClicked(eventData);
    }
}
