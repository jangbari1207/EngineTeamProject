using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 버튼에 붙이면 누를 때 세이브창(SaveMenuUI_JCY)을 연다.
/// 설정창 안에 [세이브] 버튼을 만들고 이 컴포넌트만 붙이면 된다 (OnClick 연결 필요 없음).
/// </summary>
[RequireComponent(typeof(Button))]
public class SaveMenuOpenButton_JCY : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(SaveMenuUI_JCY.OpenMenu);
    }
}
