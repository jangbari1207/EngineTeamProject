using System;
using System.Collections.Generic;
using UnityEngine;

public class EyeFootprintTrail : MonoBehaviour
{
    [Serializable]
    public class Segment
    {
        public string label;
        public Vector2[] points = new Vector2[0];
    }

    [Tooltip("발자국 프리팹 (SpriteRenderer, BoxCollider2D, EyeWaveRevealable)")]
    [SerializeField] private EyeWaveRevealable footprintPrefab;
    [Tooltip("비우면 프리팹의 그림을 그대로 쓴다")]
    [SerializeField] private Sprite footprintSprite;
    [SerializeField] private Segment[] segments = new Segment[0];

    [Header("찍는 방법")]
    [SerializeField, Min(0.1f)] private float stepDistance = 1.1f;
    [SerializeField, Min(0.01f)] private float footprintScale = 1f;
    [Tooltip("발자국 그림이 위쪽을 보고 있으면 -90")]
    [SerializeField] private float angleOffset = -90f;
    [SerializeField] private Vector2 colliderSize = new Vector2(0.6f, 0.9f);

    [Header("그리기 순서")]
    [Tooltip("타일·가구 위, 플레이어(Agent) 아래인 item 레이어에 그린다")]
    [SerializeField] private string footprintSortingLayer = "item";
    [SerializeField] private int sortingOrder = 1;

    [SerializeField] private bool spawnOnStart = true;

    private readonly List<GameObject> spawned = new List<GameObject>();

    private void Start()
    {
        if (spawnOnStart)
            Spawn();
    }

    public void Spawn()
    {
        Clear();
        if (footprintPrefab == null)
        {
            Debug.LogWarning("[EyeFootprintTrail] Footprint Prefab 이 비어 있어 발자국을 찍지 않습니다.", this);
            return;
        }

        ForEachStep(CreateFootprint);
    }

    private void ForEachStep(Action<Vector2, Vector2> onStep)
    {
        if (segments == null)
            return;

        foreach (Segment segment in segments)
        {
            if (segment == null || segment.points == null || segment.points.Length < 2)
                continue;

            float carried = stepDistance * 0.5f;
            for (int i = 0; i < segment.points.Length - 1; i++)
            {
                Vector2 a = segment.points[i];
                Vector2 b = segment.points[i + 1];
                float length = Vector2.Distance(a, b);
                if (length < 0.0001f)
                    continue;

                Vector2 dir = (b - a) / length;
                float t = carried;
                while (t <= length)
                {
                    onStep(a + dir * t, dir);
                    t += stepDistance;
                }
                carried = t - length;
            }
        }
    }

    public void Clear()
    {
        foreach (GameObject footprint in spawned)
            if (footprint != null)
                Destroy(footprint);
        spawned.Clear();
    }

    private void CreateFootprint(Vector2 position, Vector2 dir)
    {
        GameObject go = Instantiate(footprintPrefab, transform).gameObject;
        go.name = "EyeFootprint";
        go.layer = gameObject.layer;
        go.transform.position = new Vector3(position.x, position.y, transform.position.z);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + angleOffset);
        go.transform.localScale = new Vector3(footprintScale, footprintScale, 1f);

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (footprintSprite != null)
                sr.sprite = footprintSprite;
            sr.sortingLayerName = footprintSortingLayer;
            sr.sortingOrder = sortingOrder;
        }

        BoxCollider2D box = go.GetComponent<BoxCollider2D>();
        if (box != null)
            box.size = colliderSize;

        spawned.Add(go);
    }

    private void OnDrawGizmosSelected()
    {
        if (segments == null)
            return;

        Gizmos.color = Color.yellow;
        foreach (Segment segment in segments)
        {
            if (segment == null || segment.points == null)
                continue;
            for (int i = 0; i < segment.points.Length; i++)
            {
                Gizmos.DrawWireSphere(segment.points[i], 0.2f);
                if (i + 1 < segment.points.Length)
                    Gizmos.DrawLine(segment.points[i], segment.points[i + 1]);
            }
        }

        Gizmos.color = new Color(0.3f, 0.85f, 1f, 0.9f);
        ForEachStep((pos, dir) =>
        {
            Vector2 side = new Vector2(-dir.y, dir.x) * 0.15f;
            Gizmos.DrawLine(pos - side, pos + side);
            Gizmos.DrawLine(pos, pos + dir * 0.3f);
        });
    }
}
