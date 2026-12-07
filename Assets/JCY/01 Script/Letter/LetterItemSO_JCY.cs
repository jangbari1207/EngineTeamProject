using UnityEngine;

[CreateAssetMenu(fileName = "NewLetter", menuName = "Inventory/Letter (JCY)")]
public class LetterItemSO_JCY : ItemSO
{
    [Header("편지 내용")]
    [Tooltip("편지 맨 위에 나오는 제목 (비워 두면 제목 줄을 숨긴다)")]
    public string letterTitle;

    [TextArea(8, 30)]
    public string letterBody;

    [Tooltip("두 번째 장부터의 내용. 한 칸이라도 넣으면 편지 화면에 '다음 장' 버튼이 생긴다")]
    [TextArea(8, 30)]
    public string[] nextPages;

    [Tooltip("이 편지만 다른 편지지를 쓰고 싶을 때 (비워 두면 편지 화면의 기본 편지지)")]
    public Sprite paperSprite;

    public int PageCount => 1 + (nextPages != null ? nextPages.Length : 0);

    public string GetPage(int index)
    {
        if (index <= 0 || nextPages == null || index > nextPages.Length)
            return letterBody;
        return nextPages[index - 1];
    }
}
