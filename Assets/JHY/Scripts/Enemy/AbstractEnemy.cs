using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Tilemaps;

public abstract class AbstractEnemy : MonoBehaviour
{
    [Header("참조")]
    public GameObject visual;
    public Tilemap wallMap;
    [Header("속도")]
    public float chaseSpeed = 3.8f;

    public Animator AnimCompo { get; private set; }
    public Vector3Int Facing { get { return _facing; } }
    private Vector3Int _facing = Vector3Int.down;
    private TilePathfinder _pathfinder;
    private Vector3 _moveTarget;
    private bool _moving;
    private Collider2D _colliders;

    protected virtual void Awake()
    {
        _colliders = GetComponent<Collider2D>();
        AnimCompo = GetComponentInChildren<Animator>(true);
        _pathfinder = new TilePathfinder(wallMap, 256);
    }

    public void MoveTo(Vector2 dest, float speed, Vector3Int destFacing)
    {
        if (_moving)
        {
            transform.position = Vector3.MoveTowards(transform.position, _moveTarget, speed * Time.deltaTime);
            if (transform.position == _moveTarget) _moving = false;
            return;
        }

        Vector3Int myCell = wallMap.WorldToCell(transform.position);
        Vector3Int goalCell = wallMap.WorldToCell(dest);
        Vector3Int nextCell = _pathfinder.GetNextCell(myCell, goalCell, _facing, destFacing);

        if (nextCell == myCell) return;

        _facing = nextCell - myCell;
        _moveTarget = wallMap.GetCellCenterWorld(nextCell);
        _moving = true;
    }
    public bool MoveStraight(Vector3Int dir, float speed)
    {
        float step = speed * Time.deltaTime;

        for (int i = 0; i < 2; i++)
        {
            if (!_moving)
            {
                Vector3Int nextCell = wallMap.WorldToCell(transform.position) + dir;
                if (wallMap.HasTile(nextCell)) return false;

                _facing = dir;
                _moveTarget = wallMap.GetCellCenterWorld(nextCell);
                _moving = true;
            }

            float dist = Vector3.Distance(transform.position, _moveTarget);
            transform.position = Vector3.MoveTowards(transform.position, _moveTarget, step);
            if (transform.position != _moveTarget) return true;

            _moving = false;
            step -= dist;
            if (step <= 0f) return true;
        }
        return true;
    }
    public bool HasArrived(Vector2 dest)
    {
        return !_moving && wallMap.WorldToCell(transform.position) == wallMap.WorldToCell(dest);
    }
    public bool CanSee(Vector2 target, float range)
    {
        Vector2 from = transform.position;
        float dist = Vector2.Distance(from, target);
        if (dist > range) return false;

        int count = Mathf.CeilToInt(dist / (wallMap.cellSize.x * 0.25f));
        for (int i = 1; i < count; i++)
        {
            Vector2 p = Vector2.Lerp(from, target, (float)i / count);
            if (wallMap.HasTile(wallMap.WorldToCell(p))) return false;
        }
        return true;
    }
    public int GetPathCost(Vector2 from, Vector2 to)
    {
        return _pathfinder.GetPathCost(wallMap.WorldToCell(from), wallMap.WorldToCell(to));
    }

    public void StopMove()
    {
        _moving = false;
    }

    public void Teleport(Vector2 pos)
    {
        Vector3Int cell = wallMap.WorldToCell(pos);
        transform.position = wallMap.GetCellCenterWorld(cell);
        _moving = false;
    }

    public void SetVisible(bool on)
    {
        if (visual != null) visual.SetActive(on);
        if (_colliders != null) _colliders.enabled = on;
    }

    public virtual void AniEndTrigger()
    {
    }
}
