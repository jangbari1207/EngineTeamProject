using System.Collections;
using UnityEngine;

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
        StartCoroutine(AppearRoutine(playerPos));
    }

    private IEnumerator AppearRoutine(Vector2 doorPos)
    {
        yield return new WaitForSeconds(appearDelay);

        Enemy enemy = director.enemy;
        if (enemy == null) yield break;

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
