using UnityEngine;

public class RoomAppear : MonoBehaviour
{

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
        return EnemyUnlock.CanAppear && room != null && !room.isSafeRoom && !room.noEncount && room.frenzyPoints.Length > 0;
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
        Vector2 pos = room.GetFrenzyPosition(_enemy.tracker.PPosition);
        _enemy.Teleport(pos);
        _enemy.SetPatrolPoints(room.frenzyPoints);
        _enemy.SetHome(pos);
        _enemy.stateMachine.ChangeState(EnemyType.Patrol);
    }
}
