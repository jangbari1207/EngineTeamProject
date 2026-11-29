using UnityEngine;
using UnityEngine.UI;

// 미니맵 패널(RawImage)에 붙인다. 층 전체가 보이도록 미니맵 카메라를 자동 배치하고,
// 플레이어 위치에 맞춰 마커(UI)를 움직인다.
public class MinimapView : MonoBehaviour
{
    [SerializeField] private Camera minimapCamera;        // 미니맵 전용 카메라
    [SerializeField] private RawImage mapImage;           // 지도 표시용 RawImage
    [SerializeField] private RectTransform marker;        // mapImage의 자식, 앵커 중앙
    [SerializeField] private Transform player;
    [SerializeField] private Renderer[] floorRenderers;   // 층 전체를 덮는 TilemapRenderer들
    [SerializeField] private int textureSize = 512;
    [SerializeField] private float padding = 1f;

    private RenderTexture rt;
    private Vector2 center;
    private float halfSize;   // 카메라가 보는 정사각형 한 변의 절반(월드 단위)

    private void Awake()
    {
        rt = new RenderTexture(textureSize, textureSize, 16);
        minimapCamera.targetTexture = rt;
        minimapCamera.orthographic = true;
        mapImage.texture = rt;
        FitCamera();
    }

    private void OnEnable()  { if (minimapCamera != null) minimapCamera.enabled = true; }
    private void OnDisable() { if (minimapCamera != null) minimapCamera.enabled = false; }

    private void OnDestroy()
    {
        if (rt != null) rt.Release();
    }

    private void FitCamera()
    {
        Bounds b = default;
        bool has = false;
        foreach (Renderer r in floorRenderers)
        {
            if (r == null) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!has)
        {
            Debug.LogWarning("MinimapView: floorRenderers가 비어 있습니다.", this);
            return;
        }

        center = b.center;
        halfSize = Mathf.Max(b.size.x, b.size.y) * 0.5f + padding;
        minimapCamera.orthographicSize = halfSize;
        minimapCamera.transform.position = new Vector3(center.x, center.y, minimapCamera.transform.position.z);
    }

    private void LateUpdate()
    {
        if (player == null || marker == null || halfSize <= 0f) return;

        Vector2 n = ((Vector2)player.position - center) / (halfSize * 2f);   // -0.5 ~ 0.5
        marker.anchoredPosition = n * mapImage.rectTransform.rect.size;
    }
}
