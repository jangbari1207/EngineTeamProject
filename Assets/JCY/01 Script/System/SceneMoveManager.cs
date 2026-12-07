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
        SaveManager_JCY save = SaveManager_JCY.Instance;
        if (save != null)
            save.PrepareSceneChange();
        UnityEngine.SceneManagement.SceneManager.LoadScene(a);
        yield return null;
    }

    public void MoveSceneFade(int a)
    {
        SceneFader.Load(a, () =>
        {
            SaveManager_JCY save = SaveManager_JCY.Instance;
            if (save != null)
                save.PrepareSceneChange();
        });
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            MoveScene(nextScenenum);
        }
    }
}
