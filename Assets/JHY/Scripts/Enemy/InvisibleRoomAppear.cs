using UnityEngine;

// 투명 적을 "방마다 다른 동선"으로 돌리는 컴포넌트.
// 광란형의 RoomAppear 와 같은 구조이고, 차이는 다음과 같다.
//  - 확률(frenzyChance)이나 쿨타임 없이, 동선이 설정된 방이면 항상 나온다.
//  - 플레이어에게서 가장 먼 점에서 시작한다 (들어가자마자 맞는 상황 방지).
//
// 사용법: 투명 적 오브젝트에 이 컴포넌트를 붙이고,
//        방마다 Room 의 Invisible Points 를 Route Editor 로 찍어두면 된다.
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
        return room != null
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

    // 플레이어에게서 가장 먼 동선 점에서 시작한다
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
