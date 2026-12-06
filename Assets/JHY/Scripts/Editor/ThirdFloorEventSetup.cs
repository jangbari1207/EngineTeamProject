using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Unity 메뉴: Tools > 3F Event > Setup  (Third_Floor_tileArt 씬을 연 상태에서 한 번 실행)
// - ThirdFloorEvents 오브젝트에 연출 스크립트 3개를 붙이고 씬 참조를 자동 연결
//   · Boundery_Hoal (3) 진입 → 문 자리에서 적 등장, Boundery_Hoal (8) 에서 추격 종료
//   · Boundery_Hoal (12) 걷는 동안 가슴에서 붉은 빛
//   · Boundery_Hoal (14) 가족 앞 → 변신 → 암전 → 엔딩 문구 → Intro
// - 플레이어 avatar 아래에 가슴 빛(Light2D), Boundery_Hoal (14) 안에 가족 실루엣 6명 배치
// 다시 실행해도 이미 있는 건 재사용한다. Ctrl+Z 한 번으로 전부 되돌릴 수 있다.
public static class ThirdFloorEventSetup
{
    private const string ArtDir = "Assets/JHY/ThirdFloorEnding";
    private const string StartRoomName = "Boundery_Hoal (3)";
    private const string ChaseEndRoomName = "Boundery_Hoal (8)";
    private const string GlowRoomName = "Boundery_Hoal (12)";
    private const string EndingRoomName = "Boundery_Hoal (14)";
    private const int TransformFrameCount = 15;

    // 가족 배치: (그림, 가족 중심 기준 위치)
    private static readonly (string sprite, Vector2 offset)[] FamilyLayout =
    {
        ("family_elder",    new Vector2( 0.0f,  1.6f)),
        ("family_father",   new Vector2(-1.3f,  0.9f)),
        ("family_mother",   new Vector2( 1.3f,  0.9f)),
        ("family_son",      new Vector2(-2.2f, -0.2f)),
        ("family_daughter", new Vector2( 2.2f, -0.2f)),
        ("family_mother",   new Vector2( 0.0f, -0.6f)),
    };

