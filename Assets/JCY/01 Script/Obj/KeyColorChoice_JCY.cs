using System.Collections.Generic;
using UnityEngine;

public class KeyColorChoice_JCY : MonoBehaviour, ISaveable_JCY
{
    [SerializeField] private ItemSO blueKeyItem;
    [Tooltip("열쇠를 얻었을 때 (SoundLibrary에 등록된 이름표)")]
    [SerializeField] private SoundId pickupSound = SoundId.KeyPickup;

    [Header("잘못된 열쇠")]
    [Tooltip("파란 열쇠가 아닌 열쇠 버튼(오브젝트)들. 버튼 OnClick 에서 SelectWrongKey 에 자기 자신을 넣는다")]
    [SerializeField] private GameObject[] wrongKeys;
    [Tooltip("잘못 골랐을 때 몬스터를 소환할 EnemyDirector")]
    [SerializeField] private EnemyDirector enemyDirector;
    [Tooltip("몬스터 소환 위치 (비우면 열쇠 테이블 위치)")]
    [SerializeField] private Transform spawnPoint;

    [Header("세이브")]
    [Tooltip("오브젝트마다 다른 ID (비어 있으면 자동 생성)")]
    [SerializeField] private string saveId;

    private bool hasCollectedKey;
    private readonly List<int> removedWrongKeys = new List<int>();

    public void SelectBlueKey()
    {
        if (!ViewObject.IsOpen || hasCollectedKey)
            return;

        if (blueKeyItem == null || InventoryManager.instance == null)
        {
            Debug.LogWarning("[KeyColorChoice] BlueKey 또는 InventoryManager가 연결되지 않았습니다.", this);
            return;
        }

        int remaining = InventoryManager.instance.AddItem(blueKeyItem, 1);
        if (remaining > 0)
        {
            Debug.LogWarning("[KeyColorChoice] 인벤토리에 빈 칸이 없어 BlueKey를 넣지 못했습니다.", this);
            return;
        }

        hasCollectedKey = true;
        if (pickupSound != SoundId.None && SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(pickupSound);
        CloseSelectionPanel();
    }

    /// <summary>
    /// 파란 열쇠가 아닌 열쇠 버튼의 OnClick 에 연결하고, 인자로 그 열쇠 오브젝트 자신을 넣는다.
    /// 고른 열쇠는 테이블에서 영구히 사라지고(세이브됨), 열쇠 테이블 위치에 몬스터가 나타난다.
    /// </summary>
    public void SelectWrongKey(GameObject wrongKey)
    {
        if (!ViewObject.IsOpen || hasCollectedKey)
            return;

        int index = wrongKeys != null ? System.Array.IndexOf(wrongKeys, wrongKey) : -1;
        if (index < 0)
        {
            Debug.LogWarning("[KeyColorChoice] 고른 열쇠가 wrongKeys 목록에 없습니다. 인스펙터에 등록해 주세요.", wrongKey);
            return;
        }

        if (removedWrongKeys.Contains(index))
            return;

        // 고른 열쇠는 테이블에서 영구 삭제
        removedWrongKeys.Add(index);
        wrongKey.SetActive(false);

        // 보는 창이 떠 있으면 게임이 멈춰 있으므로 먼저 닫는다 (ViewObject 는 열린 상태에서 Interaction 하면 닫힘)
        ViewObject viewObject = GetComponent<ViewObject>();
        if (viewObject != null && ViewObject.IsOpen)
            viewObject.Interaction(null);

        SpawnMonster();
    }

    private void SpawnMonster()
    {
        if (enemyDirector == null)
        {
            Debug.LogWarning("[KeyColorChoice] EnemyDirector가 연결되지 않았습니다.", this);
            return;
        }

        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
        enemyDirector.StartChaseAt(pos);
    }

    private void CloseSelectionPanel()
    {
        ViewObject viewObject = GetComponent<ViewObject>();
        if (viewObject != null)
            viewObject.enabled = false;

        Collider2D squareCollider = GetComponent<Collider2D>();
        if (squareCollider != null)
            squareCollider.enabled = false;
    }

    // ───────── 세이브 ─────────
    public string SaveId => saveId;
    public int RestoreOrder => SaveOrder_JCY.WorldObject;

    public string CaptureState()
    {
        return JsonUtility.ToJson(new KeyChoiceSaveData_JCY
        {
            done = hasCollectedKey,
            removedWrongKeys = new List<int>(removedWrongKeys)
        });
    }

    public void RestoreState(string json)
    {
        KeyChoiceSaveData_JCY data = JsonUtility.FromJson<KeyChoiceSaveData_JCY>(json);
        hasCollectedKey = data.done;

        // 잘못 골라서 사라진 열쇠는 다시 숨긴다
        if (data.removedWrongKeys != null)
        {
            foreach (int index in data.removedWrongKeys)
            {
                if (wrongKeys == null || index < 0 || index >= wrongKeys.Length || wrongKeys[index] == null)
                    continue;

                if (!removedWrongKeys.Contains(index))
                    removedWrongKeys.Add(index);
                wrongKeys[index].SetActive(false);
            }
        }

        // 이미 열쇠를 받았으면 다시 선택창이 안 열리게 (열쇠는 인벤토리 세이브에 이미 반영됨)
        if (hasCollectedKey)
            CloseSelectionPanel();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        SaveIdUtility_JCY.EnsureId(this, ref saveId);
    }
#endif
}
