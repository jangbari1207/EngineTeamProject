using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;
using TangentMode = UnityEditor.AnimationUtility.TangentMode;

// Tools > JCY > 집사 사망 컷신 만들기
// 1) 애니메이션 클립 7개를 만든다 (이미 있는 클립은 건드리지 않음 → 직접 고친 내용 보존)
// 2) 타임라인 에셋을 만들고 클립을 순서대로 배치한다
// 3) 열린 씬에 컷신 오브젝트(PlayableDirector, 컷신용 집사)를 만들고 트랙을 연결한다
//
// 컷신 순서
//  2. 양초가 닳아 빛이 줄어든다 (반경 10 → 3)        BD_01_CandleDim
//     줄어든 빛이 계속 흔들림                         BD_02_CandleLow (반복)
//  3. 몸을 꺾는 소리                                  효과음 트랙 (비어 있음)
//  4. 집사가 위에서 불규칙하게 걸어 내려옴             BD_05_ButlerWalk
//  5. 대화                                           대사 마커 (타임라인 멈춤)
//  6. 촛불이 순간 매우 어두워짐 (반경 1)               BD_03_CandleBlackout + BD_06_ButlerTwitch
//  7. 변형되는 소리                                   효과음 트랙 (비어 있음)
//  8. 촛불이 다시 밝아지고 집사는 변형체               BD_04_CandleRelight + BD_07_ButlerDeformed
public static class ButlerDeathCutsceneBuilder_JCY
{
    private const string TimelineFolder = "Assets/JCY/07TimeLine/1F Anim";
    // 클립은 타임라인과 같은 폴더에 둔다 (BD_01 ~ BD_07)
    private const string ClipFolder = TimelineFolder;
    private const string TimelinePath = TimelineFolder + "/ButlerDeathCutscene.playable";
    private const string ButlerPrefabPath = "Assets/JCY/05 Prefab/Butler_JCY.prefab";
    private const string MonsterPrefabPath = "Assets/JHY/EnemyPrefab/Enemy.prefab";

    private const string DirectorObjectName = "ButlerDeathCutscene";
    private const string ButlerObjectName = "CutsceneButler";
    private const string TimelineParentName = "TimeLine";

    // 컷신용 집사 안의 경로 (클립이 이 경로로 움직인다)
    private const string BodyPath = "Body";
    private const string NormalPath = "Body/Normal";
    private const string DeformedPath = "Body/Deformed";

    // 빛 반경 (타일 = 1 유닛)
    private const float FullRadius = 10f;
    private const float LowRadius = 3f;
    private const float DarkRadius = 1f;

    // 집사가 걸어 내려오는 거리 (도착점 = 기존 집사 생성 위치)
    private const float WalkDistance = 6f;

    // 타임라인 배치 (초)
    private const double DimStart = 0.0, DimEnd = 2.5;
    private const double WalkStart = 3.5;
    private const double TalkTime = 7.8;
    private const double BlackoutStart = 8.3, BlackoutEnd = 9.8;
    private const double CutsceneEnd = 12.5;

