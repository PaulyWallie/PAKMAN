using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Base class for all enemies. Patrols via EdgeDetection or Waypoints,
/// chases briefly when the player is within close range, and returns to patrol.
/// </summary>
[RequireComponent(typeof(Collider2D), typeof(Health))]
public class EnemyController : MonoBehaviour
{
    public enum PatrolMode { EdgeDetection, Waypoints }

    [System.Serializable]
    public class EdgeDetectionSettings
    {
        public bool isMovingRight = true;
        public Transform detectionPoint;
        public float wallCheckDistance = 0.2f;
        public float floorCheckDistance = 0.5f;
        public LayerMask whatIsGround;
        public float turnCooldown = 0.2f;
    }

    [System.Serializable]
    public class WaypointSettings
    {
        public Vector3[] patrolPoints;
        public int currentWaypoint;
        public float pointStopThreshold = 0.2f;
    }

    [Header("Base Settings")]
    public int contactDamage = 1;
    public float moveSpeed = 2f;
    public PatrolMode patrolMode = PatrolMode.EdgeDetection;

    [Header("Close-Range Chase (Danger Zone)")]
    [Tooltip("How close the player must be (in Unity units/meters) to trigger a chase. Set to 0 to disable.")]
    public float chaseDistance = 1f;
    [Tooltip("Speed boost while chasing the player.")]
    public float chaseSpeedMultiplier = 1.35f;

    [Header("Hit Invulnerability & Flash")]
    [SerializeField] protected float invulnerabilityDuration = 0.5f;
    [SerializeField] protected float blinkInterval = 0.08f;

    [Header("Patrol Settings")]
    public EdgeDetectionSettings edgeDetectionSeings = new EdgeDetectionSettings();
    public WaypointSettings waypointSettings = new WaypointSettings();

    protected float turnTimer;
    protected bool isDead;
    protected bool isInvulnerable;
    protected Collider2D enemyCollider;
    protected Health health;
    protected Rigidbody2D rb;
    protected SpriteRenderer sr;
    private Coroutine _invulnerabilityRoutine;

    // Keeps SlimeController working without changes
    public bool isMovingRight
    {
        get => edgeDetectionSeings.isMovingRight;
        set => edgeDetectionSeings.isMovingRight = value;
    }

    protected virtual void Awake()
    {
        enemyCollider = GetComponent<Collider2D>();
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();

        if (patrolMode == PatrolMode.Waypoints &&
            (waypointSettings.patrolPoints == null || waypointSettings.patrolPoints.Length == 0))
        {
            waypointSettings.patrolPoints = new Vector3[] { transform.position };
        }
    }

    protected virtual void OnEnable()
    {
        isInvulnerable = false;
        if (sr != null) sr.enabled = true;

        if (health != null)
        {
            health.OnDeath += Die;
        }
    }

    protected virtual void OnDisable()
    {
        if (_invulnerabilityRoutine != null)
        {
            StopCoroutine(_invulnerabilityRoutine);
            _invulnerabilityRoutine = null;
        }
        isInvulnerable = false;
        if (sr != null) sr.enabled = true;

        if (health != null)
        {
            health.OnDeath -= Die;
        }
    }

    protected virtual void Update()
    {
        if (isDead) return;

        if (turnTimer > 0)
            turnTimer -= Time.deltaTime;

        if (ShouldChasePlayer())
        {
            HandleCloseChase();
            return;
        }

        if (patrolMode == PatrolMode.EdgeDetection)
        {
            HandleEdgeDetectionPatrol();
        }
        else if (patrolMode == PatrolMode.Waypoints)
        {
            HandleWaypointPatrol();
        }
    }

    protected virtual bool ShouldChasePlayer()
    {
        if (chaseDistance <= 0f || PlayerController.Instance == null) return false;
        if (PlayerController.Instance.EncounterLocked) return false;

        Vector2 toPlayer = PlayerController.Instance.transform.position - transform.position;
        return toPlayer.sqrMagnitude <= chaseDistance * chaseDistance;
    }

