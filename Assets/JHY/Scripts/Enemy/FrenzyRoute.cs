using UnityEngine;

// 방(Room) 안의 광란형 경로 1개.
// Route Editor에서 방을 선택하고 [+ 광란형 경로 추가]를 누르면 자동으로 만들어진다.
// 경로 #0, #1, #2... 는 RoomAppear.routeSlot 이 같은 광란형이 맡는다.
public class FrenzyRoute : MonoBehaviour
{
    public Transform[] routePoints;
}
