using UnityEngine;
using UnityEngine.Rendering.Universal;

// 수조 빛처럼 Light2D 세기와 색을 물결치듯 천천히 흔드는 컴포넌트.
// Light2D 가 붙은 오브젝트에 넣으면 시작할 때의 Intensity / Color 를 기준으로 움직인다.
// AquariumLight_JCY 셰이더(빛줄기, 물빛 무늬)와 같이 쓰면 바닥이 실제로 푸르게 밝아진다.
[RequireComponent(typeof(Light2D))]
public class LightShimmer_JCY : MonoBehaviour
{
    [Tooltip("세기가 흔들리는 폭 (기준 세기에 대한 비율)")]
    [SerializeField, Range(0f, 1f)] private float intensityAmount = 0.18f;
    [Tooltip("흔들리는 속도")]
    [SerializeField, Min(0f)] private float speed = 0.6f;
    [Tooltip("흔들릴 때 섞일 색 (물빛 밝은 쪽)")]
    [SerializeField] private Color shimmerColor = new Color(0.55f, 0.95f, 1f, 1f);
    [Tooltip("색이 섞이는 정도")]
    [SerializeField, Range(0f, 1f)] private float colorAmount = 0.25f;

    private Light2D target;
    private float baseIntensity;
    private Color baseColor;
    private float seed;

    private void Awake()
    {
        target = GetComponent<Light2D>();
        baseIntensity = target.intensity;
        baseColor = target.color;
        seed = Random.value * 100f;
    }

    private void Update()
    {
        float t = Time.time * speed;
        // 느린 물결 + 빠른 잔물결
        float slow = Mathf.PerlinNoise(seed, t) * 2f - 1f;
        float fast = Mathf.PerlinNoise(seed + 37.1f, t * 3.1f) * 2f - 1f;
        float wave = slow * 0.7f + fast * 0.3f;

        target.intensity = baseIntensity * (1f + wave * intensityAmount);
        target.color = Color.Lerp(baseColor, shimmerColor, Mathf.Clamp01(wave * 0.5f + 0.5f) * colorAmount);
    }

    private void OnDisable()
    {
        if (target == null) return;
        target.intensity = baseIntensity;
        target.color = baseColor;
    }
}