    [MenuItem("Tools/3F Event/Setup")]
    private static void Setup()
    {
        Room startRoom = FindRoom(StartRoomName);
        Room chaseEndRoom = FindRoom(ChaseEndRoomName);
        Room glowRoom = FindRoom(GlowRoomName);
        Room endingRoom = FindRoom(EndingRoomName);
        EnemyDirector director = Object.FindFirstObjectByType<EnemyDirector>(FindObjectsInactive.Include);
        Player player = Object.FindFirstObjectByType<Player>(FindObjectsInactive.Include);
        PlayerAnimation avatar = player != null ? player.GetComponentInChildren<PlayerAnimation>(true) : null;
        SpriteRenderer avatarSr = avatar != null ? avatar.GetComponent<SpriteRenderer>() : null;

        if (startRoom == null || chaseEndRoom == null || glowRoom == null || endingRoom == null ||
            director == null || player == null || avatarSr == null)
        {
            Debug.LogError($"[3F Event] 씬에서 필요한 것을 찾지 못했습니다. " +
                           $"방3={startRoom != null}, 방8={chaseEndRoom != null}, 방12={glowRoom != null}, 방14={endingRoom != null}, " +
                           $"EnemyDirector={director != null}, Player={player != null}, avatar={avatarSr != null}");
            return;
        }

        Undo.SetCurrentGroupName("Setup 3F Event");
        int group = Undo.GetCurrentGroup();

        // 1) 루트
        GameObject root = GameObject.Find("ThirdFloorEvents");
        if (root == null)
        {
            root = new GameObject("ThirdFloorEvents");
            Undo.RegisterCreatedObjectUndo(root, "Create ThirdFloorEvents");
        }

        // 2) 가슴 빛
        Transform lightTf = avatar.transform.Find("ChestHeartLight");
        Light2D chestLight;
        if (lightTf == null)
        {
            GameObject lightGo = new GameObject("ChestHeartLight");
            Undo.RegisterCreatedObjectUndo(lightGo, "Create ChestHeartLight");
            lightGo.transform.SetParent(avatar.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.125f, 0f);   // 가슴 (그림 중심보다 3px 아래)
            chestLight = Undo.AddComponent<Light2D>(lightGo);
        }
        else
        {
            chestLight = lightTf.GetComponent<Light2D>();
            if (chestLight == null) chestLight = Undo.AddComponent<Light2D>(lightTf.gameObject);
        }
        Undo.RecordObject(chestLight, "Setup ChestHeartLight");
        chestLight.lightType = Light2D.LightType.Point;
        chestLight.color = new Color(1f, 0.12f, 0.1f, 1f);
        chestLight.intensity = 0f;
        chestLight.pointLightInnerRadius = 0.1f;
        chestLight.pointLightOuterRadius = 1.6f;

        AudioClip heartbeat = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/JHY/Sound/MiddleHeart.wav");

        // 3) 방 12 가슴 빛
        ChestHeartGlow glow = GetOrAdd<ChestHeartGlow>(root);
        Undo.RecordObject(glow, "Setup ChestHeartGlow");
        glow.tracker = director.tracker;
        glow.glowRoom = glowRoom;
        glow.chestLight = chestLight;
        glow.playerVisual = avatarSr;
        if (glow.heartbeatSound == null) glow.heartbeatSound = heartbeat;

        // 4) 방 3 → 방 8 추격
        ThirdFloorChaseEvent chase = GetOrAdd<ThirdFloorChaseEvent>(root);
        Undo.RecordObject(chase, "Setup ThirdFloorChaseEvent");
        chase.director = director;
        chase.startRoom = startRoom;
        chase.endRoom = chaseEndRoom;

        // 5) 가족 실루엣
        Transform family = root.transform.Find("Family");
        if (family == null)
        {
            GameObject familyGo = new GameObject("Family");
            Undo.RegisterCreatedObjectUndo(familyGo, "Create Family");
            familyGo.transform.SetParent(root.transform, false);
            Bounds b = endingRoom.GetComponent<Collider2D>().bounds;
            // 방 오른쪽 끝 근처 (들어온 쪽 반대편). 씬에서 Family 를 옮겨서 위치 조정
            familyGo.transform.position = new Vector3(b.max.x - 10f, b.center.y, 0f);
            family = familyGo.transform;

            int order = 0;
            foreach (var (spriteName, offset) in FamilyLayout)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/Family/{spriteName}.png");
                GameObject m = new GameObject($"Family_{order}_{spriteName.Replace("family_", "")}");
                Undo.RegisterCreatedObjectUndo(m, "Create Family Member");
                m.transform.SetParent(family, false);
                m.transform.localPosition = offset;
                SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sharedMaterial = avatarSr.sharedMaterial;   // 플레이어와 같은 머티리얼 (2D 조명 반응)
                sr.sortingLayerID = avatarSr.sortingLayerID;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                if (s == null) Debug.LogWarning($"[3F Event] {ArtDir}/Family/{spriteName}.png 를 찾지 못했습니다.");
                order++;
            }
        }

        // 6) 엔딩
        ThirdFloorEnding ending = GetOrAdd<ThirdFloorEnding>(root);
        Undo.RecordObject(ending, "Setup ThirdFloorEnding");
        ending.familyCenter = family;
        ending.player = player;
        ending.playerVisual = avatarSr;
        ending.director = director;
        ending.heartGlow = glow;
        Sprite[] frames = new Sprite[TransformFrameCount];
        int found = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/PlayerTransform/player_transform_{i:00}.png");
            if (frames[i] != null) found++;
        }
        ending.transformFrames = frames;

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log($"[3F Event] 완료. 변신 프레임 {found}/{frames.Length}, 가족 {family.childCount}명 (위치: {family.position}). " +
                  "Family 오브젝트를 옮겨 위치를 맞추고 씬을 저장하세요. 마음에 안 들면 Ctrl+Z.", root);
    }

    private static Room FindRoom(string name)
    {
        foreach (Room r in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (r.gameObject.name == name) return r;
        return null;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }
}
