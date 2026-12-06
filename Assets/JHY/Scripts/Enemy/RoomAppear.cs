using UnityEngine;

public class RoomAppear : MonoBehaviour
{

    [Tooltip("방의 몇 번째 광란형 경로를 맡을지 (0, 1, 2...). Route Editor가 자동으로 채워 준다.")]
    public int routeSlot = 0;

    private FrenzyEnemy _enemy;
    private bool _respawnPending;

    private void Awake()
    {
        _enemy = GetComponent<FrenzyEnemy>();
    }

    private void OnEnable()
    {
        _enemy.tracker.RoomChanged += OnRoomChanged;
        _enemy.Vanished += OnVanished;
    }

    private void OnDisable()
    {
        _enemy.tracker.RoomChanged -= OnRoomChanged;
        _enemy.Vanished -= OnVanished;
    }

    private void Start()
    {
        Enter(Room.Find(_enemy.tracker.PPosition));
    }

    private void Update()
    {
        if (!_respawnPending || _enemy.OnCooldown) return;

        Room room = Room.Find(_enemy.tracker.PPosition);
        if (!CanSpawnIn(room)) return;     

        _respawnPending = false;
        Spawn(room);
    }

    private void OnVanished()
    {
        _respawnPending = true;
    }

    private void OnRoomChanged(Room room, Vector2 exitPos, Vector2 oldEntryPos)
    {
        Enter(room);
    }

    private bool CanSpawnIn(Room room)
    {
        return EnemyUnlock.CanAppear && room != null && !room.isSafeRoom && !room.noEncount && room.GetFrenzyRoute(routeSlot) != null;
    }

    private void Enter(Room room)
    {
        if (!CanSpawnIn(room) || _enemy.OnCooldown)
        {
            _enemy.Hide();
            return;
        }

        if (_respawnPending)
        {
            _respawnPending = false;
            Spawn(room);
            return;
        }

        if (Random.Range(0f, 100f) >= room.frenzyChance)
        {
            _enemy.Hide();
            return;
        }

        Spawn(room);
    }

    private void Spawn(Room room)
    {
        Transform[] route = room.GetFrenzyRoute(routeSlot);
        int idx = FarthestIndex(route, _enemy.tracker.PPosition);
        if (idx < 0)
        {
            _enemy.Hide();
            return;
        }

        Vector2 pos = route[idx].position;   // 플레이어에게서 가장 먼 점에서 시작
        _enemy.Teleport(pos);
        _enemy.SetPatrolPoints(route, idx + 1);   // 소환된 점의 다음 번호부터 순환
        _enemy.SetHome(pos);
        _enemy.stateMachine.ChangeState(EnemyType.Patrol);
    }

    private static int FarthestIndex(Transform[] points, Vector2 playerPos)
    {
        if (points == null) return -1;

        int best = -1;
        float bestDist = -1f;
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null) continue;

            float d = Vector2.Distance(points[i].position, playerPos);
            if (d > bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }
}
