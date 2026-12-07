using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SaveMenuOpenButton_JCY : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(SaveMenuUI_JCY.OpenMenu);
    }
}
