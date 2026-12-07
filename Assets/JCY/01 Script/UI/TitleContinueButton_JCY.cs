using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 타이틀의 [이어하기] 버튼에 붙는다 (TitlePlayMenu_JCY 가 자동으로 붙임).
/// 누르면 이어서 할 세이브 파일을 고르는 창(SaveMenuUI_JCY 타이틀 모드)이 열리고,
/// 파일을 고르면 저장된 층으로 이동해 플레이어 위치·아이템·문 상태 등을 그대로 복원한다.
/// - Inspector 의 OnClick 에 이미 연결된 것(예: MoveScene)은 플레이할 때 꺼 둔다 → OnClick 은 손대지 않아도 된다.
/// - 세이브 파일이 하나도 없으면 버튼을 누를 수 없게 한다.
/// </summary>
[RequireComponent(typeof(Button))]
public class TitleContinueButton_JCY : MonoBehaviour
{
    [Tooltip("세이브 파일이 없으면 버튼을 비활성화")]
    [SerializeField] private bool disableWhenNoSave = true;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        // OnClick 에 원래 연결돼 있던 씬 이동 등은 끄고, 세이브창만 열게 한다
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        button.onClick.AddListener(SaveMenuUI_JCY.OpenTitleLoadMenu);
    }

    private void OnEnable()
    {
        if (!disableWhenNoSave || button == null)
            return;

        SaveManager_JCY manager = SaveManager_JCY.Instance;
        button.interactable = manager != null && manager.HasAnySaveFile();
    }
}
