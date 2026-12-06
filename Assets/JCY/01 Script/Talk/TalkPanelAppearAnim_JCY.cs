using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Talk 패널 배경을 Aseprite 프레임 스프라이트로 바꾸고,
/// 패널이 나타날 때 등장 애니메이션(프레임 재생)을 보여준다. Skip() 으로 즉시 마지막 프레임으로 넘길 수 있다.
/// TalkPanel(Image) 오브젝트에 붙여서 사용.
/// </summary>
[DisallowMultipleComponent]
public class TalkPanelAppearAnim_JCY : MonoBehaviour
{
    private const string DefaultFramesPath = "Assets/JCY/02 Sprite/Talk/05-candle-appear-600ms (2).aseprite";

    [Header("프레임 (Frame_1 ~ Frame_N 순서)")]
    [SerializeField] private Sprite[] frames;
    [Tooltip("등장 애니메이션 전체 길이(초)")]
    [SerializeField] private float duration = 0.6f;

    [Header("표시")]
    [Tooltip("프레임을 그릴 Image. 비워두면 패널 맨 뒤에 자동 생성")]
    [SerializeField] private Image frameImage;
    [Tooltip("패널에 원래 붙어있던 Image 배경은 숨김")]
    [SerializeField] private bool hideOriginalImage = true;
    [Tooltip("애니메이션 동안 패널 안의 글자/버튼을 숨기고 끝나면 보여줌")]
    [SerializeField] private bool hideContentWhilePlaying = true;

    private RectTransform _rect;
    private Rect _canvasBounds;
    private readonly List<CanvasGroup> _contentGroups = new List<CanvasGroup>();
    private Coroutine _playRoutine;
    private bool _initialized;
    private bool _skipRequested;

    public bool IsPlaying { get; private set; }
    public bool HasFrames => frames != null && frames.Length > 0;

    private void Awake()
    {
        Init();
    }

    private void Init()
    {
        if (_initialized)
            return;
        _initialized = true;

        _rect = (RectTransform)transform;

        if (hideOriginalImage)
        {
            var original = GetComponent<Image>();
            if (original != null && original != frameImage)
                original.enabled = false;
        }

        if (frameImage == null)
        {
            var go = new GameObject("TalkPanelFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();
            frameImage = go.GetComponent<Image>();
        }

        frameImage.raycastTarget = false;
        frameImage.preserveAspect = false;
        frameImage.type = Image.Type.Simple;

        CalculateCanvasBounds();

        if (hideContentWhilePlaying)
        {
            foreach (Transform child in transform)
            {
                if (child == frameImage.transform)
                    continue;
                var cg = child.GetComponent<CanvasGroup>();
                if (cg == null)
                    cg = child.gameObject.AddComponent<CanvasGroup>();
                _contentGroups.Add(cg);
            }
        }

        if (HasFrames)
            ShowFrame(frames.Length - 1);
    }

    /// <summary>
    /// Aseprite(캔버스 피벗) 스프라이트는 프레임마다 잘려있어서 크기가 다름.
    /// 피벗(=캔버스 하단 중앙)을 기준으로 전체 캔버스 영역을 구해 둔다.
    /// </summary>
    private void CalculateCanvasBounds()
    {
        if (!HasFrames)
            return;

        float minX = float.MaxValue, minY = 0f, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var s in frames)
        {
            if (s == null)
                continue;
            float left = -s.pivot.x;
            float bottom = -s.pivot.y;
            minX = Mathf.Min(minX, left);
            minY = Mathf.Min(minY, bottom);
            maxX = Mathf.Max(maxX, left + s.rect.width);
            maxY = Mathf.Max(maxY, bottom + s.rect.height);
        }

        _canvasBounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    private void ShowFrame(int index)
    {
        var s = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        if (s == null || _canvasBounds.width <= 0f || _canvasBounds.height <= 0f)
            return;

        frameImage.sprite = s;

        float left = (-s.pivot.x - _canvasBounds.xMin) / _canvasBounds.width;
        float bottom = (-s.pivot.y - _canvasBounds.yMin) / _canvasBounds.height;
        float right = left + s.rect.width / _canvasBounds.width;
        float top = bottom + s.rect.height / _canvasBounds.height;

        var rt = frameImage.rectTransform;
        rt.anchorMin = new Vector2(left, bottom);
        rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void SetContentAlpha(float alpha)
    {
        foreach (var cg in _contentGroups)
        {
            if (cg != null)
                cg.alpha = alpha;
        }
    }

    /// <summary>등장 애니메이션 재생. speed 가 있으면 배속에 맞춰 재생.</summary>
    public void Play(Func<float> speed = null)
    {
        Init();
        if (!HasFrames)
            return;

        if (_playRoutine != null)
            StopCoroutine(_playRoutine);
        _playRoutine = StartCoroutine(PlayRoutine(speed));
    }

    /// <summary>애니메이션을 건너뛰고 마지막 프레임으로.</summary>
    public void Skip()
    {
        if (IsPlaying)
            _skipRequested = true;
    }

    public IEnumerator WaitUntilDone()
    {
        while (IsPlaying)
            yield return null;
    }

    private IEnumerator PlayRoutine(Func<float> speed)
    {
        IsPlaying = true;
        _skipRequested = false;
        if (hideContentWhilePlaying)
            SetContentAlpha(0f);

        float total = Mathf.Max(0.01f, duration);
        float elapsed = 0f;
        ShowFrame(0);

        while (elapsed < total && !_skipRequested)
        {
            yield return null;
            float mul = speed != null ? Mathf.Max(0.01f, speed()) : 1f;
            elapsed += TalkManager.TalkDeltaTime * mul;   // 대사 중엔 timeScale 0 이라 실제 시간 사용
            int index = Mathf.FloorToInt(elapsed / total * frames.Length);
            ShowFrame(Mathf.Min(index, frames.Length - 1));
        }

        Finish();
    }

    private void Finish()
    {
        ShowFrame(frames.Length - 1);
        if (hideContentWhilePlaying)
            SetContentAlpha(1f);
        IsPlaying = false;
        _skipRequested = false;
        _playRoutine = null;
    }

    private void OnDisable()
    {
        if (IsPlaying && HasFrames)
            Finish();
    }

#if UNITY_EDITOR
    private void Reset()
    {
        LoadFramesFromAseprite();
    }

    [ContextMenu("Aseprite 프레임 불러오기")]
    private void LoadFramesFromAseprite()
    {
        var sprites = new List<Sprite>();
        foreach (var obj in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(DefaultFramesPath))
        {
            if (obj is Sprite s && s.name.StartsWith("Frame_"))
                sprites.Add(s);
        }

        if (sprites.Count == 0)
        {
            Debug.LogWarning($"[TalkPanelAppearAnim] 프레임을 찾지 못함: {DefaultFramesPath}", this);
            return;
        }

        sprites.Sort((a, b) => FrameNumber(a.name).CompareTo(FrameNumber(b.name)));
        UnityEditor.Undo.RecordObject(this, "Load Talk Panel Frames");
        frames = sprites.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
    }

    private static int FrameNumber(string spriteName)
    {
        int idx = spriteName.LastIndexOf('_');
        return idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int n) ? n : 0;
    }
#endif
}
