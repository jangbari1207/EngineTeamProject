using Unity.Cinemachine;
using UnityEngine;

public class RoomCameraController : MonoBehaviour
{
    [SerializeField] private CinemachineCamera cam;   
    [SerializeField] private Transform player;       
    [SerializeField] private float slideTime = 0.6f; 

    private RoomCameraZone currentRoom;
    private Vector2 velocity;

    private void Awake()
    {
        // 방 단위 카메라를 쓰는 씬에서는 CinemachineConfiner2D 가 카메라를 이전 방 경계에 가둬 버린다
        // (문 Door_JCY 가 경계를 바꾸지 않으면 6번 방 이후 카메라가 안 따라오던 문제).
        // 씬이 덮어써져 Confiner 가 다시 켜져도 여기서 항상 끈다.
        if (cam != null && cam.TryGetComponent(out CinemachineConfiner2D confiner) && confiner.enabled)
        {
            confiner.enabled = false;
            Debug.Log("[RoomCameraController] CinemachineConfiner2D 를 껐습니다 (방 카메라와 충돌 방지).", confiner);
        }
    }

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
        cam.PreviousStateIsValid = false;   
    }
}
