using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 눈 HUD '물결' 모드 설정값 (OrganHudPanel_JCY 인스펙터에 표시). 높이 단위는 스프라이트 픽셀 줄, 폭 단위는 픽셀 칸.
/// </summary>
[Serializable]
public class HudWaterSettings_JCY
{
    [Header("전체")]
    [Tooltip("모든 움직임의 세기 배율 (0 = 잔잔함)")]
    [Range(0f, 3f)] public float strength = 1f;
    [Tooltip("모든 움직임의 빠르기 배율")]
    [Range(0.1f, 3f)] public float speed = 1f;

    [Header("출렁임 (통을 가볍게 흔드는 느낌)")]
    [Tooltip("좌우로 기울며 출렁이는 정도 (수면 양 끝이 오르내리는 픽셀 줄 수)")]
    [Min(0f)] public float sloshRows = 1.5f;
    [Tooltip("좌우 출렁임 방향이 바뀌는 빠르기 (초당 대략 횟수, 불규칙하게 변함)")]
    [Min(0.01f)] public float sloshFrequency = 0.45f;
    [Tooltip("수면 전체가 위아래로 오르내리는 높이 (픽셀 줄 수)")]
    [Min(0f)] public float bobRows = 0.6f;
    [Tooltip("여기저기서 생겨 서로 부딪히는 작은 잔물결 세기 (픽셀 줄 수)")]
    [Min(0f)] public float rippleRows = 0.7f;
    [Tooltip("초당 잔물결이 생기는 평균 횟수")]
    [Min(0f)] public float ripplesPerSecond = 5f;

    [Header("좌우 흔들림 / 파도 (수면이 __/ 처럼 기울고 옆으로 일렁임)")]
    [Tooltip("통이 좌우로 흔들흔들 기울 때 수면 양 끝이 오르내리는 높이 (픽셀 줄 수)")]
    [Min(0f)] public float rockRows = 2f;
    [Tooltip("초당 좌우로 왔다갔다 하는 횟수 (조금씩 불규칙하게 변함)")]
    [Min(0.01f)] public float rockFrequency = 0.6f;
    [Tooltip("수면을 따라 옆으로 밀려가는 파도 높이 (픽셀 줄 수)")]
    [Min(0f)] public float swellRows = 1f;
    [Tooltip("파도 한 개의 길이 (픽셀 칸 수)")]
    [Min(1f)] public float swellLength = 10f;
    [Tooltip("파도가 옆으로 밀려가는 빠르기 (초당 픽셀 칸 수). 통이 기우는 쪽을 따라 왼쪽 / 오른쪽으로 오간다")]
    [Min(0f)] public float swellSpeed = 8f;

    [Header("첨벙 (가끔 물이 솟구쳤다 떨어짐)")]
    [Tooltip("첨벙 사이 최소 간격 (초)")]
    [Min(0.1f)] public float splashIntervalMin = 1.2f;
    [Tooltip("첨벙 사이 최대 간격 (초). 이 사이에서 매번 무작위")]
    [Min(0.1f)] public float splashIntervalMax = 3.5f;
    [Tooltip("물이 솟구치는 높이 (픽셀 줄 수)")]
    [Min(0f)] public float splashRows = 3f;
    [Tooltip("솟구치는 폭 (픽셀 칸 수)")]
    [Min(1f)] public float splashWidth = 3f;
    [Tooltip("첨벙할 때 물방울이 튈 확률")]
    [Range(0f, 1f)] public float dropletChance = 0.65f;
    [Tooltip("한 번에 튀는 물방울 최대 개수")]
    [Range(0, 4)] public int maxDropletsPerSplash = 2;
    [Tooltip("물방울이 수면 위로 튀어 오르는 최대 높이 (픽셀 줄 수)")]
    [Min(0f)] public float dropletRows = 4f;
    [Tooltip("물방울을 끌어내리는 중력 (픽셀 줄 / 초²)")]
    [Min(1f)] public float gravity = 70f;

    [Header("물 성질")]
    [Tooltip("물결이 옆으로 퍼져나가는 빠르기 (초당 픽셀 칸 수)")]
    [Min(1f)] public float spreadSpeed = 22f;
    [Tooltip("솟은 물이 제자리로 돌아오려는 힘. 클수록 빠르게 출렁임")]
    [Min(1f)] public float stiffness = 30f;
    [Tooltip("물결이 잦아드는 빠르기")]
    [Min(0f)] public float damping = 1.4f;

