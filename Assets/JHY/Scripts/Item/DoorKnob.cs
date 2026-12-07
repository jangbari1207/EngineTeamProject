using UnityEngine;

public class DoorKnob : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject panel;
    [SerializeField] private Door_JCY door;

    private const string Answer = "RRRLL";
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
