using System;
using UnityEngine;

// 가짜 그림을 두드린 뒤 나타나는 빛. 플레이어가 상호작용하면 아이템을 준다.
// 씬에 따로 붙이지 않아도 ViewObject 가 Prepare 로 빛 오브젝트에 붙이고 숨겨 둔다.
public class RewardSparkle_JCY : MonoBehaviour, IObject_JCY
{
    private const string SparkleShader = "JCY/Sparkle";

    private ItemSO reward;
    private Action onPicked;

    /// <summary>
    /// assigned 가 있으면 그것을, 없으면 position 에서 radius 안의 가장 가까운 빛(JCY/Sparkle)을 숨겨 두고 돌려준다.
    /// 쓸 빛이 없으면 null
    /// </summary>
    public static RewardSparkle_JCY Prepare(GameObject assigned, Vector2 position, float radius)
    {
        GameObject target = assigned != null ? assigned : FindNearest(position, radius);
        if (target == null)
            return null;

        if (!target.TryGetComponent(out RewardSparkle_JCY sparkle))
            sparkle = target.AddComponent<RewardSparkle_JCY>();
        target.SetActive(false);
        return sparkle;
    }

    private static GameObject FindNearest(Vector2 position, float radius)
    {
        GameObject nearest = null;
        float best = radius;
        foreach (SpriteRenderer renderer in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Material material = renderer.sharedMaterial;
            if (material == null || material.shader == null || material.shader.name != SparkleShader)
                continue;

            float distance = Vector2.Distance(position, renderer.transform.position);
            if (distance > best)
                continue;

            nearest = renderer.gameObject;
            best = distance;
        }
        return nearest;
    }

    /// <summary>빛을 켠다. 플레이어가 주우면 picked 를 부른다</summary>
    public void Show(ItemSO item, Action picked)
    {
        reward = item;
        onPicked = picked;

        // PlayerInterecttion_JCY 가 찾을 수 있게 Object 레이어 + 콜라이더
        int objectLayer = LayerMask.NameToLayer("Object");
        if (objectLayer >= 0)
            gameObject.layer = objectLayer;
        if (!TryGetComponent(out Collider2D _))
            gameObject.AddComponent<BoxCollider2D>().isTrigger = true;

        gameObject.SetActive(true);
    }

    public void Interaction(PlayerInterecttion_JCY player, FadePanel_JCY fadePanelJcy = null)
    {
        if (reward == null || InventoryManager.instance == null)
            return;

        if (InventoryManager.instance.AddItem(reward, 1) > 0)
        {
            Debug.LogWarning("[RewardSparkle] 인벤토리에 빈 칸이 없어 아이템을 넣지 못했습니다.", this);
            return;
        }

        reward = null;
        gameObject.SetActive(false);
        onPicked?.Invoke();
    }
}
