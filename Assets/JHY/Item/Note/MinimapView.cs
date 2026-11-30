using UnityEngine;
using UnityEngine.UI;

public class MinimapView : MonoBehaviour
{
    public RawImage mapImage;     
    public RectTransform marker;   
    public Transform player;

    const float imageW = 1018;
    const float imageH = 862;

    const float originX = -25;
    const float originY = 2;
    const float tileSize = 13;
    const float margin = 28;

    string[] roomNames =
    {
        "Boundery_Way (1)", "Boundery_Way", "Boundery_Guest (1)", "Boundery_Guest", "Boundery_Cafe",
        "Boundery_Hoal", "Boundery_Way_3", "Boundery_Book", "Boundery_Garden"
    };
    string[] imageNames = { "Way1", "Way", "Guest2", "Guest", "Cafe", "Hall", "Way3", "Way3", "Garden" };
    Vector2[] offsets =
    {
        new Vector2(0, 0), new Vector2(0, 9), new Vector2(-9, -12), new Vector2(29, 1), new Vector2(19, 12),
        new Vector2(-1, 6), new Vector2(-20, 14), new Vector2(-20, 14), new Vector2(-19, 26)
    };

    GameObject[] roomImages;
    int current = -1;   

    void Start()
    {
        mapImage.enabled = false;  

        roomImages = new GameObject[roomNames.Length];
        for (int i = 0; i < roomNames.Length; i++)
        {
            GameObject obj = new GameObject(imageNames[i], typeof(RawImage));
            obj.transform.SetParent(mapImage.transform, false);

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            obj.GetComponent<RawImage>().texture = Resources.Load<Texture2D>("Minimap/Room_" + imageNames[i]);
            obj.transform.SetAsFirstSibling();   
            obj.SetActive(false);
            roomImages[i] = obj;
        }
    }

    void LateUpdate()
    {
        Room room = Room.Find(player.position);
        if (room != null)
        {
            for (int i = 0; i < roomNames.Length; i++)
            {
                if (room.name == roomNames[i]) current = i;
            }
        }
        if (current == -1) return;

        roomImages[current].SetActive(true);

        Vector2 pos = player.position;
        if (roomNames[current] == "Boundery_Way") pos.x = ShortenWayX(pos.x);
        float x = (pos.x + offsets[current].x - originX) * tileSize + margin;
        float y = (pos.y + offsets[current].y - originY) * tileSize + margin;

        Vector2 size = mapImage.rectTransform.rect.size;
        marker.anchoredPosition = new Vector2((x / imageW - 0.5f) * size.x, (y / imageH - 0.5f) * size.y);
    }

    float ShortenWayX(float x)
    {
        x = Mathf.Clamp(x, -11, 18);
        if (x < 2) return Mathf.Lerp(-5, 2, Mathf.InverseLerp(-11, 2, x));
        if (x > 4) return Mathf.Lerp(4, 11, Mathf.InverseLerp(4, 18, x));
        return x;
    }
}
