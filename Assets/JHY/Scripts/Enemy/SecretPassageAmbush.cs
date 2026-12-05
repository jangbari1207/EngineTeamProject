using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Collider2D))]
public class SecretPassageAmbush : MonoBehaviour
{
    [Header("변형체 (일반 적, EnemyDirector와 연결되지 않은 것)")]
    public Enemy[] enemies;               
    public Transform[] spawnPoints;       

    [Header("연출 타이밍")]
    public float appearDelay = 2f;         
    public float chaseDelay = 0f;          

    [Header("웅덩이에서 기어 나오기")]
    public RuntimeAnimatorController crawlAnimation;
    public Sprite puddleSprite;
    [Tooltip("추격이 시작된 뒤 웅덩이가 남아 있는 시간")]
    public float puddleStayTime = 3f;
    [Tooltip("웅덩이가 서서히 사라지는 시간")]
    public float puddleFadeTime = 1.5f;

    [Header("잡힘")]
    public float catchDistance = 0.8f;

    [Header("조명 (Player 자식의 Spot Light 2D)")]
    public Light2D playerLight;

    private Player _player;
    private bool _playerLocked;
    private bool _lightWasOn;
    private bool _started;
    private bool _ended;
    private bool _caught;
    private readonly List<GameObject> _fx = new List<GameObject>();
    private readonly List<SpriteRenderer> _puddles = new List<SpriteRenderer>();

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_started) return;
        if (!other.CompareTag("Player")) return;

        _player = other.GetComponentInParent<Player>();
        StartAmbush();
    }

    public void StartAmbush()
    {
        if (_started) return;
        _started = true;
        StartCoroutine(AmbushRoutine());
    }

    private IEnumerator AmbushRoutine()
    {
        LockPlayer(true);
        if (playerLight != null)
        {
            _lightWasOn = playerLight.enabled;
            playerLight.enabled = false;
        }

        yield return new WaitForSeconds(appearDelay);

        List<SpriteRenderer> crawls = new List<SpriteRenderer>();
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null) continue;
            Vector3 feet = SpawnPos(i);
            SpriteRenderer v = EnemyEmergeFx.Visual(enemies[i]);
            int layer = v != null ? v.sortingLayerID : 0;
            int order = v != null ? v.sortingOrder : 0;
            float unitPerPx = EnemyEmergeFx.UnitPerPx(enemies[i], 1f / 16f);

            if (puddleSprite != null)
            {
                SpriteRenderer puddle = EnemyEmergeFx.CreateStatic("EmergePuddle", puddleSprite, feet, unitPerPx, layer, order);
                _fx.Add(puddle.gameObject);
                _puddles.Add(puddle);
            }

            SpriteRenderer crawl = EnemyEmergeFx.Create("EmergeCrawl", crawlAnimation, feet, layer, order + 1);
            _fx.Add(crawl.gameObject);
            crawls.Add(crawl);
            StartCoroutine(EnemyEmergeFx.Show(crawl, unitPerPx));
        }

        yield return new WaitForSeconds(EnemyEmergeFx.ClipLength(crawlAnimation));

        foreach (SpriteRenderer crawl in crawls) Destroy(crawl.gameObject);
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null) continue;
            enemies[i].transform.position = EnemyEmergeFx.EnemyPositionFromFeet(enemies[i], SpawnPos(i));
            enemies[i].SetVisible(true);
        }

        yield return new WaitForSeconds(chaseDelay);
        LockPlayer(false);
        foreach (Enemy enemy in enemies)
        {
            if (enemy != null) enemy.ResumeChase();
        }

        yield return new WaitForSeconds(puddleStayTime);
        for (float t = 0f; t < puddleFadeTime; t += Time.deltaTime)
        {
            SetPuddleAlpha(1f - t / puddleFadeTime);
            yield return null;
        }
        foreach (SpriteRenderer puddle in _puddles) if (puddle != null) Destroy(puddle.gameObject);
        _puddles.Clear();
    }

    private void SetPuddleAlpha(float a)
    {
        foreach (SpriteRenderer puddle in _puddles)
        {
            if (puddle == null) continue;
            Color c = puddle.color;
            c.a = a;
            puddle.color = c;
        }
    }

    private Vector3 SpawnPos(int i)
    {
        return (i < spawnPoints.Length && spawnPoints[i] != null) ? spawnPoints[i].position : enemies[i].transform.position;
    }

    private void LockPlayer(bool locked)
    {
        if (_player == null) _player = FindFirstObjectByType<Player>();
        if (_player == null) return;
        if (!locked && !_playerLocked) return;

        _playerLocked = locked;
        _player.enabled = !locked;
        if (locked)
        {
            if (_player.MoveCompo != null) _player.MoveCompo.SetDir(Vector2.zero);
            if (_player.AnimCompo != null) _player.AnimCompo.SetAnimation(Vector2.zero);
        }
    }

    private void Update()
    {
        if (!_started || _ended || _caught) return;

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || !enemy.IsChasing) continue;
            if (enemy.tracker.IsSafe) continue;

            if (Vector2.Distance(enemy.transform.position, enemy.tracker.PPosition) < catchDistance)
            {
                _caught = true;
                Debug.Log("잡힘! (비밀통로 변형체)");
                foreach (Enemy e in enemies) if (e != null) e.StopMove();
                EnemyDirector.NotifyCaught();    
                return;
            }
        }
    }

    public void EndAmbush()
    {
        if (!_started || _ended) return;
        _ended = true;
        StopAllCoroutines();
        LockPlayer(false);

        foreach (Enemy enemy in enemies)
        {
            if (enemy != null) enemy.Hide();
        }

        foreach (GameObject go in _fx) if (go != null) Destroy(go);
        _fx.Clear();
        _puddles.Clear();

        if (playerLight != null) playerLight.enabled = _lightWasOn;
    }
}
