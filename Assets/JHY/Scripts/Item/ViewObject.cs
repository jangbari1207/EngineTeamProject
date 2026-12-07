using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ViewObject : MonoBehaviour , IObject_JCY , ISaveable_JCY
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject viewPanel;
    [SerializeField] private Image viewImage;
    [SerializeField] private Sprite viewSprite;

    [Header("가짜 그림 퍼즐")]
    [SerializeField] private bool isFakePicture;
    [SerializeField] private ItemSO rewardItem;
    [SerializeField, Min(1)] private int knocksToFall = 3;
    [SerializeField, Min(0.05f)] private float fallDuration = 0.4f;
    [Tooltip("그림이 떨어진 뒤 나타나는 빛. 플레이어가 상호작용해야 보상을 얻는다.\n" +
             "비우면 그림 가까이에 놓인 빛(JCY/Sparkle)을 자동으로 찾고, 그것도 없으면 바로 인벤토리에 넣는다")]
    [SerializeField] private GameObject rewardSparkle;

    [Header("진짜 그림 (건드리면 괴물 등장)")]
    [Tooltip("가짜 그림이 아닐 때, 확대한 그림을 Knocks To Fall 번 두드리면 괴물이 나타난다")]
    [SerializeField] private bool spawnMonsterOnTouch;
    [Tooltip("괴물 추격을 시작할 EnemyDirector (비우면 씬에서 자동으로 찾음)")]
    [SerializeField] private EnemyDirector enemyDirector;
    [Tooltip("괴물이 나올 방. 이 방의 Appear Points 중 하나에서 무작위로 나타난다 (비우면 그림이 있는 방)")]
    [SerializeField] private Room spawnRoom;

    [Header("세이브 (가짜 그림일 때만 저장)")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private const float FallOffsetY = 0.35f;
    private const float FallAngleZ = -80f;

    private bool isViewing;
    private int knockCount;
    private bool puzzleCompleted;
    private Collider2D pictureCollider;
    private Tween fallTween;

    private const float SparkleSearchRadius = 2f;
    private RewardSparkle_JCY sparkle;
    private bool sparkleSearched;
    private bool rewardWaiting;

    private void Start()
    {
        GetSparkle();
    }

    private RewardSparkle_JCY GetSparkle()
    {
        if (!isFakePicture || sparkleSearched)
            return sparkle;

        sparkleSearched = true;
        sparkle = RewardSparkle_JCY.Prepare(rewardSparkle, transform.position, SparkleSearchRadius);
        return sparkle;
    }

    private void ShowSparkle()
    {
        if (rewardWaiting && sparkle != null)
            sparkle.Show(rewardItem, () => rewardWaiting = false);
    }

    private void Awake()
    {
        pictureCollider = GetComponent<Collider2D>();

        if (ListensToClicks && viewImage != null)
        {
            viewImage.raycastTarget = true;
            ViewObjectClickRelay clickRelay = viewImage.GetComponent<ViewObjectClickRelay>();
            if (clickRelay == null)
                clickRelay = viewImage.gameObject.AddComponent<ViewObjectClickRelay>();
            clickRelay.Initialize(this);
        }
    }

    private bool ListensToClicks => isFakePicture || spawnMonsterOnTouch;

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (isViewing)
        {
            SetView(false);
            return;
        }

        if (Time.timeScale == 0 || IsOpen) return;

        SetView(true);
    }

    public void OnViewClicked(PointerEventData eventData)
    {
        if (!isViewing || eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!isFakePicture)
        {
            if (spawnMonsterOnTouch)
                KnockRealPicture();
            return;
        }

        if (puzzleCompleted)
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

        rewardWaiting = GetSparkle() != null;
        if (!rewardWaiting && InventoryManager.instance.AddItem(rewardItem, 1) > 0)
        {
            Debug.LogWarning("[ViewObject] 인벤토리에 빈 칸이 없어 보상을 넣지 못했습니다.", this);
            knockCount = knocksToFall - 1;
            return;
        }

        SetView(false);
        ApplyCompleted();

        fallTween?.Kill();
        fallTween = DOTween.Sequence()
            .Join(transform.DOMoveY(transform.position.y - FallOffsetY, fallDuration).SetEase(Ease.InQuad))
            .Join(transform.DORotate(new Vector3(0f, 0f, FallAngleZ), fallDuration).SetEase(Ease.InQuad))
            .OnComplete(() =>
            {
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlaySFX(SoundId.FrameFall);
                ShowSparkle();
            })
            .SetLink(gameObject);

        Debug.Log($"[ViewObject] 가짜 그림이 떨어졌습니다. 보상: {rewardItem.itemName} ({(rewardWaiting ? "빛에서 줍기" : "인벤토리에 넣음")})", this);
    }

    private void KnockRealPicture()
    {
        knockCount++;
        Debug.Log($"[ViewObject] 진짜 그림 클릭 {knockCount}/{knocksToFall}", this);
        if (knockCount < knocksToFall)
            return;

        knockCount = 0;
        SetView(false);

        if (enemyDirector == null)
            enemyDirector = FindFirstObjectByType<EnemyDirector>();
        if (enemyDirector == null)
        {
            Debug.LogWarning("[ViewObject] EnemyDirector를 찾지 못해 괴물을 부르지 못했습니다.", this);
            return;
        }

        if (enemyDirector.IsChasing)
            return;

        Room room = spawnRoom != null ? spawnRoom : Room.Find(transform.position);
        Vector2 pos = room != null ? room.GetRandomPosition() : (Vector2)transform.position;
        enemyDirector.StartChaseAt(pos);
        Debug.Log($"[ViewObject] 진짜 그림을 건드려 괴물이 나타났습니다. 방={(room != null ? room.name : "없음")} 위치={pos}", this);
    }

    private void SetView(bool open)
    {
        isViewing = open;
        IsOpen = open;
        if (!open && !isFakePicture) knockCount = 0;
        if (open && viewImage != null)
        {
            ViewObjectClickRelay clickRelay = viewImage.GetComponent<ViewObjectClickRelay>();
            if (clickRelay != null)
                clickRelay.Initialize(this);
        }
        if (open) viewImage.sprite = viewSprite;
        viewPanel.SetActive(open);
        Time.timeScale = open ? 0 : 1;
    }

    private void OnDisable()
    {
        fallTween?.Kill();
        if (isViewing) SetView(false);
    }

    private void ApplyCompleted()
    {
        puzzleCompleted = true;
        if (pictureCollider != null)
            pictureCollider.enabled = false;
    }

    public string SaveId => isFakePicture ? saveId : null;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new PictureSaveData { done = puzzleCompleted, rewardWaiting = rewardWaiting });
    }

    [System.Serializable]
    private struct PictureSaveData
    {
        public bool done;
        public bool rewardWaiting;
    }

    public void RestoreState(string json)
    {
        PictureSaveData data = JsonUtility.FromJson<PictureSaveData>(json);
        if (!data.done || puzzleCompleted)
            return;

        GetSparkle();
        rewardWaiting = data.rewardWaiting;
        ShowSparkle();
        ApplyCompleted();
        fallTween?.Kill();
        transform.position += Vector3.down * FallOffsetY;
        transform.rotation = Quaternion.Euler(0f, 0f, FallAngleZ);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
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
