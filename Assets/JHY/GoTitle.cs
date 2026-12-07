using UnityEngine;
using UnityEngine.SceneManagement;

public class GoTitle : MonoBehaviour
{
    [SerializeField] private GameObject setting;
     public void GoTitleScene()
    {
        SceneManager.LoadScene("Intro");
    }
}