    [MenuItem("Tools/JCY/집사 사망 컷신 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        Eye_JCY eye = Object.FindFirstObjectByType<Eye_JCY>(FindObjectsInactive.Include);
        if (eye == null || eye.StoryLight == null)
        {
            Debug.LogError("열린 씬에서 Eye_JCY 또는 플레이어 시야 빛(Light2D)을 찾지 못했습니다. 1층 씬을 열고 다시 실행하세요.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath) != null &&
            !EditorUtility.DisplayDialog("집사 사망 컷신",
                "ButlerDeathCutscene.playable 이 이미 있습니다.\n새로 만들면 타임라인에서 직접 바꾼 배치는 사라집니다.\n(애니메이션 클립 파일은 그대로 둡니다)",
                "새로 만들기", "취소"))
            return;

        Dictionary<string, AnimationClip> clips = BuildClips();
        TimelineAsset timeline = CreateTimeline(out AnimationTrack candleTrack, out AnimationTrack butlerTrack, out AudioTrack sfxTrack);

        MainHallButlerReturn_JCY trigger = Object.FindFirstObjectByType<MainHallButlerReturn_JCY>(FindObjectsInactive.Include);
        TalkTextSO lastWords = null;
        Transform spawnPoint = null;
        if (trigger != null)
        {
            SerializedObject triggerSO = new SerializedObject(trigger);
            lastWords = triggerSO.FindProperty("butlerLastWords").objectReferenceValue as TalkTextSO;
            spawnPoint = triggerSO.FindProperty("butlerSpawnPoint").objectReferenceValue as Transform;
        }

        PlaceClips(timeline, candleTrack, butlerTrack, clips, lastWords);

        // ── 씬 세팅 ──
        GameObject directorObject = FindOrCreateDirectorObject(scene);
        PlayableDirector director = GetOrAdd<PlayableDirector>(directorObject);
        ButlerDeathCutscene_JCY cutscene = GetOrAdd<ButlerDeathCutscene_JCY>(directorObject);
        AudioSource sfxSource = GetOrAdd<AudioSource>(directorObject);

        Undo.RecordObject(director, "집사 사망 컷신 세팅");
        director.playableAsset = timeline;
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.None;

        Undo.RecordObject(sfxSource, "집사 사망 컷신 세팅");
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        Vector3 arrivePosition = spawnPoint != null ? spawnPoint.position : directorObject.transform.position;
        GameObject butler = FindOrCreateCutsceneButler(directorObject.transform, arrivePosition);

        Animator butlerAnimator = GetOrAdd<Animator>(butler);
        Animator lightAnimator = GetOrAdd<Animator>(eye.StoryLight.gameObject);

        director.SetGenericBinding(candleTrack, lightAnimator);
        director.SetGenericBinding(butlerTrack, butlerAnimator);
        director.SetGenericBinding(sfxTrack, sfxSource);
        EditorUtility.SetDirty(director);

        SerializedObject cutsceneSO = new SerializedObject(cutscene);
        cutsceneSO.FindProperty("director").objectReferenceValue = director;
        cutsceneSO.FindProperty("playerEye").objectReferenceValue = eye;
        cutsceneSO.ApplyModifiedProperties();

        if (trigger != null)
        {
            SerializedObject triggerSO = new SerializedObject(trigger);
            triggerSO.FindProperty("deathCutscene").objectReferenceValue = cutscene;
            triggerSO.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning("MainHallButlerReturn_JCY 를 찾지 못해 메인홀 트리거 연결은 건너뛰었습니다. 트리거의 Death Cutscene 칸에 직접 넣어주세요.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = directorObject;
        EditorGUIUtility.PingObject(directorObject);

        Debug.Log($"집사 사망 컷신 세팅 완료: {TimelinePath} (씬 저장은 직접 해주세요)", directorObject);
    }

    // 집사 클립(BD_05~07)은 월드 좌표를 그대로 쓰므로, 선택한 오브젝트를 집사 트랙에 연결하고
    // 트랙·클립의 위치 보정을 꺼서 클립에 적힌 좌표로 움직이게 한다.
    [MenuItem("Tools/JCY/집사 사망 컷신 - 선택한 오브젝트를 집사로 연결")]
    private static void BindSelectedAsButler()
    {
        GameObject target = Selection.activeGameObject;
        if (target == null)
        {
            Debug.LogError("Hierarchy 에서 집사로 쓸 오브젝트를 먼저 선택하세요.");
            return;
        }

        if (target.GetComponent<SpriteRenderer>() == null)
            Debug.LogWarning("선택한 오브젝트에 SpriteRenderer 가 없어 집사 그림이 보이지 않습니다.", target);

        PlayableDirector director = Object.FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(d => d.playableAsset != null && AssetDatabase.GetAssetPath(d.playableAsset) == TimelinePath);
        if (director == null)
        {
            Debug.LogError($"열린 씬에서 {TimelinePath} 을 재생하는 PlayableDirector 를 찾지 못했습니다.");
            return;
        }

        var timeline = (TimelineAsset)director.playableAsset;
        AnimationTrack butlerTrack = timeline.GetOutputTracks().OfType<AnimationTrack>()
            .FirstOrDefault(track => track.GetClips().Any(clip =>
                clip.animationClip != null && clip.animationClip.name.StartsWith("BD_0") &&
                (clip.animationClip.name.Contains("Butler"))));
        if (butlerTrack == null)
        {
            Debug.LogError("타임라인에서 집사 클립(BD_05~07)이 들어 있는 Animation 트랙을 찾지 못했습니다.");
            return;
        }

        Animator animator = GetOrAdd<Animator>(target);

        Undo.RecordObject(butlerTrack, "집사 트랙 연결");
        butlerTrack.trackOffset = TrackOffset.ApplyTransformOffsets;
        butlerTrack.position = Vector3.zero;
        butlerTrack.rotation = Quaternion.identity;
        foreach (TimelineClip clip in butlerTrack.GetClips())
        {
            if (clip.asset is AnimationPlayableAsset playableAsset)
            {
                Undo.RecordObject(playableAsset, "집사 트랙 연결");
                playableAsset.removeStartOffset = false;
                EditorUtility.SetDirty(playableAsset);
            }
        }
        EditorUtility.SetDirty(butlerTrack);
        EditorUtility.SetDirty(timeline);

        Undo.RecordObject(director, "집사 트랙 연결");
        director.SetGenericBinding(butlerTrack, animator);
        EditorUtility.SetDirty(director);

        EditorSceneManager.MarkSceneDirty(target.scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"'{target.name}' 을 집사 트랙에 연결했습니다. 클립에 적힌 월드 좌표대로 움직입니다.", target);
    }

    // ───────────────────────── 애니메이션 클립 ─────────────────────────

    private static Dictionary<string, AnimationClip> BuildClips()
    {
        var clips = new Dictionary<string, AnimationClip>();

        // 2. 양초가 닳아 빛이 줄어든다: 깜빡이며 10 → 3
        clips["dim"] = GetOrCreateClip("BD_01_CandleDim", false, clip =>
        {
            SetLight(clip,
                Curve(TangentMode.ClampedAuto,
                    0f, FullRadius, 0.3f, 9.4f, 0.45f, 9.8f, 0.9f, 7.6f, 1.05f, 8.1f,
                    1.6f, 5.2f, 1.75f, 5.6f, 2.2f, 3.4f, 2.5f, LowRadius),
                Curve(TangentMode.ClampedAuto,
                    0f, 1f, 0.3f, 0.85f, 0.45f, 0.95f, 1.05f, 0.9f, 1.75f, 0.85f, 2.5f, 0.8f));
        });

        // 줄어든 빛이 촛불처럼 흔들림 (반복 재생)
        clips["low"] = GetOrCreateClip("BD_02_CandleLow", true, clip =>
        {
            SetLight(clip,
                Curve(TangentMode.ClampedAuto,
                    0f, LowRadius, 0.35f, 2.85f, 0.6f, 3.1f, 1f, 2.95f, 1.3f, 3.15f, 1.65f, 2.9f, 2f, LowRadius),
                Curve(TangentMode.ClampedAuto,
                    0f, 0.8f, 0.5f, 0.75f, 1.1f, 0.82f, 1.6f, 0.77f, 2f, 0.8f));
        });

        // 6. 촛불이 순간 매우 어두워짐: 0.08초 만에 3 → 1, 그대로 버팀
        clips["blackout"] = GetOrCreateClip("BD_03_CandleBlackout", false, clip =>
        {
            SetLight(clip,
                Curve(TangentMode.Linear,
                    0f, LowRadius, 0.08f, DarkRadius, 0.5f, 0.9f, 0.9f, 1.05f, 1.5f, DarkRadius),
                Curve(TangentMode.Linear,
                    0f, 0.8f, 0.08f, 0.5f, 1.5f, 0.5f));
        });

        // 8. 촛불이 다시 밝아짐: 한 번 머뭇거린 뒤 1 → 3
        clips["relight"] = GetOrCreateClip("BD_04_CandleRelight", false, clip =>
        {
            SetLight(clip,
                Curve(TangentMode.ClampedAuto,
                    0f, DarkRadius, 0.15f, 1.4f, 0.25f, 1.1f, 0.6f, 3.4f, 1f, LowRadius),
                Curve(TangentMode.ClampedAuto,
                    0f, 0.5f, 0.6f, 0.9f, 1f, 0.8f));
        });

        // 4. 집사가 위에서 불규칙한 속도로 걸어 내려옴 (걷다 멈칫, 휘청이며 쏠림)
        clips["walk"] = GetOrCreateClip("BD_05_ButlerWalk", false, clip =>
        {
            SetBody(clip,
                Curve(TangentMode.ClampedAuto,
                    0f, 0f, 1f, 0.15f, 1.5f, -0.1f, 2.5f, 0.05f, 2.9f, -0.12f, 4f, 0f),
                Curve(TangentMode.ClampedAuto,
                    0f, 0f, 0.7f, -0.9f, 1.2f, -1f, 1.5f, -2f, 2.3f, -2.3f, 2.5f, -2.35f,
                    2.9f, -3.8f, 3.5f, -4.6f, 4f, -WalkDistance));
            SetForms(clip, 4f, normalActive: true);
        });

        // 6~7. 어둠 속에서 몸이 비틀리고 경련함
        clips["twitch"] = GetOrCreateClip("BD_06_ButlerTwitch", false, clip =>
        {
            HoldBody(clip, 1.5f);
            SetForms(clip, 1.5f, normalActive: true);

            var random = new System.Random(7);
            float Jitter(float amount) => (float)(random.NextDouble() * 2.0 - 1.0) * amount;

            var times = new List<float>();
            for (float t = 0f; t < 1.5f; t += 0.04f + (float)random.NextDouble() * 0.06f)
                times.Add(t);
            times.Add(1.5f);

            float[] Keys(Func<float, float> value)
            {
                var keys = new List<float>();
                for (int i = 0; i < times.Count; i++)
                {
                    bool edge = i == 0 || i == times.Count - 1;
                    keys.Add(times[i]);
                    keys.Add(edge ? value(0f) : value(1f));
                }
                return keys.ToArray();
            }

            // 뒤로 갈수록 심해지도록 세기를 시간에 비례
            int index = 0;
            float Strength() => Mathf.Lerp(0.4f, 1f, (float)index++ / times.Count);

            index = 0; float[] posX = Keys(s => s * Jitter(0.08f) * Strength());
            index = 0; float[] posY = Keys(s => s * Jitter(0.05f) * Strength());
            index = 0; float[] rotZ = Keys(s => s * Jitter(12f) * Strength());
            index = 0; float[] scaleX = Keys(s => 1f + s * Jitter(0.15f) * Strength());
            index = 0; float[] scaleY = Keys(s => 1f + s * Jitter(0.12f) * Strength());

            SetVector(clip, NormalPath, "m_LocalPosition",
                Curve(TangentMode.Linear, posX), Curve(TangentMode.Linear, posY), Constant(1.5f, 0f));
            SetVector(clip, NormalPath, "localEulerAnglesRaw",
                Constant(1.5f, 0f), Constant(1.5f, 0f), Curve(TangentMode.Linear, rotZ));
            SetVector(clip, NormalPath, "m_LocalScale",
                Curve(TangentMode.Linear, scaleX), Curve(TangentMode.Linear, scaleY), Constant(1.5f, 1f));
        });

        // 8. 완전한 변형체: 튀어나오듯 커졌다가 자리 잡고 천천히 숨 쉼
        clips["deformed"] = GetOrCreateClip("BD_07_ButlerDeformed", false, clip =>
        {
            HoldBody(clip, 2f);
            SetForms(clip, 2f, normalActive: false);
            AnimationCurve scale = Curve(TangentMode.ClampedAuto,
                0f, 1.25f, 0.15f, 0.95f, 0.3f, 1.05f, 0.5f, 1f, 1.25f, 1.03f, 2f, 1f);
            SetVector(clip, DeformedPath, "m_LocalScale", scale, scale, Constant(2f, 1f));
        });

        return clips;
    }

    private static AnimationClip GetOrCreateClip(string name, bool loop, Action<AnimationClip> build)
    {
        string path = $"{ClipFolder}/{name}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null)
            return clip;

        clip = new AnimationClip { name = name, frameRate = 60f };
        build(clip);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // 빛 오브젝트 자신(경로 "")의 Light2D 반경·세기
    private static void SetLight(AnimationClip clip, AnimationCurve radius, AnimationCurve intensity)
    {
        SetCurve(clip, "", typeof(Light2D), "m_PointLightOuterRadius", radius);
        SetCurve(clip, "", typeof(Light2D), "m_Intensity", intensity);
    }

    private static void SetBody(AnimationClip clip, AnimationCurve x, AnimationCurve y)
    {
        float length = Mathf.Max(x[x.length - 1].time, y[y.length - 1].time);
        SetVector(clip, BodyPath, "m_LocalPosition", x, y, Constant(length, 0f));
    }

    // 걷기가 끝난 자리(도착점)에 몸을 고정
    private static void HoldBody(AnimationClip clip, float length)
    {
        SetBody(clip, Constant(length, 0f), Constant(length, -WalkDistance));
    }

    // 원래 모습 / 변형체 중 하나만 보이게
    private static void SetForms(AnimationClip clip, float length, bool normalActive)
    {
        SetCurve(clip, NormalPath, typeof(GameObject), "m_IsActive", Constant(length, normalActive ? 1f : 0f));
        SetCurve(clip, DeformedPath, typeof(GameObject), "m_IsActive", Constant(length, normalActive ? 0f : 1f));
    }

    private static void SetVector(AnimationClip clip, string path, string property,
        AnimationCurve x, AnimationCurve y, AnimationCurve z)
    {
        SetCurve(clip, path, typeof(Transform), property + ".x", x);
        SetCurve(clip, path, typeof(Transform), property + ".y", y);
        SetCurve(clip, path, typeof(Transform), property + ".z", z);
    }

    private static void SetCurve(AnimationClip clip, string path, Type type, string property, AnimationCurve curve)
    {
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
    }

    // 시간, 값, 시간, 값 ... 순서로 받는다
    private static AnimationCurve Curve(TangentMode mode, params float[] timeValues)
    {
        var curve = new AnimationCurve();
        for (int i = 0; i + 1 < timeValues.Length; i += 2)
            curve.AddKey(new Keyframe(timeValues[i], timeValues[i + 1]));

        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, mode);
            AnimationUtility.SetKeyRightTangentMode(curve, i, mode);
        }
        return curve;
    }

    private static AnimationCurve Constant(float length, float value)
    {
        return Curve(TangentMode.Constant, 0f, value, length, value);
    }

    // ───────────────────────── 타임라인 ─────────────────────────

    private static TimelineAsset CreateTimeline(out AnimationTrack candleTrack, out AnimationTrack butlerTrack, out AudioTrack sfxTrack)
    {
        if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath) != null)
            AssetDatabase.DeleteAsset(TimelinePath);

        TimelineAsset timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        AssetDatabase.CreateAsset(timeline, TimelinePath);

        candleTrack = timeline.CreateTrack<AnimationTrack>(null, "플레이어 빛 (양초)");
        candleTrack.trackOffset = TrackOffset.ApplySceneOffsets;

        butlerTrack = timeline.CreateTrack<AnimationTrack>(null, "집사");
        butlerTrack.trackOffset = TrackOffset.ApplySceneOffsets;

        sfxTrack = timeline.CreateTrack<AudioTrack>(null, "효과음 (몸 꺾는 소리 2.8초 / 변형 소리 8.4초)");

        timeline.CreateMarkerTrack();
        return timeline;
    }

    private static void PlaceClips(TimelineAsset timeline, AnimationTrack candleTrack, AnimationTrack butlerTrack,
        Dictionary<string, AnimationClip> clips, TalkTextSO lastWords)
    {
        AddClip(candleTrack, clips["dim"], DimStart, DimEnd - DimStart, "2. 양초가 닳음");
        AddClip(candleTrack, clips["low"], DimEnd, BlackoutStart - DimEnd, "약한 촛불");
        AddClip(candleTrack, clips["blackout"], BlackoutStart, BlackoutEnd - BlackoutStart, "6. 순간 암전");
        AddClip(candleTrack, clips["relight"], BlackoutEnd, CutsceneEnd - BlackoutEnd, "8. 다시 밝아짐");

        AddClip(butlerTrack, clips["walk"], WalkStart, BlackoutStart - WalkStart, "4. 집사 등장");
        AddClip(butlerTrack, clips["twitch"], BlackoutStart, BlackoutEnd - BlackoutStart, "7. 변형 중");
        AddClip(butlerTrack, clips["deformed"], BlackoutEnd, CutsceneEnd - BlackoutEnd, "8. 변형체");

        CutsceneTalkMarker_JCY talk = timeline.markerTrack.CreateMarker<CutsceneTalkMarker_JCY>(TalkTime);
        talk.line = lastWords;
        EditorUtility.SetDirty(talk);

        EditorUtility.SetDirty(timeline);
    }

    // 클립 길이보다 길게 놓으면 마지막 모습을 유지한다 (반복 클립은 반복)
    private static void AddClip(AnimationTrack track, AnimationClip clip, double start, double duration, string label)
    {
        TimelineClip timelineClip = track.CreateClip(clip);
        timelineClip.start = start;
        timelineClip.duration = duration;
        timelineClip.displayName = label;
    }

    // ───────────────────────── 씬 오브젝트 ─────────────────────────

    private static GameObject FindOrCreateDirectorObject(Scene scene)
    {
        GameObject parent = scene.GetRootGameObjects().FirstOrDefault(go => go.name == TimelineParentName);
        Transform existing = parent != null
            ? parent.transform.Find(DirectorObjectName)
            : scene.GetRootGameObjects().FirstOrDefault(go => go.name == DirectorObjectName)?.transform;
        if (existing != null)
            return existing.gameObject;

        var directorObject = new GameObject(DirectorObjectName);
        Undo.RegisterCreatedObjectUndo(directorObject, "집사 사망 컷신 세팅");
        if (parent != null)
            directorObject.transform.SetParent(parent.transform, false);
        return directorObject;
    }

    // 컷신용 집사: CutsceneButler(Animator) / Body(걷기) / Normal·Deformed(모습 전환) / Sprite
    // 이미 있으면 위치 등 직접 고친 내용을 지키기 위해 그대로 쓴다
    private static GameObject FindOrCreateCutsceneButler(Transform parent, Vector3 arrivePosition)
    {
        Transform existing = parent.Find(ButlerObjectName);
        if (existing != null)
            return existing.gameObject;

        var root = new GameObject(ButlerObjectName);
        Undo.RegisterCreatedObjectUndo(root, "집사 사망 컷신 세팅");
        root.transform.SetParent(parent, false);
        root.transform.position = arrivePosition + Vector3.up * WalkDistance;

        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);

        CreateForm(body.transform, "Normal", ButlerPrefabPath, Color.white);
        // 변형체 스프라이트를 못 찾으면 집사 스프라이트를 붉게 칠해서 임시로 씀
        if (!CreateForm(body.transform, "Deformed", MonsterPrefabPath, Color.white))
            CreateForm(body.transform, "Deformed", ButlerPrefabPath, new Color(0.6f, 0.1f, 0.1f));

        return root;
    }

    private static bool CreateForm(Transform body, string name, string prefabPath, Color tint)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        SpriteRenderer source = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (source == null)
        {
            Debug.LogWarning($"스프라이트를 찾지 못했습니다: {prefabPath}");
            return false;
        }

        Transform old = body.Find(name);
        if (old != null)
            Object.DestroyImmediate(old.gameObject);

        var form = new GameObject(name);
        form.transform.SetParent(body, false);
        form.SetActive(false); // 타임라인 클립이 켜기 전까지는 안 보임

        var spriteObject = new GameObject("Sprite");
        spriteObject.transform.SetParent(form.transform, false);
        spriteObject.transform.localScale = source.transform.lossyScale;

        SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
        renderer.sprite = source.sprite;
        renderer.sharedMaterial = source.sharedMaterial;
        renderer.color = source.color * tint;
        renderer.flipX = source.flipX;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        return true;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }
}
