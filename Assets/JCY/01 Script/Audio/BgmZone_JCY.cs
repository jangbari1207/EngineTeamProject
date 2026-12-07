using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BgmZone_JCY : MonoBehaviour
{
    [Tooltip("영역 안에서 틀 소리 (SoundLibrary에 등록된 이름표)")]
    [SerializeField] private SoundId bgm = SoundId.GardenGrass;
    [Tooltip("들어오고 나갈 때 소리가 바뀌는 시간(초)")]
    [SerializeField, Min(0f)] private float fade = 1.5f;

    private static readonly Dictionary<SoundId, int> insideCount = new Dictionary<SoundId, int>();
    private static readonly Dictionary<SoundId, SoundSO> previousBgm = new Dictionary<SoundId, SoundSO>();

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
            return;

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
            return;

        SoundManager manager = SoundManager.Instance;
        if (manager == null)
            return;

        previousBgm.TryGetValue(bgm, out SoundSO previous);
        previousBgm.Remove(bgm);
        if (previous == null)
            previous = DefaultBgm_JCY.GetFallback(manager);

        if (manager.CurrentBGM != manager.GetSound(bgm))
            return;

        if (previous != null)
            manager.PlayBGM(previous, fade);
        else
            manager.StopBGM(fade);
    }
}
