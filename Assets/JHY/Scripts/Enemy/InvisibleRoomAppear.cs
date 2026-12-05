using UnityEngine;

[RequireComponent(typeof(InvisibleEnemy))]
public class InvisibleRoomAppear : MonoBehaviour
{
    private InvisibleEnemy _enemy;

    private void Awake()
    {
        _enemy = GetComponent<InvisibleEnemy>();
    }

    private void OnEnable()
    {
        _enemy.tracker.RoomChanged += OnRoomChanged;
    }

    private void OnDisable()
    {
        _enemy.tracker.RoomChanged -= OnRoomChanged;
    }

    private void Start()
    {
        Enter(Room.Find(_enemy.tracker.PPosition));
    }

    private void OnRoomChanged(Room room, Vector2 exitPos, Vector2 oldEntryPos)
    {
        Enter(room);
    }

    private bool CanSpawnIn(Room room)
    {
        return EnemyUnlock.CanAppear
            && room != null
            && !room.isSafeRoom
            && !room.noEncount
            && room.invisiblePoints != null
            && room.invisiblePoints.Length > 0;
    }

    private void Enter(Room room)
    {
        if (!CanSpawnIn(room))
        {
            _enemy.StopFootstep();
            _enemy.Hide();
            return;
        }

        _enemy.SetRoutePoints(room.invisiblePoints);
        _enemy.Teleport(FarthestPoint(room, _enemy.tracker.PPosition));
        _enemy.stateMachine.ChangeState(EnemyType.Patrol);
    }

    private static Vector2 FarthestPoint(Room room, Vector2 playerPos)
    {
        Vector2 best = room.transform.position;
        float bestDist = -1f;

        foreach (Transform p in room.invisiblePoints)
        {
            if (p == null) continue;
            float d = Vector2.Distance(p.position, playerPos);
            if (d > bestDist)
            {
                bestDist = d;
                best = p.position;
            }
        }
        return best;
    }
}
