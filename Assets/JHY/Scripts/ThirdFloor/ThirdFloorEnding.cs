using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 3층 연출 3 (엔딩): 마지막 방(Boundery_Hoal (14))에서 가족들 앞에 다가가면
// 플레이어가 멈추고 → 심장이 점점 빨리 뛰다가 → 괴물로 변신 → 암전 → 엔딩 문구 → 타이틀(Intro)로 이동.
public class ThirdFloorEnding : MonoBehaviour
{
    [Header("발동")]
    [Tooltip("가족들이 서 있는 곳 (Family 오브젝트). 여기에서 triggerDistance 안으로 들어오면 엔딩 시작")]
    public Transform familyCenter;
    public float triggerDistance = 5f;

    [Header("참조")]
    public Player player;
    [Tooltip("플레이어 그림 (avatar 의 SpriteRenderer)")]
    public SpriteRenderer playerVisual;
    public EnemyDirector director;
    public ChestHeartGlow heartGlow;

    [Header("심장 박동 (변신 전)")]
    [Tooltip("멈춘 뒤 첫 박동까지 기다리는 시간")]
    public float startDelay = 1.2f;
    [Tooltip("박동 사이 간격. 점점 짧아짐")]
    public float[] beatIntervals = { 1.4f, 1.0f, 0.7f, 0.45f, 0.3f };

    [Header("변신")]
    [Tooltip("player_transform_00 ~ 14 (순서대로)")]
    public Sprite[] transformFrames;
    public float transformFps = 7f;
    [Tooltip("변신이 끝난 괴물 모습을 보여 주는 시간")]
    public float holdAfterTransform = 2f;
    public AudioClip transformSound;
    [Range(0f, 1f)] public float transformVolume = 1f;

    [Header("암전 / 엔딩 문구")]
    public float fadeTime = 2f;
    [TextArea] public string endingText = "그날 밤, 저택의 가족은 한 명 더 늘었다.";
    [Tooltip("비우면 씬에 있는 한글 글꼴을 찾아 씀")]
    public TMP_FontAsset endingFont;
    public float textFadeTime = 1.5f;
    public float textHoldTime = 3.5f;

    [Header("타이틀로")]
    public string titleSceneName = "Intro";

    private bool _started;

    private void Update()
    {
        if (_started || player == null || familyCenter == null) return;
        if (Vector2.Distance(player.transform.position, familyCenter.position) > triggerDistance) return;

        _started = true;
        StartCoroutine(EndingRoutine());
    }

    private IEnumerator EndingRoutine()
    {
        FreezeWorld();

        if (player.AnimCompo != null)
            player.AnimCompo.Face(((Vector2)familyCenter.position - (Vector2)player.transform.position).normalized);

        if (heartGlow != null) heartGlow.Active = false;   // 방 기준 랜덤 박동은 끄고 여기서 직접 뛰게 함

        yield return new WaitForSeconds(startDelay);

        // 1) 심장이 점점 세고 빠르게
        for (int i = 0; i < beatIntervals.Length; i++)
        {
            float strength = Mathf.Lerp(0.8f, 1.6f, beatIntervals.Length <= 1 ? 1f : (float)i / (beatIntervals.Length - 1));
            if (heartGlow != null) yield return heartGlow.Beat(strength);
            yield return new WaitForSeconds(beatIntervals[i]);
        }

        // 2) 변신
        if (transformSound != null)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySFX(transformSound, transformVolume);
            else AudioSource.PlayClipAtPoint(transformSound, player.transform.position, transformVolume);
        }

        if (playerVisual != null && transformFrames != null && transformFrames.Length > 0)
        {
            Animator anim = playerVisual.GetComponent<Animator>();
            if (anim != null) anim.enabled = false;
            playerVisual.flipX = false;

            float frameTime = 1f / Mathf.Max(1f, transformFps);
            for (int i = 0; i < transformFrames.Length; i++)
            {
                if (transformFrames[i] != null) playerVisual.sprite = transformFrames[i];
                // 앞쪽(사람 모습)에서는 가슴 빛이 계속 강해지고, 괴물이 되면서 사그라든다
                float k = i < transformFrames.Length / 2 ? 1f + i * 0.15f : Mathf.Max(0f, 1.5f - (i - transformFrames.Length / 2) * 0.3f);
                if (heartGlow != null) heartGlow.Apply(k);
                yield return new WaitForSeconds(frameTime);
            }
            if (heartGlow != null) heartGlow.Apply(0f);
            playerVisual.color = Color.white;
        }