    [Header("기력이 줄어들 때")]
    [Tooltip("기력이 줄어든 순간 바로 첨벙하고, 세기가 이만큼 더해진다 (배율)")]
    [Min(0f)] public float drainBoost = 1.2f;
    [Tooltip("더해진 세기가 잦아드는 빠르기")]
    [Min(0.1f)] public float drainDamping = 1.5f;

    [Header("색")]
    [Tooltip("수면 바로 아래 밝은 줄 색 (a = 진하기, 0 이면 줄 없음)")]
    public Color surfaceColor = new Color(1f, 0.6f, 0.6f, 0.6f);
    [Tooltip("튀는 물방울 색 (a = 진하기, 0 이면 게이지 원래 색)")]
    public Color dropletColor = new Color(1f, 0.5f, 0.5f, 0.5f);
}

/// <summary>
/// 눈 HUD 기력 게이지의 수면을 세로 기둥(픽셀 칸)마다 높이로 시뮬레이션한다.
/// - 기둥끼리 서로 당겨서 물결이 양옆으로 퍼지고 부딪힌다 (1차원 파동)
/// - 느린 노이즈로 통을 좌우로 흔들고 / 수면 전체를 오르내리게 해서 규칙적으로 반복돼 보이지 않게 한다
/// - 무작위 간격으로 일부가 솟구쳤다가 떨어지며(첨벙) 물방울이 튄다. 물방울이 떨어진 자리에서 다시 잔물결이 퍼진다
/// 시간이 계속 흐르는 시뮬레이션이라 반복 이음매 없이 끝없이 이어진다.
/// </summary>
public class HudWaterSim_JCY
{
    public const int MaxDrops = 8;

    private const float StepTime = 1f / 120f;
    private const int MaxStepsPerFrame = 24;

    /// <summary>기둥별 수면 높이 (기본 수면에서 위로 몇 줄)</summary>
    public readonly float[] Heights;
    /// <summary>물방울 (x = 기둥 위치, y = 바닥에서 몇 줄, z = 1 이면 보임)</summary>
    public readonly Vector4[] Drops = new Vector4[MaxDrops];

    public int Columns { get; }
    /// <summary>수면 전체 오르내림 (줄)</summary>
    public float Bob { get; private set; }
    /// <summary>오르내림 노이즈 값 (-1 ~ 1, HUD 전체 흔들기에 사용)</summary>
    public float BobWave { get; private set; }
    /// <summary>지금 통이 기운 방향 (-1 ~ 1, HUD 전체 흔들기에 사용)</summary>
    public float Slosh { get; private set; }
    /// <summary>세기 (기력이 줄어든 직후에 커짐)</summary>
    public float Energy { get; private set; } = 1f;
    /// <summary>좌우 흔들림 값 (-1 ~ 1, 양수 = 오른쪽이 올라감)</summary>
    public float Rock { get; private set; }

    private readonly float[] simHeights;   // 물리 계산(퍼짐 / 첨벙 / 잔물결)만의 수면 높이
    private float rockPhase;
    private float swellOffset;
    private readonly float seedRock;
    private readonly float[] velocity;
    private readonly float[] accel;
    private readonly Vector2[] dropVelocity = new Vector2[MaxDrops];

    private readonly float seedSlosh, seedSlosh2, seedBob;
    private float time;
    private float accumulator;
    private float splashTimer;
    private float rippleTimer;
    private float excite;
    private bool splashNow;

    public HudWaterSim_JCY(int columns)
    {
        Columns = Mathf.Max(2, columns);
        Heights = new float[Columns];
        simHeights = new float[Columns];
        velocity = new float[Columns];
        accel = new float[Columns];

        seedSlosh = Random.Range(0f, 1000f);
        seedSlosh2 = Random.Range(0f, 1000f);
        seedBob = Random.Range(0f, 1000f);
        seedRock = Random.Range(0f, 1000f);
        rockPhase = Random.Range(0f, 2f * Mathf.PI);
        splashTimer = Random.Range(0.3f, 1.2f);
    }

    /// <summary>기력이 줄어든 순간 : 바로 첨벙하고 잠깐 더 세게 출렁인다</summary>
    public void Excite()
    {
        excite = 1f;
        splashNow = true;
    }

