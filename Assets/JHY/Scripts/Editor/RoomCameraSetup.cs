using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Unity 메뉴: Tools > Room Camera > Setup
// - 카메라: Dead Zone 없이, 앵커(방/구역 중심)를 짧게 미끄러지듯 따라감
// - 모든 Boundery_* 방에 RoomCameraZone 연결
// - 화면보다 큰 방에는 CameraSection 구역을 격자로 자동 생성 (이미 구역이 있는 방은 건드리지 않음)
// Ctrl+Z 한 번으로 전부 되돌릴 수 있다.
public static class RoomCameraSetup
{
    private const string RoomPrefix = "Boundery";
    private const float Aspect = 16f / 9f;
    private const float SlideDamping = 0.3f;

    [MenuItem("Tools/Room Camera/Setup")]
    private static void Setup()
    {
        CinemachineCamera cam = Object.FindFirstObjectByType<CinemachineCamera>();
        if (cam == null)
        {
            Debug.LogError("[RoomCameraSetup] 씬에서 CinemachineCamera를 찾지 못했습니다.");
            return;
        }

        Undo.SetCurrentGroupName("Setup Room Camera");
        int group = Undo.GetCurrentGroup();

        // 1) 이전 방식 컴포넌트 제거
        CinemachineFollow follow = cam.GetComponent<CinemachineFollow>();
        if (follow != null)
            Undo.DestroyObjectImmediate(follow);
        CinemachineConfiner2D confiner = cam.GetComponent<CinemachineConfiner2D>();
        if (confiner != null)
            Undo.DestroyObjectImmediate(confiner);

        // 2) Position Composer: Dead Zone 끄고, 짧게 미끄러지는 Damping
        CinemachinePositionComposer composer = cam.GetComponent<CinemachinePositionComposer>();
        if (composer == null)
            composer = Undo.AddComponent<CinemachinePositionComposer>(cam.gameObject);
        Undo.RecordObject(composer, "Setup Position Composer");
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(SlideDamping, SlideDamping, 0f);
        ScreenComposerSettings comp = composer.Composition;
        comp.ScreenPosition = Vector2.zero;
        comp.DeadZone.Enabled = false;
        composer.Composition = comp;

        // 3) 카메라 앵커 만들기 (카메라는 플레이어 대신 이걸 따라감)
        RoomCameraController controller = Object.FindFirstObjectByType<RoomCameraController>();
        if (controller == null)
        {
            GameObject anchor = new GameObject("CameraAnchor");
            Undo.RegisterCreatedObjectUndo(anchor, "Create CameraAnchor");
            controller = anchor.AddComponent<RoomCameraController>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            anchor.transform.position = player != null ? player.transform.position : cam.transform.position;
        }
        SerializedObject cso = new SerializedObject(controller);
        cso.FindProperty("cam").objectReferenceValue = cam;
        if (cso.FindProperty("player").objectReferenceValue == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                cso.FindProperty("player").objectReferenceValue = playerObj.transform;
            else
                Debug.LogWarning("[RoomCameraSetup] Player 태그 오브젝트가 없습니다. CameraAnchor의 Player 칸을 직접 연결하세요.");
        }
        cso.ApplyModifiedProperties();

        Undo.RecordObject(cam, "Set Camera Target");
        cam.Follow = controller.transform;

        // 4) 방 연결 + 큰 방 구역 자동 생성
        float viewH = cam.Lens.OrthographicSize * 2f;
        float viewW = viewH * Aspect;
        int rooms = 0, made = 0;
        string log = "";

        foreach (Collider2D col in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!col.gameObject.name.StartsWith(RoomPrefix))
                continue;
            rooms++;

            RoomCameraZone zone = col.GetComponent<RoomCameraZone>();
            if (zone == null)
                zone = Undo.AddComponent<RoomCameraZone>(col.gameObject);
            SerializedObject zso = new SerializedObject(zone);
            zso.FindProperty("controller").objectReferenceValue = controller;
            zso.ApplyModifiedProperties();

            if (col.GetComponentInChildren<CameraSection>(true) != null)
            {
                log += $"\n  {col.name}: 기존 구역 유지";
                continue;
            }

            Bounds b = col.bounds;
            int nx = Mathf.Max(1, Mathf.CeilToInt(b.size.x / viewW - 0.05f));
            int ny = Mathf.Max(1, Mathf.CeilToInt(b.size.y / viewH - 0.05f));
            if (nx == 1 && ny == 1)
            {
                log += $"\n  {col.name}: 화면에 들어옴 → 방 중심 고정";
                continue;
            }

            float cw = b.size.x / nx, ch = b.size.y / ny;
            for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++)
            {
                GameObject go = new GameObject($"CameraSection_{y}_{x}");
                Undo.RegisterCreatedObjectUndo(go, "Create CameraSection");
                go.transform.SetParent(col.transform, false);
                go.transform.position = new Vector3(b.min.x + cw * (x + 0.5f), b.min.y + ch * (y + 0.5f), 0f);
                go.AddComponent<CameraSection>().size = new Vector2(cw, ch);
                made++;
            }
            log += $"\n  {col.name}: 구역 {nx}x{ny} 생성";
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        Debug.Log($"[RoomCameraSetup] 완료: 방 {rooms}개, 구역 {made}개 생성.{log}\n마음에 안 들면 Ctrl+Z.");
    }
}
