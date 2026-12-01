using UnityEngine;

public class RoomAppear : MonoBehaviour
{

    private FrenzyEnemy _enemy;
    private bool _respawnPending;           // 추적 실패로 사라져서 쿨타임 뒤 다시 나와야 하는 상태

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
        // 쿨타임이 끝나면 플레이어가 있는 방에서 다시 나타난다
        if (!_respawnPending || _enemy.OnCooldown) return;

        Room room = Room.Find(_enemy.tracker.PPosition);
        if (!CanSpawnIn(room)) return;      // 나올 수 없는 방이면 나올 수 있는 방에 들어갈 때까지 대기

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
        return room != null && !room.isSafeRoom && !room.noEncount && room.frenzyPoints.Length > 0;
    }

    private void Enter(Room room)
    {
        if (!CanSpawnIn(room) || _enemy.OnCooldown)
        {
            _enemy.Hide();
            return;
        }

        // 쿨타임이 끝났는데 아직 다시 안 나온 상태라면 확률 없이 바로 나온다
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

    // 플레이어에게서 가장 먼 스폰 지점에 나타나서 순찰 시작
    private void Spawn(Room room)
    {
        Vector2 pos = room.GetFrenzyPosition(_enemy.tracker.PPosition);
        _enemy.Teleport(pos);
        _enemy.SetPatrolPoints(room.frenzyPoints);
        _enemy.SetHome(pos);
        _enemy.stateMachine.ChangeState(EnemyType.Patrol);
    }
}