    /// <param name="baseRows">기본 수면 높이 (바닥에서 몇 줄). 물방울이 떨어질 곳 계산용</param>
    public void Tick(float deltaTime, HudWaterSettings_JCY s, float baseRows)
    {
        accumulator += Mathf.Max(0f, deltaTime) * s.speed;
        int steps = 0;
        while (accumulator >= StepTime)
        {
            Step(StepTime, s, baseRows);
            accumulator -= StepTime;
            if (++steps >= MaxStepsPerFrame)
            {
                accumulator = 0f; // 프레임이 크게 밀리면 따라잡지 않고 버린다
                break;
            }
        }
    }

    private void Step(float dt, HudWaterSettings_JCY s, float baseRows)
    {
        time += dt;
        excite *= Mathf.Exp(-s.drainDamping * dt);
        Energy = s.strength * (1f + excite * s.drainBoost);

        int n = Columns;
        float k = s.stiffness;
        float omega = Mathf.Sqrt(k);
        float spread = Mathf.Min(s.spreadSpeed, 0.9f / dt); // 너무 크면 계산이 터지므로 제한
        float spread2 = spread * spread;

        // 통을 좌우로 흔드는 힘 : 느린 노이즈 두 개를 겹쳐 불규칙하게
        Slosh = Mathf.Clamp(Noise(time * s.sloshFrequency, seedSlosh) * 0.75f +
                            Noise(time * s.sloshFrequency * 2.7f, seedSlosh2) * 0.25f, -1f, 1f);
        float sloshAccel = k * s.sloshRows * Slosh * Energy;

        BobWave = Noise(time * 0.55f, seedBob) * 0.7f + Noise(time * 1.45f, seedBob + 37.1f) * 0.3f;
        Bob = BobWave * s.bobRows * Energy;

        // 기둥끼리 당기는 힘(퍼짐) + 제자리로 돌아오는 힘 + 감쇠 + 흔드는 힘
        for (int i = 0; i < n; i++)
        {
            float h = simHeights[i];
            float left = simHeights[i > 0 ? i - 1 : 0];        // 벽에서는 물결이 반사된다
            float right = simHeights[i < n - 1 ? i + 1 : n - 1];
            float x = (i + 0.5f) / n * 2f - 1f;
            accel[i] = spread2 * (left + right - 2f * h) - k * h - s.damping * velocity[i] + sloshAccel * x;
        }

        float meanH = 0f, meanV = 0f;
        for (int i = 0; i < n; i++)
        {
            velocity[i] += accel[i] * dt;
            simHeights[i] += velocity[i] * dt;
            meanH += simHeights[i];
            meanV += velocity[i];
        }

        // 물의 양은 그대로 (솟은 만큼 다른 곳이 낮아짐)
        meanH /= n;
        meanV /= n;
        for (int i = 0; i < n; i++)
        {
            simHeights[i] -= meanH;
            velocity[i] -= meanV;
        }

        ApplyRockAndSwell(dt, s);

        // 여기저기 작은 잔물결 (무작위 위치 / 방향 / 세기)
        if (s.ripplesPerSecond > 0f && s.rippleRows > 0f)
        {
            rippleTimer -= dt;
            while (rippleTimer <= 0f)
            {
                rippleTimer += -Mathf.Log(Mathf.Max(1e-4f, Random.value)) / s.ripplesPerSecond;
                int c = Random.Range(0, n);
                float sign = Random.value < 0.5f ? -1f : 1f;
                velocity[c] += sign * s.rippleRows * omega * 2f * Random.Range(0.4f, 1f) * Energy;
            }
        }

        // 첨벙
        splashTimer -= dt;
        if (splashNow || splashTimer <= 0f)
        {
            splashNow = false;
            splashTimer = Random.Range(s.splashIntervalMin, Mathf.Max(s.splashIntervalMin, s.splashIntervalMax));
            Splash(s, omega, baseRows);
        }

        StepDrops(dt, s, omega, baseRows);
    }