        yield return new WaitForSeconds(holdAfterTransform);

        // 3) 암전 → 문구 → 타이틀
        Image black;
        TextMeshProUGUI text;
        BuildOverlay(out black, out text);

        if (SoundManager.Instance != null) SoundManager.Instance.StopBGM(fadeTime);

        yield return FadeGraphic(black, 0f, 1f, fadeTime);
        if (SoundManager.Instance != null) SoundManager.Instance.StopAllLoops(0.5f);

        if (text != null && !string.IsNullOrEmpty(endingText))
        {
            yield return FadeGraphic(text, 0f, 1f, textFadeTime);
            yield return new WaitForSeconds(textHoldTime);
            yield return FadeGraphic(text, 1f, 0f, textFadeTime);
        }

        yield return new WaitForSeconds(0.5f);
        SceneManager.LoadScene(titleSceneName);
    }

    // 플레이어 조작, 장기 능력, 적을 모두 멈춘다
    private void FreezeWorld()
    {
        player.enabled = false;
        if (player.MoveCompo != null) player.MoveCompo.SetDir(Vector2.zero);
        if (player.AnimCompo != null) player.AnimCompo.SetAnimation(Vector2.zero);

        PlayerInterecttion_JCY interact = player.GetComponent<PlayerInterecttion_JCY>();
        if (interact != null) interact.enabled = false;

        foreach (OragansManager_JCY m in FindObjectsByType<OragansManager_JCY>(FindObjectsSortMode.None)) m.enabled = false;
        foreach (Leg_JCY leg in FindObjectsByType<Leg_JCY>(FindObjectsSortMode.None)) leg.enabled = false;

        if (director != null)
        {
            if (director.IsChasing) director.EndChase();
            director.enabled = false;
        }

        // 적 오브젝트를 통째로 끈다 (RoomAppear 등 다시 소환하는 스크립트까지 같이 멈춤)
        foreach (AbstractEnemy e in FindObjectsByType<AbstractEnemy>(FindObjectsSortMode.None))
        {
            e.StopMove();
            e.gameObject.SetActive(false);
        }
    }

    private void BuildOverlay(out Image black, out TextMeshProUGUI text)
    {
        GameObject canvasGo = new GameObject("EndingOverlay");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject blackGo = new GameObject("Black");
        blackGo.transform.SetParent(canvasGo.transform, false);
        black = blackGo.AddComponent<Image>();
        black.color = new Color(0f, 0f, 0f, 0f);
        black.raycastTarget = true;   // 엔딩 중 다른 UI 클릭 막기
        Stretch(black.rectTransform);

        text = null;
        TMP_FontAsset font = endingFont != null ? endingFont : FindKoreanFont();
        GameObject textGo = new GameObject("EndingText");
        textGo.transform.SetParent(canvasGo.transform, false);
        text = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = endingText;
        text.fontSize = 56f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.85f, 0.15f, 0.15f, 0f);
        text.raycastTarget = false;
        Stretch(text.rectTransform);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // 씬의 대화창 등에서 한글이 나오는 글꼴을 찾는다
    private static TMP_FontAsset FindKoreanFont()
    {
        TMP_FontAsset any = null;
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.font == null) continue;
            if (any == null) any = t.font;
            if (t.font.HasCharacter('가', true)) return t.font;
        }
        return any;
    }

    private static IEnumerator FadeGraphic(Graphic g, float from, float to, float time)
    {
        if (g == null) yield break;
        Color c = g.color;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / time);
            g.color = c;
            yield return null;
        }
        c.a = to;
        g.color = c;
    }

    private void OnDrawGizmosSelected()
    {
        if (familyCenter == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(familyCenter.position, triggerDistance);
    }
}
