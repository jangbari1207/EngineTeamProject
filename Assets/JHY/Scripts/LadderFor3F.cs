using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public class LadderFor3F : MonoBehaviour
{
    [SerializeField] private string sceneName = "3F";
    private bool _playerInRange;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = false;
    }

    private void Update()
    {
        if (_playerInRange && Keyboard.current.eKey.wasPressedThisFrame)
        {
            SaveManager_JCY save = SaveManager_JCY.Instance;
            if (save != null)
                save.PrepareSceneChange();
            SceneManager.LoadScene(sceneName);
        }
    }
}
