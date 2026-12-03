using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class PasswordDoorUI : MonoBehaviour
{
    [SerializeField] private GameObject passwordPanel;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private string correctPassword = "1234";
    [SerializeField] private string promptMessage = "비밀번호를 입력하세요.";
    [SerializeField] private string wrongPasswordMessage = "비밀번호가 틀렸습니다.";

    private Door_JCY currentDoor;
    private PlayerInterecttion_JCY currentPlayer;
    private FadePanel_JCY currentFadePanel;
    private float previousTimeScale = 1f;
    private bool isOpen;

    private void Awake()
    {
        transform.localScale = Vector3.one;

        if (passwordPanel != null)
            passwordPanel.SetActive(false);

        if (passwordInput != null)
            passwordInput.onSubmit.AddListener(SubmitPassword);
    }

    private void OnDestroy()
    {
        if (passwordInput != null)
            passwordInput.onSubmit.RemoveListener(SubmitPassword);

        RestoreTimeScale();
    }

    private void Update()
    {
        if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Open(Door_JCY door, PlayerInterecttion_JCY player, FadePanel_JCY fadePanel = null)
    {
        if (door == null || player == null || passwordPanel == null || passwordInput == null)
        {
            Debug.LogError("비밀번호 문 UI의 패널, 입력 필드, 문 또는 플레이어가 연결되지 않았습니다.", this);
            return;
        }

        if (!isOpen)
            previousTimeScale = Time.timeScale;

        currentDoor = door;
        currentPlayer = player;
        currentFadePanel = fadePanel;
        isOpen = true;
        Time.timeScale = 0f;

        passwordInput.text = string.Empty;
        if (messageText != null)
            messageText.text = promptMessage;

        passwordPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(passwordInput.gameObject);
        passwordInput.Select();
        passwordInput.ActivateInputField();
    }

    public void SubmitPassword(string value)
    {
        if (!isOpen)
            return;

        if (string.Equals(value?.Trim(), correctPassword?.Trim(), System.StringComparison.Ordinal))
        {
            Door_JCY door = currentDoor;
            PlayerInterecttion_JCY player = currentPlayer;
            FadePanel_JCY fadePanel = currentFadePanel;
            Close();
            door?.UnlockWithPassword(player, fadePanel);
            return;
        }

        if (messageText != null)
            messageText.text = wrongPasswordMessage;

        passwordInput.text = string.Empty;
        passwordInput.ActivateInputField();
    }

    public void Close()
    {
        if (!isOpen)
            return;

        if (passwordPanel != null)
            passwordPanel.SetActive(false);

        RestoreTimeScale();
        isOpen = false;
        currentDoor = null;
        currentPlayer = null;
        currentFadePanel = null;
    }

    private void RestoreTimeScale()
    {
        if (isOpen)
            Time.timeScale = previousTimeScale;
    }
}
