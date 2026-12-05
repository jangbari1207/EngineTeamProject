using System.ComponentModel;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// 타임라인 대사 마커. Timeline 창의 Markers 줄(또는 컷신 오브젝트에 바인딩된 Signal 트랙)에서
// 우클릭 → "집사 컷신 대사" 로 추가하고, 인스펙터에서 대사 SO 를 넣는다.
// ButlerDeathCutscene_JCY 가 받아서 대사를 띄운다.
[DisplayName("집사 컷신 대사")]
public class CutsceneTalkMarker_JCY : Marker, INotification, INotificationOptionProvider
{
    [Tooltip("띄울 대사")]
    public TalkTextSO line;
    [Tooltip("대사가 끝날 때까지 타임라인을 멈춘다")]
    public bool pauseTimeline = true;
    [Tooltip("타이핑이 끝난 뒤 자동으로 닫히기까지 기다리는 시간 (스페이스로 바로 넘길 수 있음)")]
    [Min(0f)] public float holdTime = 1.5f;

    public PropertyName id => new PropertyName("CutsceneTalk");

    NotificationFlags INotificationOptionProvider.flags => NotificationFlags.TriggerOnce;
}
