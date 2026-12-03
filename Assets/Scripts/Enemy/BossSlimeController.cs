using UnityEngine;

public class BossSlimeController : BossBase
{
    [Header("Slime Hop Settings")]
    [SerializeField] private Transform leftPoint;
    [SerializeField] private Transform rightPoint;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float hopForce = 6f;
    [SerializeField] private float hopInterval = 1.2f;

    private float nextHopTime;
    private float moveDirection;

    protected override void OnBattleStarted()
    {
        nextHopTime = Time.time + 0.3f;
    }

    protected override void OnRecoveredFromHurt()
    {
        nextHopTime = Time.time + 0.4f;
    }

    protected override void HandleBossMovement()
    {
        // Flip sprite based on movement direction
        if (sr != null && Mathf.Abs(rb.linearVelocity.x) > 0.1f)
            sr.flipX = rb.linearVelocity.x > 0;
    }

    private void FixedUpdate()
    {
        if (State != BossState.Fighting || rb == null || PlayerController.Instance == null) return;

        bool grounded = rb.linearVelocity.y <= 0.1f && Physics2D.Raycast(
            new Vector2(enemyCollider.bounds.center.x, enemyCollider.bounds.min.y + 0.03f),
            Vector2.down, 0.12f, groundLayer).collider != null;

        if (grounded)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (Time.time < nextHopTime) return;

            float toPlayerX = PlayerController.Instance.transform.position.x - transform.position.x;
            moveDirection = Mathf.Sign(toPlayerX);
            nextHopTime = Time.time + hopInterval;

            rb.linearVelocity = new Vector2(moveDirection * moveSpeed, hopForce);
        }
        else
        {
            // Keep inside arena bounds while airborne
            if (leftPoint != null && enemyCollider.bounds.min.x <= leftPoint.position.x) moveDirection = 1f;
            if (rightPoint != null && enemyCollider.bounds.max.x >= rightPoint.position.x) moveDirection = -1f;

            rb.linearVelocity = new Vector2(moveDirection * moveSpeed, rb.linearVelocity.y);
        }
    }
}
