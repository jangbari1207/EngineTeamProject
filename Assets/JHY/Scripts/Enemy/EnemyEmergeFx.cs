using System.Collections;
using UnityEngine;

public static class EnemyEmergeFx
{
    public static SpriteRenderer Create(string name, RuntimeAnimatorController controller, Vector3 pos, int layer, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;
        sr.enabled = false;
        go.AddComponent<Animator>().runtimeAnimatorController = controller;
        return sr;
    }

    public static SpriteRenderer CreateStatic(string name, Sprite sprite, Vector3 pos, float unitPerPx, int layer, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;
        Scale(sr, unitPerPx);
        return sr;
    }

    public static IEnumerator Show(SpriteRenderer sr, float unitPerPx)
    {
        for (int i = 0; i < 10 && sr.sprite == null; i++) yield return null;
        Scale(sr, unitPerPx);
        sr.enabled = true;
    }

    public static float ClipLength(RuntimeAnimatorController controller)
    {
        return controller != null && controller.animationClips.Length > 0 ? controller.animationClips[0].length : 0f;
    }

    public static SpriteRenderer Visual(Enemy enemy)
    {
        return enemy != null && enemy.visual != null ? enemy.visual.GetComponentInChildren<SpriteRenderer>(true) : null;
    }

    public static float UnitPerPx(Enemy enemy, float fallback)
    {
        SpriteRenderer v = Visual(enemy);
        if (v == null || v.sprite == null) return fallback;
        return v.transform.lossyScale.y / v.sprite.pixelsPerUnit;
    }

    public static Vector3 EnemyPositionFromFeet(Enemy enemy, Vector3 feet)
    {
        SpriteRenderer v = Visual(enemy);
        if (v == null || v.sprite == null) return new Vector3(feet.x, feet.y, enemy.transform.position.z);

        float unitPerPx = v.transform.lossyScale.y / v.sprite.pixelsPerUnit;
        float visualBottom = v.transform.position.y - v.sprite.pivot.y * unitPerPx;
        float offsetY = enemy.transform.position.y - visualBottom;
        float offsetX = enemy.transform.position.x - v.transform.position.x;
        return new Vector3(feet.x + offsetX, feet.y + offsetY, enemy.transform.position.z);
    }

    private static void Scale(SpriteRenderer sr, float unitPerPx)
    {
        if (sr.sprite == null) return;
        float s = unitPerPx * sr.sprite.pixelsPerUnit;
        sr.transform.localScale = new Vector3(s, s, 1f);
    }
}
