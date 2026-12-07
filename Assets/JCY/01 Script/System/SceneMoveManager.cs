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

    // 화면을 검게 페이드아웃했다가 다음 씬에서 페이드인 (인트로 Play/Continue, 설정창 Title 버튼용)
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