    protected virtual void HandleCloseChase()
    {
        Vector2 toPlayer = PlayerController.Instance.transform.position - transform.position;
        float chaseSpeed = moveSpeed * chaseSpeedMultiplier;

        // Ground enemies chase horizontally while respecting ledges and walls
        if (patrolMode == PatrolMode.EdgeDetection)
        {
            if (Mathf.Abs(toPlayer.x) > 0.05f)
            {
                bool wantRight = toPlayer.x > 0f;
                if (wantRight != edgeDetectionSeings.isMovingRight)
                {
                    Flip();
                }
            }

            // Stop at platform edges/walls instead of walking off a cliff
            if (edgeDetectionSeings.detectionPoint != null && IsBlockedAhead())
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                UpdateVisuals();
                return;
            }

            float velocityX = edgeDetectionSeings.isMovingRight ? chaseSpeed : -chaseSpeed;
            if (rb != null) rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y);
        }
        else
        {
            // Flying enemies chase directly in 2D toward the player
            Vector2 direction = toPlayer.normalized;
            if (rb != null) rb.linearVelocity = direction * chaseSpeed;
        }

        UpdateVisuals();
    }

    private bool IsBlockedAhead()
    {
        if (edgeDetectionSeings.detectionPoint == null) return false;

        Vector2 forwardDir = edgeDetectionSeings.isMovingRight ? Vector2.right : Vector2.left;

        bool prevQueries = Physics2D.queriesStartInColliders;
        Physics2D.queriesStartInColliders = false;

        RaycastHit2D wallHit = Physics2D.Raycast(
            edgeDetectionSeings.detectionPoint.position,
            forwardDir,
            edgeDetectionSeings.wallCheckDistance,
            edgeDetectionSeings.whatIsGround);

        RaycastHit2D floorHit = Physics2D.Raycast(
            edgeDetectionSeings.detectionPoint.position,
            Vector2.down,
            edgeDetectionSeings.floorCheckDistance,
            edgeDetectionSeings.whatIsGround);

        Physics2D.queriesStartInColliders = prevQueries;

        return wallHit.collider != null || floorHit.collider == null;
    }

    protected virtual void HandleEdgeDetectionPatrol()
    {
        float velocityX = edgeDetectionSeings.isMovingRight ? moveSpeed : -moveSpeed;
        if (rb != null) rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y);

        if (turnTimer > 0 || edgeDetectionSeings.detectionPoint == null)
        {
            UpdateVisuals();
            return;
        }

        if (IsBlockedAhead())
        {
            Flip();
        }

        UpdateVisuals();
    }

    protected virtual void HandleWaypointPatrol()
    {
        var points = waypointSettings.patrolPoints;
        if (points == null || points.Length == 0) return;

        Vector3 targetPoint = points[waypointSettings.currentWaypoint];
        Vector2 direction = (Vector2)(targetPoint - transform.position);

        if (direction.magnitude < waypointSettings.pointStopThreshold)
        {
            waypointSettings.currentWaypoint = (waypointSettings.currentWaypoint + 1) % points.Length;
            return;
        }

        Vector2 velocity = direction.normalized * moveSpeed;

        if (rb != null)
        {
            if (rb.bodyType == RigidbodyType2D.Dynamic && rb.gravityScale > 0)
                rb.linearVelocity = new Vector2(velocity.x, rb.linearVelocity.y);
            else
                rb.linearVelocity = velocity;
        }

        UpdateVisuals();
    }

    protected virtual void Flip()
    {
        edgeDetectionSeings.isMovingRight = !edgeDetectionSeings.isMovingRight;
        turnTimer = edgeDetectionSeings.turnCooldown;

        if (rb != null) rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

        if (edgeDetectionSeings.detectionPoint != null)
        {
            Vector3 pos = edgeDetectionSeings.detectionPoint.localPosition;
            edgeDetectionSeings.detectionPoint.localPosition = new Vector3(-pos.x, pos.y, pos.z);
        }
    }

    protected virtual void UpdateVisuals()
    {
        if (sr != null && rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.1f)
        {
            sr.flipX = rb.linearVelocity.x > 0;
        }
    }

    protected virtual bool CanDealContactDamage => !isInvulnerable;
    private void TryDealConctDamage(Collision2D collision)
    {
        if (isDead || !CanDealContactDamage) return;
        if (!collision.collider.CompareTag("Player")) return;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.7f) return;
        }

        DamagePlayer();
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
       TryDealConctDamage(collision);
    }
    protected virtual void OnCollisionStay2D(Collision2D collision)
    {
        TryDealConctDamage(collision);
    }


    public virtual void ResolveStomp(PlayerController player)
    {
        if (isDead || isInvulnerable) return;

        TakeDamage(1);
        if (player != null) player.Bounce();
    }

    public virtual void TakeDamage(int damage)
    {
        if (isDead || isInvulnerable || damage <= 0) return;

        health.TakeDamage(damage);

        if (!isDead && invulnerabilityDuration > 0f)
        {
            if (_invulnerabilityRoutine != null) StopCoroutine(_invulnerabilityRoutine);
            _invulnerabilityRoutine = StartCoroutine(InvulnerabilityFlashRoutine());
        }
    }

    private IEnumerator InvulnerabilityFlashRoutine()
    {
        isInvulnerable = true;
        float endTime = Time.time + invulnerabilityDuration;

        while (Time.time < endTime && !isDead)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(Mathf.Max(0.02f, blinkInterval));
        }

        if (sr != null) sr.enabled = true;
        isInvulnerable = false;
        _invulnerabilityRoutine = null;
    }

    private void DamagePlayer()
    {
        if (PlayerController.Instance != null && PlayerController.Instance.EncounterLocked) return;
        if (PlayerHealthController.instance == null || PlayerHealthController.instance.IsInvincible) return;

        if (PlayerController.Instance != null)
            PlayerController.Instance.KnockBack(transform.position);
        if (PlayerHealthController.instance != null)
            PlayerHealthController.instance.TakeDamage(contactDamage);
    }

    protected virtual void Die()
    {
        isDead = true;
        OnDeath();
        if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SoundType.Explosion);
        gameObject.SetActive(false);
    }

    protected virtual void OnDeath() { }

    protected virtual void OnDrawGizmos()
    {
        if (chaseDistance > 0f)
        {
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, chaseDistance);
        }

        if (patrolMode == PatrolMode.Waypoints && waypointSettings != null &&
            waypointSettings.patrolPoints != null && waypointSettings.patrolPoints.Length > 0)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypointSettings.patrolPoints.Length; i++)
            {
                Gizmos.DrawWireSphere(waypointSettings.patrolPoints[i], 0.2f);
                int next = (i + 1) % waypointSettings.patrolPoints.Length;
                Gizmos.DrawLine(waypointSettings.patrolPoints[i], waypointSettings.patrolPoints[next]);
            }
        }

        if (patrolMode == PatrolMode.EdgeDetection && edgeDetectionSeings != null &&
            edgeDetectionSeings.detectionPoint != null)
        {
            Gizmos.color = Color.red;
            Vector2 forwardDir = edgeDetectionSeings.isMovingRight ? Vector2.right : Vector2.left;
            Gizmos.DrawLine(edgeDetectionSeings.detectionPoint.position,
                (Vector2)edgeDetectionSeings.detectionPoint.position + forwardDir * edgeDetectionSeings.wallCheckDistance);
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(edgeDetectionSeings.detectionPoint.position,
                (Vector2)edgeDetectionSeings.detectionPoint.position + Vector2.down * edgeDetectionSeings.floorCheckDistance);
        }
    }
}
