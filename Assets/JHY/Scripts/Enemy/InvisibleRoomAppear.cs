using UnityEngine;

[RequireComponent(typeof(InvisibleEnemy))]
public class InvisibleRoomAppear : MonoBehaviour
{
    [Tooltip("방의 몇 번째 투명적 경로를 맡을지 (0, 1, 2...). Route Editor가 자동으로 채워 준다.")]
    public int routeSlot = 0;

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

    private Transform[] GetRoute(Room room)
    {
        if (!EnemyUnlock.CanAppear || room == null || room.isSafeRoom || room.noEncount) return null;
        return room.GetInvisibleRoute(routeSlot);
    }

    private void Enter(Room room)
    {
        Transform[] route = GetRoute(room);
        int idx = route != null ? FarthestIndex(route, _enemy.tracker.PPosition) : -1;
        if (idx < 0)
        {
            _enemy.StopFootstep();
            _enemy.Hide();
            return;
        }

        _enemy.SetRoutePoints(route, idx + 1);
        _enemy.Teleport(route[idx].position);
        _enemy.stateMachine.ChangeState(EnemyType.Patrol);
    }

    private static int FarthestIndex(Transform[] points, Vector2 playerPos)
    {
        int best = -1;
        float bestDist = -1f;

        for (int i = 0; i < points.Length; i++)
        {
            Transform p = points[i];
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
