using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Unity 메뉴: Tools > 3F Event > Setup  (Third_Floor_tileArt 씬을 연 상태에서 한 번 실행)
// - ThirdFloorEvents 오브젝트에 연출 스크립트 3개를 붙이고 씬 참조를 자동 연결
//   · Boundery_Hoal (3) 진입 → 문 자리에서 적 등장, Boundery_Hoal (8) 에서 추격 종료
//   · Boundery_Hoal (12), (13) 걷는 동안 가슴에서 붉은 빛
//   · Boundery_Hoal (14) 진입 → 관중 환호, 걸어갈수록 어두워지고 먹먹해짐 → 끝 지점에서 암전 → 타이틀 → 게임 종료
// - 플레이어 avatar 아래에 가슴 빛(Light2D), Boundery_Hoal (14) 오른쪽 끝에 엔딩 지점(EndingPoint) 배치
// 다시 실행해도 이미 있는 건 재사용한다. Ctrl+Z 한 번으로 전부 되돌릴 수 있다.
public static class ThirdFloorEventSetup
{
    private const string StartRoomName = "Boundery_Hoal (3)";
    private const string ChaseEndRoomName = "Boundery_Hoal (8)";
    private const string GlowRoomName = "Boundery_Hoal (12)";
    private const string GlowRoom2Name = "Boundery_Hoal (13)";
    private const string EndingRoomName = "Boundery_Hoal (14)";
    private const string HeartbeatPath = "Assets/JHY/Sound/MiddleHeart.wav";
    private const string CrowdCheerPath = "Assets/JHY/Sound/freesound_community-crowd-cheering-6229.mp3";
    private const string TitleFontPath = "Assets/HSW/Font/MatatakiMincho SDF.asset";   // Intro 씬 제목(化け物)과 같은 글꼴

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

        // 3) 방 12 가슴 빛
        ChestHeartGlow glow = GetOrAdd<ChestHeartGlow>(root);
        Undo.RecordObject(glow, "Setup ChestHeartGlow");
        glow.tracker = director.tracker;
        glow.glowRoom = glowRoom;
        Room glowRoom2 = FindRoom(GlowRoom2Name);
        glow.extraGlowRooms = glowRoom2 != null ? new[] { glowRoom2 } : new Room[0];
        glow.chestLight = chestLight;
        glow.playerVisual = avatarSr;
        if (glow.heartbeatSound == null) glow.heartbeatSound = AssetDatabase.LoadAssetAtPath<AudioClip>(HeartbeatPath);

        // 4) 방 3 → 방 8 추격
        ThirdFloorChaseEvent chase = GetOrAdd<ThirdFloorChaseEvent>(root);
        Undo.RecordObject(chase, "Setup ThirdFloorChaseEvent");
        chase.director = director;
        chase.startRoom = startRoom;
        chase.endRoom = chaseEndRoom;

        // 5) 엔딩 지점 (방 14 오른쪽 끝 근처. 씬에서 EndingPoint 를 옮겨 조정)
        Transform endPoint = root.transform.Find("EndingPoint");
        if (endPoint == null)
        {
            GameObject epGo = new GameObject("EndingPoint");
            Undo.RegisterCreatedObjectUndo(epGo, "Create EndingPoint");
            epGo.transform.SetParent(root.transform, false);
            Bounds b = endingRoom.GetComponent<Collider2D>().bounds;
            epGo.transform.position = new Vector3(b.max.x - 6f, b.center.y, 0f);
            endPoint = epGo.transform;
        }

        // 예전 버전에서 만든 가족 실루엣이 남아 있으면 지움
        Transform oldFamily = root.transform.Find("Family");
        if (oldFamily != null) Undo.DestroyObjectImmediate(oldFamily.gameObject);

        // 6) 엔딩
        ThirdFloorEnding ending = GetOrAdd<ThirdFloorEnding>(root);
        Undo.RecordObject(ending, "Setup ThirdFloorEnding");
        ending.player = player;
        ending.endingRoom = endingRoom;
        ending.endPoint = endPoint;
        ending.director = director;
        if (ending.crowdCheer == null) ending.crowdCheer = AssetDatabase.LoadAssetAtPath<AudioClip>(CrowdCheerPath);
        if (ending.titleFont == null) ending.titleFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(TitleFontPath);
        if (ending.crowdCheer == null) Debug.LogWarning($"[3F Event] 환호 소리를 찾지 못했습니다: {CrowdCheerPath}");
        if (ending.titleFont == null) Debug.LogWarning($"[3F Event] 타이틀 글꼴을 찾지 못했습니다: {TitleFontPath}");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log($"[3F Event] 완료. 엔딩 지점: {endPoint.position}. EndingPoint 를 원하는 끝 위치로 옮기고 씬을 저장하세요. 마음에 안 들면 Ctrl+Z.", root);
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
