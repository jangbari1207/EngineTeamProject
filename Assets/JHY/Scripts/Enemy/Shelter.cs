using UnityEngine;
using UnityEngine.InputSystem;

public class Shelter : MonoBehaviour
{
    public PlayerTracker tracker;
    public EnemyDirector director;
    public GameObject playerVisual;
    public MonoBehaviour playerMove;
    public Collider2D playerCollider;
    public float useDistance = 1.2f;

    private bool _hiding;

    private void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (_hiding)
                Exit();
            else if (Vector2.Distance(transform.position, tracker.PPosition) <= useDistance)
                Enter();
        }
    }

    private void Enter()
    {
        _hiding = true;
        playerVisual.SetActive(false);
        playerMove.enabled = false;
        playerCollider.enabled = false;
        director.OnPlayerHide();
    }

    private void Exit()
    {
        _hiding = false;
        playerVisual.SetActive(true);
        playerMove.enabled = true;
        playerCollider.enabled = true;
        director.OnPlayerUnhide();
    }
    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, useDistance);
        Gizmos.color = Color.red;
    }
}
