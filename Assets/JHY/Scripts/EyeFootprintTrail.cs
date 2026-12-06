using System;
using System.Collections.Generic;
using UnityEngine;

// 눈 변형 파동에만 보이는 발자국 길.
// segments 의 점들을 이은 선을 따라 stepDistance 마다 발자국을 찍는다.
// 문으로 순간이동하는 곳은 구간(segment)을 나눠서 적는다 (구간 사이에는 발자국을 잇지 않음).
// 점 위치는 Scene 뷰에서 이 오브젝트를 선택하면 노란 선으로 보인다.
public class EyeFootprintTrail : MonoBehaviour
{
    [Serializable]
    public class Segment
    {
        public string label;
        public Vector2[] points = new Vector2[0];
    }

    [SerializeField] private Sprite footprintSprite;
    [SerializeField] private Segment[] segments = new Segment[0];

    [Header("찍는 방법")]
    [SerializeField, Min(0.1f)] private float stepDistance = 1.1f;
    [SerializeField, Min(0.01f)] private float footprintScale = 1f;
    [Tooltip("발자국 그림이 위쪽을 보고 있으면 -90")]
    [SerializeField] private float angleOffset = -90f;
    [SerializeField] private Vector2 colliderSize = new Vector2(0.6f, 0.9f);

    [Header("그리기 순서")]
    [SerializeField] private string sortingLayerName = "Default";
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
        if (footprintSprite == null || segments == null)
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
                    CreateFootprint(a + dir * t, dir);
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
        var go = new GameObject("EyeFootprint");
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(position.x, position.y, transform.position.z);
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + angleOffset);
        go.transform.localScale = new Vector3(footprintScale, footprintScale, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = footprintSprite;
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = colliderSize;

        go.AddComponent<EyeWaveRevealable>();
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
    }
}
