using UnityEngine;

public class ButlerMonsterChase : MonoBehaviour
{
    [Tooltip("타임라인이 움직이는 집사 그림 (씬의 Square)")]
    public SpriteRenderer butler;
    public EnemyDirector director;
    [Tooltip("이 방(창고)에 들어가야만 추격이 끝난다. 비우면 일반 적처럼 끝남")]
    public Room endRoom;

    private Vector3 _lastFeet;
    private bool _hasFeet;
    private bool _started;

    private void LateUpdate()
    {
        if (_started || butler == null || butler.sprite == null) return;

        Sprite s = butler.sprite;
        Transform t = butler.transform;
        float unitPerPx = t.lossyScale.y / s.pixelsPerUnit;
        _lastFeet = new Vector3(t.position.x - (s.pivot.x - s.rect.width * 0.5f) * unitPerPx,
                                t.position.y - s.pivot.y * unitPerPx, t.position.z);
        _hasFeet = true;
    }

    public void StartChase()
    {
        if (_started) return;
        _started = true;

        Vector3 feet = _hasFeet ? _lastFeet : butler.transform.position;
        butler.gameObject.SetActive(false);

        Vector3 pos = EnemyEmergeFx.EnemyPositionFromFeet(director.enemy, feet);
        director.StartChaseAt(pos, endRoom);
    }
}
