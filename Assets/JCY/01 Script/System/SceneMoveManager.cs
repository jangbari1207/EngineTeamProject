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
