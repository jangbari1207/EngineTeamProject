using System.Collections;
using UnityEngine;

public class AmpleMonsterCutscene : MonoBehaviour
{
    [Header("적")]
    [Tooltip("달려들 일반 적. 씬에 숨겨 둔 것, EnemyDirector와 연결하지 않는다")]
    public Enemy enemy;
    public float dashSpeed = 12f;
    public float catchDistance = 0.8f;

    [Header("애니메이션")]
    public RuntimeAnimatorController ampouleBreak;
    public RuntimeAnimatorController monsterCrawl;

    [Header("크기 / 위치 보정")]
    [Tooltip("월드에 놓인 앰플 그림의 세로 픽셀 수 (여백 포함)")]
    public float ampouleSpriteRows = 16f;
    [Tooltip("앰플 그림 아래쪽 투명 여백 픽셀 수")]
    public float ampouleBottomPadding = 1f;
    public Vector2 extraOffset;

    [Header("소리")]
    public AudioClip corkSound;
    public AudioClip crackSound;
    public AudioClip breakSound;
    public AudioClip crawlSound;
    public AudioClip screamSound;
    [Tooltip("앰플 애니메이션 시작부터 금 가는 소리까지")]
    public float crackSoundTime = 1.2f;
    [Tooltip("앰플 애니메이션 시작부터 깨지는 소리까지")]
    public float breakSoundTime = 1.6f;
    [Tooltip("기어 나오기 시작부터 비명까지")]
    public float screamSoundTime = 2.0f;

    private Player _player;
    private bool _playing;

    public void Play()
    {
        if (_playing) return;
        _playing = true;
        StartCoroutine(Routine());
    }

    private IEnumerator Routine()
    {
        LockPlayer();

        SpriteRenderer original = GetComponent<SpriteRenderer>();
        Vector3 basePos = transform.position;
        float ampUnitPerPx = 1f / 16f;
        int layer = 0, order = 0;
        if (original != null)
        {
            Bounds b = original.bounds;
            ampUnitPerPx = b.size.y / Mathf.Max(1f, ampouleSpriteRows);
            basePos = new Vector3(b.center.x, b.min.y + ampouleBottomPadding * ampUnitPerPx, transform.position.z);
            layer = original.sortingLayerID;
            order = original.sortingOrder;
            original.enabled = false;
        }
        basePos += (Vector3)extraOffset;

        SpriteRenderer ampFx = EnemyEmergeFx.Create("AmpouleBreak", ampouleBreak, basePos, layer, order);
        yield return EnemyEmergeFx.Show(ampFx, ampUnitPerPx);

        float ampLen = EnemyEmergeFx.ClipLength(ampouleBreak);
        PlaySound(corkSound);
        yield return new WaitForSeconds(crackSoundTime);
        PlaySound(crackSound);
        yield return new WaitForSeconds(breakSoundTime - crackSoundTime);
        PlaySound(breakSound);
        yield return new WaitForSeconds(Mathf.Max(0f, ampLen - breakSoundTime));

        SpriteRenderer monsterFx = EnemyEmergeFx.Create("MonsterCrawl", monsterCrawl, basePos, layer, order + 1);
        yield return EnemyEmergeFx.Show(monsterFx, EnemyEmergeFx.UnitPerPx(enemy, ampUnitPerPx));

        float crawlLen = EnemyEmergeFx.ClipLength(monsterCrawl);
        PlaySound(crawlSound);
        yield return new WaitForSeconds(screamSoundTime);
        PlaySound(screamSound);
        yield return new WaitForSeconds(Mathf.Max(0f, crawlLen - screamSoundTime));

        Destroy(monsterFx.gameObject);
        if (enemy == null)
        {
            EnemyDirector.NotifyCaught();
            yield break;
        }

        enemy.transform.position = EnemyEmergeFx.EnemyPositionFromFeet(enemy, basePos);
        enemy.SetVisible(true);
        enemy.ResumeChase();
        enemy.enabled = false;

        Vector3 target = enemy.tracker.PPosition;
        target.z = enemy.transform.position.z;
        while (Vector2.Distance(enemy.transform.position, target) >= catchDistance)
        {
            enemy.transform.position = Vector3.MoveTowards(enemy.transform.position, target, dashSpeed * Time.deltaTime);
            yield return null;
        }

        EnemyDirector.NotifyCaught();
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
    }

    private void LockPlayer()
    {
        if (_player == null) _player = FindFirstObjectByType<Player>();
        if (_player == null) return;

        _player.enabled = false;
        if (_player.MoveCompo != null) _player.MoveCompo.SetDir(Vector2.zero);
        if (_player.AnimCompo != null) _player.AnimCompo.SetAnimation(Vector2.zero);
    }
}
