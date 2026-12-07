using System.ComponentModel;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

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
