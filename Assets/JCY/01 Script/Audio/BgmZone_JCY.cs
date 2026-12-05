using System.Collections.Generic;
using UnityEngine;

// 플레이어가 이 트리거 영역 안에 있는 동안만 BGM(환경음)을 바꿔 튼다.
// 들어오면 지정한 BGM으로 크로스페이드, 나가면 들어오기 전 BGM으로 되돌린다 (없었으면 기본 BGM, DefaultBgm_JCY).
// 예) Boundery_Garden 에 붙여서 정원 안에서만 풀소리가 나게 한다.
// 같은 소리를 쓰는 영역이 여러 개 겹쳐 있어도 마지막 영역을 나갈 때만 되돌린다.
[RequireComponent(typeof(Collider2D))]
public class BgmZone_JCY : MonoBehaviour
{
    [Tooltip("영역 안에서 틀 소리 (SoundLibrary에 등록된 이름표)")]
    [SerializeField] private SoundId bgm = SoundId.GardenGrass;
    [Tooltip("들어오고 나갈 때 소리가 바뀌는 시간(초)")]
    [SerializeField, Min(0f)] private float fade = 1.5f;

    // 소리별로 플레이어가 들어가 있는 영역 수, 들어오기 전에 나오던 BGM
    private static readonly Dictionary<SoundId, int> insideCount = new Dictionary<SoundId, int>();
    private static readonly Dictionary<SoundId, SoundSO> previousBgm = new Dictionary<SoundId, SoundSO>();

    // 플레이어 콜라이더가 여러 개여도 한 번만 세도록
    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();

    private void Reset()
    {
        Collider2D area = GetComponent<Collider2D>();
        if (area != null)
            area.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || !playerColliders.Add(other))
            return;

        if (playerColliders.Count == 1)
            EnterZone();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playerColliders.Remove(other))
            return;

        if (playerColliders.Count == 0)
            ExitZone();
    }

    // 영역이 꺼지거나 씬이 바뀔 때 플레이어가 안에 있었으면 나간 것으로 처리
    private void OnDisable()
    {
        if (playerColliders.Count == 0)
            return;

        playerColliders.Clear();
        ExitZone();
    }

    private void EnterZone()
    {
        insideCount.TryGetValue(bgm, out int count);
        insideCount[bgm] = count + 1;
        if (count > 0)
            return;   // 같은 소리 영역에 이미 들어가 있음

        SoundManager manager = SoundManager.Instance;
        if (manager == null)
            return;

        SoundSO zoneSound = manager.GetSound(bgm);
        if (zoneSound == null)
        {
            Debug.LogWarning($"[BgmZone] SoundLibrary에 {bgm}이(가) 없습니다.", this);
            return;
        }

        previousBgm[bgm] = manager.CurrentBGM != zoneSound ? manager.CurrentBGM : null;
        manager.PlayBGM(zoneSound, fade);
    }

    private void ExitZone()
    {
        insideCount.TryGetValue(bgm, out int count);
        count = Mathf.Max(0, count - 1);
        insideCount[bgm] = count;
        if (count > 0)
            return;   // 같은 소리를 쓰는 다른 영역에 아직 있음

        SoundManager manager = SoundManager.Instance;
        if (manager == null)
            return;

        previousBgm.TryGetValue(bgm, out SoundSO previous);
        previousBgm.Remove(bgm);
        if (previous == null)
            previous = DefaultBgm_JCY.GetFallback(manager);   // 돌아갈 BGM이 없으면 기본 BGM으로

        // 그 사이 다른 BGM(추격 등)으로 바뀌었으면 건드리지 않는다
        if (manager.CurrentBGM != manager.GetSound(bgm))
            return;

        if (previous != null)
            manager.PlayBGM(previous, fade);
        else
            manager.StopBGM(fade);
    }
}
