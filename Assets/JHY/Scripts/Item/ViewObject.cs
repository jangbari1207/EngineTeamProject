using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ViewObject : MonoBehaviour , IObject_JCY , ISaveable_JCY
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject viewPanel;  // 전체 화면 패널
    [SerializeField] private Image viewImage;       // 패널의 자식 이미지
    [SerializeField] private Sprite viewSprite;     // 크게 보여줄 그림

    [Header("가짜 그림 퍼즐")]
    [SerializeField] private bool isFakePicture;
    [SerializeField] private ItemSO rewardItem;
    [SerializeField, Min(1)] private int knocksToFall = 3;
    [SerializeField, Min(0.05f)] private float fallDuration = 0.4f;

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

    // 떨어진 그림의 최종 모습 (연출과 불러오기에서 같이 사용)
    private const float FallOffsetY = 0.35f;
    private const float FallAngleZ = -80f;

    private bool isViewing;
    private int knockCount;
    private bool puzzleCompleted;
    private Collider2D pictureCollider;
    private Tween fallTween;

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
            SetView(false);   // 다시 E를 누르면 닫기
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

        int remaining = InventoryManager.instance.AddItem(rewardItem, 1);
        if (remaining > 0)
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
                // 액자가 바닥에 닿는 순간 (불러오기 복원에서는 이 연출을 안 거치므로 소리 안 남)
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlaySFX(SoundId.FrameFall);
            })
            .SetLink(gameObject);

        Debug.Log($"[ViewObject] 가짜 그림이 떨어졌고 {rewardItem.itemName}을 인벤토리에 넣었습니다.", this);
    }

    // 진짜 그림을 건드림 → 창을 닫고 방 안 무작위 위치에서 괴물 추격 시작 (EnemyDirector 재활용)
    private void KnockRealPicture()
    {
        knockCount++;
        Debug.Log($"[ViewObject] 진짜 그림 클릭 {knockCount}/{knocksToFall}", this);
        if (knockCount < knocksToFall)
            return;

        knockCount = 0;
        SetView(false);   // 보는 동안 게임이 멈춰 있으므로 먼저 닫는다

        if (enemyDirector == null)
            enemyDirector = FindFirstObjectByType<EnemyDirector>();
        if (enemyDirector == null)
        {
            Debug.LogWarning("[ViewObject] EnemyDirector를 찾지 못해 괴물을 부르지 못했습니다.", this);
            return;
        }

        if (enemyDirector.IsChasing)
            return;   // 이미 쫓기는 중이면 새로 부르지 않음

        Room room = spawnRoom != null ? spawnRoom : Room.Find(transform.position);
        Vector2 pos = room != null ? room.GetRandomPosition() : (Vector2)transform.position;
        enemyDirector.StartChaseAt(pos);
        Debug.Log($"[ViewObject] 진짜 그림을 건드려 괴물이 나타났습니다. 방={(room != null ? room.name : "없음")} 위치={pos}", this);
    }

    private void SetView(bool open)
    {
        isViewing = open;
        IsOpen = open;
        if (!open && !isFakePicture) knockCount = 0;   // 진짜 그림은 다시 열면 처음부터 센다
        if (open && viewImage != null)
        {
            // 보기 창 이미지를 여러 그림이 같이 쓰므로, 지금 연 그림이 클릭을 받도록 넘겨준다
            ViewObjectClickRelay clickRelay = viewImage.GetComponent<ViewObjectClickRelay>();
            if (clickRelay != null)
                clickRelay.Initialize(this);
        }
        if (open) viewImage.sprite = viewSprite;
        viewPanel.SetActive(open);
        Time.timeScale = open ? 0 : 1;      // 보는 동안 게임 정지
    }

    private void OnDisable()
    {
        fallTween?.Kill();
        if (isViewing) SetView(false);
    }

    // 퍼즐을 푼 뒤 상태 (더 이상 클릭/상호작용 안 됨)
    // 보상 열쇠는 획득 알림으로 보여주므로 바닥에 열쇠 그림을 따로 남기지 않는다
    private void ApplyCompleted()
    {
        puzzleCompleted = true;
        if (pictureCollider != null)
            pictureCollider.enabled = false;
    }

    // ───────── 세이브 ─────────
    // 일반 그림은 저장할 상태가 없으므로 null → 저장 대상에서 빠짐
    public string SaveId => isFakePicture ? saveId : null;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new FlagSaveData_JCY { done = puzzleCompleted });
    }

    public void RestoreState(string json)
    {
        FlagSaveData_JCY data = JsonUtility.FromJson<FlagSaveData_JCY>(json);
        if (!data.done || puzzleCompleted)
            return;

        // 떨어지는 연출 없이 떨어진 결과 모습만 적용 (보상 열쇠는 인벤토리 세이브에 이미 반영됨)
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
