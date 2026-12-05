using System.Collections;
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
    public float chaseDelay = 1f;          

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
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null) continue;
            Vector2 pos = (i < spawnPoints.Length && spawnPoints[i] != null)
                ? (Vector2)spawnPoints[i].position
                : (Vector2)enemies[i].transform.position;
            enemies[i].Teleport(pos);
            enemies[i].SetVisible(true);
        }

        yield return new WaitForSeconds(chaseDelay);
        LockPlayer(false);
        foreach (Enemy enemy in enemies)
        {
            if (enemy != null) enemy.ResumeChase();
        }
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

        if (playerLight != null) playerLight.enabled = _lightWasOn;
    }
}
