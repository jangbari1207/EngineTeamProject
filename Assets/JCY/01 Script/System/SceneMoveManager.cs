using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneMoveManager : MonoSingleton<SceneMoveManager>
{
    public int nextScenenum;
    public void MoveScene(int a)
    {
        StartCoroutine(SceneCo(a));
    }

    public IEnumerator SceneCo(int a)
    {
        // 떠나기 전 인벤토리를 기억해 두면 다음 씬에서 SaveManager 가 그대로 넣어 준다
        SaveManager_JCY save = SaveManager_JCY.Instance;
        if (save != null)
            save.PrepareSceneChange();
        UnityEngine.SceneManagement.SceneManager.LoadScene(a);
        yield return null;
    }

    public void Quit()
    {
        Application.Quit();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            MoveScene(nextScenenum);
        }
    }
}
