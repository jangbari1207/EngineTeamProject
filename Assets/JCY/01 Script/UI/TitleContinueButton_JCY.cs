using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class TitleContinueButton_JCY : MonoBehaviour
{
    [Tooltip("세이브 파일이 없으면 버튼을 비활성화")]
    [SerializeField] private bool disableWhenNoSave = true;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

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
