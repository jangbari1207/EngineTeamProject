using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

// 개발자 키: 어느 씬에서든 W A K M U M 을 차례로 누르면 '집사의 노트' 를 얻고 2층으로 이동한다.
// 씬에 놓지 않아도 게임이 시작되면 자동으로 만들어진다. 빌드에도 들어가므로 출시 전에는 이 파일을 지운다.
// 글자가 아니라 키 위치로 확인해서 한글 입력 상태에서도 된다.
public class DevCheatKey_JCY : MonoBehaviour
{
    private static readonly Key[] Code = { Key.W, Key.A, Key.K, Key.M, Key.U, Key.M };
    private const float MaxKeyGap = 3f;   // 다음 글자를 이 시간 안에 안 누르면 처음부터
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
        // 게임이 멈춘 창에서도 되도록 unscaledTime 을 쓴다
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

        // 열려 있는 창을 닫고 멈춘 시간을 풀어 준다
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
                    save.PrepareSceneChange();   // 가진 아이템을 2층으로 가져간다
            }

            SceneManager.LoadScene(SecondFloorScene);

            // 씬 로드 → SaveManager 가 가져온 아이템을 넣은 다음에 노트를 준다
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
