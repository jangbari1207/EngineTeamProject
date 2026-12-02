using Unity.Cinemachine;
using UnityEngine;

// 카메라가 따라가는 "앵커" 오브젝트에 붙는 스크립트.
// 플레이어가 있는 방(또는 방 안의 구역)의 중심으로 앵커를 옮긴다.
// - 다른 방으로 이동(순간이동): 즉시 전환
// - 같은 방 안에서 구역이 바뀜: slideTime 동안 부드럽게 이동 (처음과 끝이 느린 곡선)
// Inspector에서 Cam, Player를 직접 연결해야 한다.
public class RoomCameraController : MonoBehaviour
{
    [SerializeField] private CinemachineCamera cam;   // 씬의 CinemachineCamera
    [SerializeField] private Transform player;        // 플레이어
    [SerializeField] private float slideTime = 0.6f;  // 구역 이동에 걸리는 대략적인 시간(초). 클수록 느리고 부드러움

    private RoomCameraZone currentRoom;
    private Vector2 velocity;

    public void EnterRoom(RoomCameraZone room)
    {
        if (room == currentRoom)
            return;

        currentRoom = room;
        SnapTo(room.GetCameraPoint(player.position));
    }

    private void LateUpdate()
    {
        if (currentRoom == null)
            return;

        Vector2 target = currentRoom.GetCameraPoint(player.position);
        Vector2 next = Vector2.SmoothDamp(transform.position, target, ref velocity, slideTime);
        transform.position = new Vector3(next.x, next.y, transform.position.z);
    }

    private void SnapTo(Vector2 point)
    {
        transform.position = new Vector3(point.x, point.y, transform.position.z);
        velocity = Vector2.zero;
        cam.PreviousStateIsValid = false;   // 미끄러지지 않고 바로 붙음
    }
}
