using UnityEngine;

/// <summary>
/// 편지 아이템. ItemSO 를 그대로 물려받으므로 기존 아이템처럼 줍기·인벤토리·세이브가 똑같이 된다.
/// 인벤토리에서 이 아이템을 누르면 편지 화면(LetterUI_JCY)에 아래 내용이 나온다.
/// 만들기 : Project 창 우클릭 > Create > Inventory > Letter (JCY)
/// </summary>
[CreateAssetMenu(fileName = "NewLetter", menuName = "Inventory/Letter (JCY)")]
public class LetterItemSO_JCY : ItemSO
{
    [Header("편지 내용")]
    [Tooltip("편지 맨 위에 나오는 제목 (비워 두면 제목 줄을 숨긴다)")]
    public string letterTitle;

    [TextArea(8, 30)]
    public string letterBody;

    [Tooltip("이 편지만 다른 편지지를 쓰고 싶을 때 (비워 두면 편지 화면의 기본 편지지)")]
    public Sprite paperSprite;
}
