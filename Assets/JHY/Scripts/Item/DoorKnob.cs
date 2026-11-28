using UnityEngine;

public class DoorKnob : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject panel;  // 선택지 창
    [SerializeField] private Door_JCY door;     // 잠금을 풀 문

    private const string Answer = "RRRLL";      // 오른쪽 3번, 왼쪽 2번
    private string _input = "";

    private void Awake()
    {
        IsOpen = false;
        panel.SetActive(false);
    }

    public void Open()
    {
        if (IsOpen) return;

        _input = "";
        IsOpen = true;
        panel.SetActive(true);
        Time.timeScale = 0;
    }

    public void TurnRight()
    {
        Turn("R");
    }

    public void TurnLeft()
    {
        Turn("L");
    }

    public void Quit()   
    {
        _input = "";
        IsOpen = false;
        panel.SetActive(false);
        Time.timeScale = 1;
    }

    private void Turn(string direction)
    {
        _input += direction;

        if (_input == Answer)
        {
            Quit();
            door.SetLocked(false);
        }
    }
}
