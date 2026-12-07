using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

public class DevCheatKey_JCY : MonoBehaviour
{
    private static readonly Key[] Code = { Key.W, Key.A, Key.K, Key.M, Key.U, Key.M };
    private const float MaxKeyGap = 3f;
    private const string SecondFloorScene = "Second_Floor_tileArt_JCY";
    private const string NoteItemId = "ButlerNote";

    private int progress;
    private float lastKeyTime;
    private bool running;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject host = new GameObject("DevCheatKey_JCY");
        DontDestroyOnLoad(host);
        host.AddComponent<DevCheatKey_JCY>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || running)
            return;

        foreach (KeyControl key in keyboard.allKeys)
        {
            if (key != null && key.wasPressedThisFrame)
                Advance(key.keyCode);
        }
    }

    private void Advance(Key pressed)
    {
        if (Time.unscaledTime - lastKeyTime > MaxKeyGap)
            progress = 0;
        lastKeyTime = Time.unscaledTime;

        if (pressed == Code[progress])
            progress++;
        else
            progress = pressed == Code[0] ? 1 : 0;

        if (progress < Code.Length)
            return;

        progress = 0;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        running = true;
        Debug.Log("[DevCheat] 개발자 키 입력: 집사의 노트 + 2층 이동");

        CloseAllPanels_JCY.CloseAll();
        foreach (SaveMenuUI_JCY menu in FindObjectsByType<SaveMenuUI_JCY>(FindObjectsSortMode.None))
            menu.Close();
        Time.timeScale = 1f;

        if (SceneManager.GetActiveScene().name != SecondFloorScene)
        {
            SaveManager_JCY save = SaveManager_JCY.Instance;
            if (save != null)
            {
                if (save.WaitingForStartChoice)
                    save.BeginNewGameFromTitle();
                else
                    save.PrepareSceneChange();
            }

            SceneManager.LoadScene(SecondFloorScene);

            for (int i = 0; i < 3; i++)
                yield return null;
        }

        GiveNote();
        running = false;
    }

    private static void GiveNote()
    {
        ItemSO note = ItemDatabase_JCY.Find(NoteItemId);
        InventoryManager inventory = InventoryManager.instance;
        if (note == null || inventory == null)
        {
            Debug.LogWarning("[DevCheat] 집사의 노트 또는 인벤토리를 찾지 못했습니다.");
            return;
        }

        if (!inventory.HasItem(note))
            inventory.AddItem(note, 1);
    }
}
