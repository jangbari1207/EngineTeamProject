using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 자물쇠 비밀번호 UI.
// buttonGroup 아래의 버튼들을 자동으로 찾아 숫자 버튼으로 쓴다.
// 버튼 숫자는 버튼 오브젝트 이름 속 숫자(예: "5", "Btn_5") → 버튼 텍스트 → 그룹 내 순서(1부터) 순으로 정한다.
// 비밀번호 길이만큼 누르면 자동으로 확인하고, 틀리면 입력이 초기화된다.
public sealed class PasswordDoorUI : MonoBehaviour
{
    [SerializeField] private GameObject passwordPanel;

    [Header("자물쇠 버튼")]
    [Tooltip("숫자 버튼들을 묶어둔 부모 오브젝트")]
    [SerializeField] private Transform buttonGroup;
    [Tooltip("입력한 숫자를 보여줄 텍스트(선택)")]
    [SerializeField] private TMP_Text inputDisplayText;
    [Tooltip("켜면 입력한 숫자를 그대로, 끄면 hiddenChar로 가려서 보여준다")]
    [SerializeField] private bool showDigits = true;
    [SerializeField] private char hiddenChar = '*';
    [SerializeField] private char emptyChar = '_';

    [Header("입력창(선택, 예전 방식)")]
    [SerializeField] private TMP_InputField passwordInput;

    [Header("비밀번호 / 메시지")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private string correctPassword = "5745";
    [SerializeField] private string promptMessage = "비밀번호를 입력하세요.";
    [SerializeField] private string wrongPasswordMessage = "비밀번호가 틀렸습니다.";
    [SerializeField] private string successMessage = "자물쇠가 열렸습니다!";
    [SerializeField] private Color promptColor = Color.white;
    [SerializeField] private Color wrongColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color successColor = new Color(0.45f, 1f, 0.45f);
    [Tooltip("성공/실패 결과를 보여주는 시간(초, 일시정지 중에도 흐름)")]
    [SerializeField] private float resultShowTime = 0.8f;

    private Coroutine resultRoutine;
    private bool isShowingResult;

    private readonly StringBuilder enteredDigits = new StringBuilder();
    private readonly List<(Button button, UnityEngine.Events.UnityAction action)> boundButtons = new();

    private Door_JCY currentDoor;
    private PlayerInterecttion_JCY currentPlayer;
    private FadePanel_JCY currentFadePanel;
    private float previousTimeScale = 1f;
    private bool isOpen;

    private string Password => correctPassword != null ? correctPassword.Trim() : string.Empty;

    private void Awake()
    {
        transform.localScale = Vector3.one;

        if (passwordPanel != null)
            passwordPanel.SetActive(false);

        if (passwordInput != null)
            passwordInput.onSubmit.AddListener(SubmitPassword);

        BindGroupButtons();
    }

    private void OnDestroy()
    {
        if (passwordInput != null)
            passwordInput.onSubmit.RemoveListener(SubmitPassword);

        foreach (var (button, action) in boundButtons)
        {
            if (button != null)
                button.onClick.RemoveListener(action);
        }
        boundButtons.Clear();

        RestoreTimeScale();
    }

    private void Update()
    {
        if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    private void BindGroupButtons()
    {
        Button[] buttons = buttonGroup != null
            ? buttonGroup.GetComponentsInChildren<Button>(true)
            : System.Array.Empty<Button>();

        // buttonGroup에 버튼이 없으면(잘못 연결됨) 패널 전체에서 버튼을 찾는다
        if (buttons.Length == 0 && passwordPanel != null)
        {
            if (buttonGroup != null)
                Debug.LogWarning($"Button Group '{buttonGroup.name}' 아래에 버튼이 없어 '{passwordPanel.name}' 패널에서 버튼을 찾습니다. Button Group에 LockButtons를 연결하세요.", this);
            buttons = passwordPanel.GetComponentsInChildren<Button>(true);
        }

        if (buttons.Length == 0)
            Debug.LogWarning("비밀번호 문 UI에서 숫자 버튼을 하나도 찾지 못했습니다.", this);

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            char digit = ResolveDigit(button, i);
            UnityEngine.Events.UnityAction action = () => PressDigit(digit);
            button.onClick.AddListener(action);
            boundButtons.Add((button, action));
        }
    }

    private static char ResolveDigit(Button button, int index)
    {
        if (TryLastDigit(button.name, out char digit))
            return digit;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null && TryLastDigit(label.text, out digit))
            return digit;

        return (char)('0' + (index + 1) % 10);
    }

    private static bool TryLastDigit(string value, out char digit)
    {
        digit = '0';
        if (string.IsNullOrEmpty(value))
            return false;

        for (int i = value.Length - 1; i >= 0; i--)
        {
            if (char.IsDigit(value[i]))
            {
                digit = value[i];
                return true;
            }
        }
        return false;
    }

