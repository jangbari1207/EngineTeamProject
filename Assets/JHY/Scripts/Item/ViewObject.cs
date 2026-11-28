using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ViewObject : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject viewPanel;  // 전체 화면 패널
    [SerializeField] private Image viewImage;       // 패널의 자식 이미지
    [SerializeField] private Sprite viewSprite;     // 크게 보여줄 그림

    private bool isPlayerInRange;
    private bool isViewing;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            isPlayerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            isPlayerInRange = false;
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        bool ePressed = Keyboard.current.eKey.wasPressedThisFrame;

        if (isViewing)
        {
            if (ePressed) SetView(false);   // 다시 E를 누르면 닫기
            return;
        }

        if (Time.timeScale == 0 || IsOpen) return;

        if (isPlayerInRange && ePressed)
            SetView(true);
    }

    private void SetView(bool open)
    {
        isViewing = open;
        IsOpen = open;
        if (open) viewImage.sprite = viewSprite;
        viewPanel.SetActive(open);
        Time.timeScale = open ? 0 : 1;      // 보는 동안 게임 정지
    }

    private void OnDisable()
    {
        if (isViewing) SetView(false);
    }
}
