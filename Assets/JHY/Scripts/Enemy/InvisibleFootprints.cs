using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(InvisibleEnemy))]
public class InvisibleFootprints : MonoBehaviour
{
    public Sprite footprintSprite;
    public float stepDistance = 0.45f;
    public float sideOffset = 0.08f;
    public float showTime = 4f;
    public float fadeOutTime = 2f;
    public float teleportDistance = 1.5f;
    public string sortingLayer = "Agent";  
    public int sortingOrder = -1;          

    private InvisibleEnemy _enemy;
    private Vector2 _lastPos;
    private float _traveled;
    private bool _leftFoot;

    private void Awake()
    {
        _enemy = GetComponent<InvisibleEnemy>();
        _lastPos = transform.position;
    }

    private void Update()
    {
        Vector2 pos = transform.position;
        Vector2 delta = pos - _lastPos;
        _lastPos = pos;

        if (!(_enemy.stateMachine.CurrentState is RouteState)) return;

        if (delta.magnitude > teleportDistance)
        {
            _traveled = 0f;
            return;
        }

        _traveled += delta.magnitude;
        if (_traveled < stepDistance) return;
        _traveled = 0f;

        Spawn(pos, delta.normalized);
    }

    private void Spawn(Vector2 pos, Vector2 dir)
    {
        Vector2 side = new Vector2(-dir.y, dir.x) * (_leftFoot ? sideOffset : -sideOffset);
        _leftFoot = !_leftFoot;

        GameObject go = new GameObject("Footprint");
        go.transform.position = pos + side;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = footprintSprite;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;

        DOTween.ToAlpha(() => sr.color, c => sr.color = c, 0f, fadeOutTime)
            .SetDelay(showTime)
            .SetLink(go)
            .OnComplete(() => Destroy(go));
    }
}