    public void Open(Door_JCY door, PlayerInterecttion_JCY player, FadePanel_JCY fadePanel = null)
    {
        if (door == null || player == null || passwordPanel == null)
        {
            Debug.LogError("비밀번호 문 UI의 패널, 문 또는 플레이어가 연결되지 않았습니다.", this);
            return;
        }

        if (buttonGroup == null && passwordInput == null)
        {
            Debug.LogError("비밀번호 문 UI에 버튼 그룹이나 입력 필드가 연결되지 않았습니다.", this);
            return;
        }

        if (!isOpen)
            previousTimeScale = Time.timeScale;

        currentDoor = door;
        currentPlayer = player;
        currentFadePanel = fadePanel;
        isOpen = true;
        Time.timeScale = 0f;

        StopResult();
        ClearInput();
        SetMessage(promptMessage, promptColor);

        passwordPanel.SetActive(true);

        if (passwordInput != null)
        {
            passwordInput.text = string.Empty;
            EventSystem.current?.SetSelectedGameObject(passwordInput.gameObject);
            passwordInput.Select();
            passwordInput.ActivateInputField();
        }
        else
        {
            EventSystem.current?.SetSelectedGameObject(null);
        }
    }

    // 버튼 OnClick에 직접 연결해서 써도 된다 (예: PressDigit 인자 없이 쓰려면 PressDigitInt 사용)
    public void PressDigit(char digit)
    {
        if (!isOpen || isShowingResult)
            return;

        string password = Password;
        if (password.Length == 0)
            return;

        enteredDigits.Append(digit);
        SetMessage(promptMessage, promptColor);
        RefreshDisplay();

        if (enteredDigits.Length >= password.Length)
            SubmitPassword(enteredDigits.ToString());
    }

    public void PressDigitInt(int digit)
    {
        PressDigit((char)('0' + Mathf.Clamp(digit, 0, 9)));
    }

    // 지우기 버튼용
    public void ClearInput()
    {
        enteredDigits.Clear();
        RefreshDisplay();
    }

    public void SubmitPassword(string value)
    {
        if (!isOpen || isShowingResult)
            return;

        bool success = string.Equals(value?.Trim(), Password, System.StringComparison.Ordinal);
        resultRoutine = StartCoroutine(ShowResult(success));
    }

    // 성공/실패 메시지를 잠깐 보여준 뒤 문을 열거나 입력을 초기화한다
    private System.Collections.IEnumerator ShowResult(bool success)
    {
        isShowingResult = true;
        SetMessage(success ? successMessage : wrongPasswordMessage, success ? successColor : wrongColor);
        SetDisplayColor(success ? successColor : wrongColor);

        if (resultShowTime > 0f)
            yield return new WaitForSecondsRealtime(resultShowTime);

        isShowingResult = false;
        resultRoutine = null;
        SetDisplayColor(promptColor);

        if (success)
        {
            Door_JCY door = currentDoor;
            PlayerInterecttion_JCY player = currentPlayer;
            FadePanel_JCY fadePanel = currentFadePanel;
            Close();
            door?.UnlockWithPassword(player, fadePanel);
            yield break;
        }

        ClearInput();
        if (passwordInput != null)
        {
            passwordInput.text = string.Empty;
            passwordInput.ActivateInputField();
        }
    }

    private void StopResult()
    {
        if (resultRoutine != null)
            StopCoroutine(resultRoutine);
        resultRoutine = null;
        isShowingResult = false;
        SetDisplayColor(promptColor);
    }

    public void Close()
    {
        if (!isOpen)
            return;

        StopResult();

        if (passwordPanel != null)
            passwordPanel.SetActive(false);

        RestoreTimeScale();
        isOpen = false;
        enteredDigits.Clear();
        currentDoor = null;
        currentPlayer = null;
        currentFadePanel = null;
    }

    private void RefreshDisplay()
    {
        if (inputDisplayText == null)
            return;

        int length = Mathf.Max(Password.Length, enteredDigits.Length);
        StringBuilder sb = new StringBuilder(length * 2);
        for (int i = 0; i < length; i++)
        {
            if (i > 0)
                sb.Append(' ');
            if (i < enteredDigits.Length)
                sb.Append(showDigits ? enteredDigits[i] : hiddenChar);
            else
                sb.Append(emptyChar);
        }
        inputDisplayText.text = sb.ToString();
    }

    private void SetMessage(string message, Color color)
    {
        if (messageText == null)
            return;
        messageText.text = message;
        messageText.color = color;
    }

    private void SetDisplayColor(Color color)
    {
        if (inputDisplayText != null)
            inputDisplayText.color = color;
    }

    private void RestoreTimeScale()
    {
        if (isOpen)
            Time.timeScale = previousTimeScale;
    }
}