    // 통을 좌우로 흔들흔들 기울이고 (수면이 __/ , \__ 로 번갈아 기움)
    // 수면을 따라 파도가 기우는 쪽으로 밀려갔다 돌아오게 한다. 결과 = 물리 계산 높이 + 이 값 → Heights
    private void ApplyRockAndSwell(float dt, HudWaterSettings_JCY s)
    {
        int n = Columns;

        // 좌우 왕복 : 사인파에 느린 노이즈를 섞어 빠르기 / 크기가 매번 조금씩 달라지게
        float speedJitter = 1f + 0.35f * Noise(time * 0.23f, seedRock);
        rockPhase += dt * 2f * Mathf.PI * s.rockFrequency * speedJitter;
        float rockSize = 0.75f + 0.25f * Noise(time * 0.31f, seedRock + 19.7f);
        float rock = Mathf.Sin(rockPhase) * rockSize;
        float rockVelocity = Mathf.Cos(rockPhase); // 지금 기우는 방향으로 파도를 민다
        Rock = rock;

        swellOffset += dt * s.swellSpeed * rockVelocity;
        float swellLength = Mathf.Max(1f, s.swellLength);

        float mean = 0f;
        for (int i = 0; i < n; i++)
        {
            float x = (i + 0.5f) / n * 2f - 1f;
            float tilt = s.rockRows * rock * x;
            float swell = s.swellRows * Mathf.Sin(2f * Mathf.PI * (i - swellOffset) / swellLength);
            float extra = (tilt + swell) * Energy;
            Heights[i] = extra;
            mean += extra;
        }

        // 물의 양은 그대로 (파도 때문에 수면 전체가 뜨거나 가라앉지 않게)
        mean /= n;
        for (int i = 0; i < n; i++)
            Heights[i] = simHeights[i] + Heights[i] - mean;
    }

    private void Splash(HudWaterSettings_JCY s, float omega, float baseRows)
    {
        if (Energy <= 0.001f)
            return; // 세기 0 = 잔잔함

        int n = Columns;
        float center = Random.Range(0.15f, 0.85f) * (n - 1);
        float sigma = Mathf.Max(0.5f, s.splashWidth * 0.5f);
        float power = s.splashRows * omega * 1.6f * Random.Range(0.6f, 1.15f) * Energy;

        for (int i = 0; i < n; i++)
        {
            float d = (i - center) / sigma;
            velocity[i] += power * Mathf.Exp(-0.5f * d * d);
        }

        // 물방울
        if (s.maxDropletsPerSplash <= 0 || s.dropletRows <= 0f || Random.value > s.dropletChance)
            return;

        int count = Random.Range(1, s.maxDropletsPerSplash + 1);
        int col = Mathf.Clamp(Mathf.RoundToInt(center), 0, n - 1);
        for (int c = 0; c < count; c++)
        {
            int slot = FreeDropSlot();
            if (slot < 0)
                break;

            float height = s.dropletRows * Random.Range(0.45f, 1f) * Mathf.Min(Energy, 1.5f);
            float vy = Mathf.Sqrt(2f * s.gravity * Mathf.Max(0.5f, height));
            float vx = Random.Range(-1f, 1f) * Mathf.Max(1f, sigma * 2.5f);
            Drops[slot] = new Vector4(center + Random.Range(-sigma, sigma) * 0.5f, baseRows + Bob + Heights[col] + 0.5f, 1f, 0f);
            dropVelocity[slot] = new Vector2(vx, vy);
        }
    }

    private void StepDrops(float dt, HudWaterSettings_JCY s, float omega, float baseRows)
    {
        int n = Columns;
        for (int d = 0; d < MaxDrops; d++)
        {
            if (Drops[d].z <= 0f)
                continue;

            Vector4 drop = Drops[d];
            Vector2 v = dropVelocity[d];
            v.y -= s.gravity * dt;
            drop.x += v.x * dt;
            drop.y += v.y * dt;

            // 통 벽에 부딪히면 튕긴다 (밖으로 나가지 않게)
            if (drop.x < 0.5f) { drop.x = 0.5f; v.x = Mathf.Abs(v.x) * 0.5f; }
            if (drop.x > n - 0.5f) { drop.x = n - 0.5f; v.x = -Mathf.Abs(v.x) * 0.5f; }

            int col = Mathf.Clamp(Mathf.FloorToInt(drop.x), 0, n - 1);
            float surface = baseRows + Bob + Heights[col];
            if (v.y < 0f && drop.y <= surface)
            {
                // 떨어진 자리에서 잔물결이 퍼진다
                velocity[col] -= s.rippleRows * omega * 1.5f + Mathf.Abs(v.y) * 0.1f;
                drop.z = 0f;
            }

            Drops[d] = drop;
            dropVelocity[d] = v;
        }
    }

    private int FreeDropSlot()
    {
        for (int d = 0; d < MaxDrops; d++)
            if (Drops[d].z <= 0f)
                return d;
        return -1;
    }

    // -1 ~ 1 근처의 부드러운 노이즈
    private static float Noise(float t, float seed)
    {
        return Mathf.Clamp((Mathf.PerlinNoise(t, seed) * 2f - 1f) * 1.6f, -1f, 1f);
    }
}
