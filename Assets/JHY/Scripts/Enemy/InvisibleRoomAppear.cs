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
        int idx = FarthestIndex(room, _enemy.tracker.PPosition);
        if (idx < 0)   
        {
            _enemy.StopFootstep();
            _enemy.Hide();
            return;
        }

        _enemy.SetRoutePoints(room.invisiblePoints, idx + 1);
        _enemy.Teleport(room.invisiblePoints[idx].position);
        _enemy.stateMachine.ChangeState(EnemyType.Patrol);
    }

    private static int FarthestIndex(Room room, Vector2 playerPos)
    {
        int best = -1;
        float bestDist = -1f;

        for (int i = 0; i < room.invisiblePoints.Length; i++)
        {
            Transform p = room.invisiblePoints[i];
            if (p == null) continue;

            float d = Vector2.Distance(p.position, playerPos);
            if (d > bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }
}
