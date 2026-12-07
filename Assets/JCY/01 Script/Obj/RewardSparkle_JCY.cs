using System;
using UnityEngine;

public class RewardSparkle_JCY : MonoBehaviour, IObject_JCY
{
    private const string SparkleShader = "JCY/Sparkle";

    private ItemSO reward;
    private Action onPicked;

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

    public void Show(ItemSO item, Action picked)
    {
        reward = item;
        onPicked = picked;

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
