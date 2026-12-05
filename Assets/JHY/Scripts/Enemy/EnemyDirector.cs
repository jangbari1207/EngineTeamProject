using System;
using UnityEngine;

public class EnemyDirector : MonoBehaviour
{
    [Header("참조")]
    public Enemy enemy;
    public PlayerTracker tracker;
    public EncounterRoller roller;
    public ChaseTimer timer;

    [Header("잡힘")]
    public float catchDistance = 0.8f;

    public static event Action PlayerCaught;
    public static void NotifyCaught()
    {
        if (PlayerCaught != null) PlayerCaught();
    }
    public bool IsChasing { get; private set; }
    private bool _caught;
    private Room _endRoom;   // 설정되면 이 방에 들어가야만 추격 종료 (시간·안전방 무시)

    private void OnEnable()
    {
        tracker.RoomChanged += OnRoomChanged;
    }

    private void OnDisable()
    {
        tracker.RoomChanged -= OnRoomChanged;
    }

    private void Update()
    {
        if (!IsChasing) return;

        if (tracker.IsSafe)
        {
            if (enemy.WaitingAppear)           
            {
                if (_endRoom == null) EndChase();
                return;
            }
            if (!enemy.IsLosing && !enemy.GaveUp) enemy.LosePlayer(tracker.PPosition);
        }
        else if (enemy.IsLosing || (_endRoom != null && enemy.GaveUp))
        {
            enemy.ResumeChase();
        }

        if (_endRoom != null)
        {
            CheckCatch();
            return;
        }

        if (enemy.GaveUp)
        {
            EndChase();
            return;
        }

        timer.Tick();

        if (timer.IsOver && !enemy.IsChasing && !enemy.IsLosing)
        {
            EndChase();
            return;
        }

        CheckCatch();
    }

    private void CheckCatch()
    {
        if (_caught || !enemy.IsChasing) return;

        if (Vector2.Distance(enemy.transform.position, tracker.PPosition) < catchDistance)
        {
            _caught = true;
            Debug.Log("잡힘!");
            enemy.StopMove();
            if (PlayerCaught != null) PlayerCaught();
        }
    }

    private void OnRoomChanged(Room room, Vector2 exitPos, Vector2 oldEntryPos)
    {
        Debug.Log("방 이동: " + room.name + " / 추적중=" + IsChasing + " / 남은시간=" + timer.Remaining);

        if (!IsChasing)
        {
            if (!EnemyUnlock.CanAppear) return;  
            roller.AddVoltage();
            if (tracker.IsSafe) return;
            if (roller.Roll(room, tracker.Steps)) StartChase(room);
            return;
        }

        if (_endRoom != null ? room == _endRoom : (room.isSafeRoom || timer.IsOver))
        {
            EndChase();
            return;
        }

        timer.AddRoomBonus();
        FollowToRoom(room, exitPos, oldEntryPos);
    }

    private void StartChase(Room room)
    {
        IsChasing = true;
        _caught = false;
        timer.Begin(room.chaseTime);
        enemy.Appear(room.GetRandomPosition(), room.spawnDelay);
    }

    public void StartChaseAt(Vector2 pos, Room endRoom = null)
    {
        _endRoom = endRoom;
        Room room = Room.Find(pos);
        IsChasing = true;
        _caught = false;
        timer.Begin(room != null ? room.chaseTime : 0f);
        enemy.transform.position = new Vector3(pos.x, pos.y, enemy.transform.position.z);
        enemy.SetVisible(true);
        enemy.ResumeChase();
    }

    private void FollowToRoom(Room room, Vector2 exitPos, Vector2 oldEntryPos)
    {
        bool waiting = enemy.WaitingAppear;
        Vector2 from = waiting ? oldEntryPos : (Vector2)enemy.transform.position;
        int cost = enemy.GetPathCost(from, exitPos);
        float delay = Mathf.Max(cost, 1) / enemy.chaseSpeed;
        Vector2 appearPos = room.GetAppearPosition(tracker.PPosition);

        Debug.Log("따라오기 지연: 칸=" + cost + " / 시간=" + delay + " / 누적=" + waiting);
        enemy.Appear(appearPos, delay, waiting);
    }

    public void EndChase()
    {
        Debug.Log("추적 종료! 남은시간=" + timer.Remaining);
        IsChasing = false;
        _endRoom = null;
        timer.Stop();
        roller.MarkChaseEnded(tracker.Steps);
        if (enemy.IsVisibleNow) enemy.LeavePuddle();   
        enemy.Hide();
    }

    public void OnPlayerHide()
    {
        tracker.IsHidden = true;
    }
    public void OnPlayerUnhide()
    {
        tracker.IsHidden = false;
    }
}
