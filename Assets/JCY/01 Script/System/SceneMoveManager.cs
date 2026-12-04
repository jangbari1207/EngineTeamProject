using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneMoveManager : MonoSingleton<SceneMoveManager>
{
    public void MoveScene(int a)
    {
        StartCoroutine(SceneCo(a));
    }

    public IEnumerator SceneCo(int a)
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(a);
        yield return null;
    }
}
