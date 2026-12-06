using System.Collections;
using UnityEngine;

// 3층 연출 1: 시작 방(Boundery_Hoal (3))에 처음 들어오면, 플레이어가 들어온 문 자리에서 적이 나타나 추격한다.
// 끝 방(Boundery_Hoal (8))에 들어가야만 추격이 끝난다 (EnemyDirector.StartChaseAt 의 endRoom 기능 사용).
public class ThirdFloorChaseEvent : MonoBehaviour
{
    [Header("참조")]
    public EnemyDirector director;
    [Tooltip("여기에 처음 들어오면 적이 등장 (Boundery_Hoal (3))")]
    public Room startRoom;
    [Tooltip("여기에 들어가야 추격이 끝남 (Boundery_Hoal (8))")]
    public Room endRoom;

    [Header("등장")]
    [Tooltip("방에 들어온 뒤 적이 문 자리에 나타나기까지 기다리는 시간 (초)")]
    public float appearDelay = 1.5f;
    [Tooltip("적이 나타날 때 한 번 재생할 소리 (비워도 됨)")]
    public AudioClip appearSound;
    [Range(0f, 1f)] public float appearVolume = 1f;

    private bool _started;

    private void Update()
    {
        if (_started || director == null || director.tracker == null || startRoom == null) return;

        Vector2 playerPos = director.tracker.PPosition;
        if (Room.Find(playerPos) != startRoom) return;

        _started = true;
        StartCoroutine(AppearRoutine(playerPos));   // 방에 막 들어온 자리 = 들어온 문 앞
    }

    private IEnumerator AppearRoutine(Vector2 doorPos)
    {
        yield return new WaitForSeconds(appearDelay);

        Enemy enemy = director.enemy;
        if (enemy == null) yield break;

        // 랜덤 조우로 이미 나타날 예정이던 적이 있으면 정리하고 이 연출로 덮어쓴다
        enemy.Hide();
        director.StartChaseAt(doorPos, endRoom);

        if (appearSound != null)
        {
            if (SoundManager.Instance != null) SoundManager.Instance.PlaySFX(appearSound, appearVolume);
            else AudioSource.PlayClipAtPoint(appearSound, doorPos, appearVolume);
        }

        Debug.Log($"[ThirdFloorChaseEvent] {startRoom.name} 진입 → 문 자리에서 적 등장, {(endRoom != null ? endRoom.name : "?")} 에서 추격 종료", this);
    }
}
