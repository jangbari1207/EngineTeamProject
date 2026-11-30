using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapView : MonoBehaviour
{
    [SerializeField] private RawImage mapImage;       
    [SerializeField] private Texture mapTexture;    
    [SerializeField] private RectTransform marker;    
    [SerializeField] private Transform player;

    private const float ImageWidth = 1018;
    private const float ImageHeight = 862;
    private const float PixelsPerUnit = 13;    
    private const float OriginX = -25;             
    private const float OriginY = 2;             
    private const float MarginX = 28;            
    private const float MarginBottom = 28;        

    private struct RoomEntry
    {
        public string objectName;      
        public Vector2 offset;        
        public Vector2 min, max;       

        public RoomEntry(string name, float ox, float oy, float x0, float y0, float x1, float y1)
        {
            objectName = name;
            offset = new Vector2(ox, oy);
            min = new Vector2(x0, y0);
            max = new Vector2(x1, y1);
        }
    }

    private static readonly RoomEntry[] Rooms =
    {
        new RoomEntry("Boundery_Way (1)", 0, 0, -25, 37, 49, 64),  
        new RoomEntry("Boundery_Way", 0, 9, -5, 21, 11, 33),  
        new RoomEntry("Boundery_Guest (1)", -9, -12, 9, 67, 20, 74),  
        new RoomEntry("Boundery_Guest", 29, 1, -51, 54, -44, 61),  
        new RoomEntry("Boundery_Cafe", 19, 12, -33, -4, -24, 21),  
        new RoomEntry("Boundery_Hoal", -1, 6, -4, -4, 13, 13),  
        new RoomEntry("Boundery_Way_3", -20, 14, 31, 6, 34, 19), 
        new RoomEntry("Boundery_Book", -20, 14, 31, 6, 34, 19), 
        new RoomEntry("Boundery_Garden", -19, 26, 29, -24, 39, -6),  
    };

    private Dictionary<string, RoomEntry> roomByName;
    private bool hasLast;
    private RoomEntry lastRoom;

    private const string WayName = "Boundery_Way";
    private static float RemapWayX(float x)
    {
        x = Mathf.Clamp(x, -11f, 18f);
        if (x < 2f) return Mathf.Lerp(-5f, 2f, Mathf.InverseLerp(-11f, 2f, x));
        if (x > 4f) return Mathf.Lerp(4f, 11f, Mathf.InverseLerp(4f, 18f, x));
        return x;
    }

    private void Awake()
    {
        roomByName = new Dictionary<string, RoomEntry>();
        foreach (RoomEntry r in Rooms) roomByName[r.objectName] = r;

        if (mapTexture != null && mapImage != null) mapImage.texture = mapTexture;
    }

    private void LateUpdate()
    {
        if (player == null || marker == null || mapImage == null) return;

        Vector2 pos = player.position;

        Room room = Room.Find(pos);
        if (room != null && roomByName.TryGetValue(room.gameObject.name, out RoomEntry found))
        {
            lastRoom = found;
            hasLast = true;
        }
        if (!hasLast) return;

        if (lastRoom.objectName == WayName) pos.x = RemapWayX(pos.x);

        pos.x = Mathf.Clamp(pos.x, lastRoom.min.x, lastRoom.max.x);
        pos.y = Mathf.Clamp(pos.y, lastRoom.min.y, lastRoom.max.y);

        float pxX = MarginX + (pos.x + lastRoom.offset.x - OriginX) * PixelsPerUnit;
        float pxY = MarginBottom + (pos.y + lastRoom.offset.y - OriginY) * PixelsPerUnit;

        Vector2 size = mapImage.rectTransform.rect.size;
        marker.anchoredPosition = new Vector2((pxX / ImageWidth - 0.5f) * size.x,
                                              (pxY / ImageHeight - 0.5f) * size.y);
    }
}
