using System.ComponentModel;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// 타임라인 노트 마커. 이 시점에 노트를 인벤토리에 넣고 대답 대사를 띄운 뒤,
// 플레이어가 인벤토리에서 노트를 열었다 닫을 때까지 타임라인을 멈춘다.
// ButlerDeathCutscene_JCY 가 받아서 처리한다.
[DisplayName("집사 컷신 노트 읽기")]
public class CutsceneNoteMarker_JCY : Marker, INotification, INotificationOptionProvider
{
    [Tooltip("플레이어에게 줄 노트 (편지 아이템)")]
    public LetterItemSO_JCY note;
    [Tooltip("노트를 받은 뒤 띄울 대사 (비우면 대사 없이 바로 기다림)")]
    public TalkTextSO replyLine;
    [Tooltip("대답 대사 타이핑이 끝난 뒤 자동으로 닫히기까지 기다리는 시간")]
    [Min(0f)] public float replyHoldTime = 1.5f;
    [Tooltip("노트를 닫은 뒤 인벤토리까지 닫아야 컷신이 이어진다")]
    public bool waitInventoryClosed = true;

    public PropertyName id => new PropertyName("CutsceneNote");

    NotificationFlags INotificationOptionProvider.flags => NotificationFlags.TriggerOnce;
}
