using System.Collections.Generic;
using UnityEngine;

public class SlimeController : EnemyController
{
    [Header("Hit Shrink")]
    [SerializeField] private float _minScaleRatio = 0.4f;

    [Header("Small Slime Separation")]
    [SerializeField] private float _separationDuration = 0.4f;
    [SerializeField] private float _separationCooldown = 0.65f;
    [SerializeField] private float _separationSpeed = 2.5f;

    private float _motionUntil, _motionX;
    private float _separationReadyAt;
    private float _collisionGraceUntil;
    private readonly List<Collider2D> _ignoredColliders = new List<Collider2D>(2);

    private int _maxHealth;
    private Vector3 _initialScale;

    protected virtual bool CanMove => !isDead;
    protected virtual bool CanSeparateFromSlimes => true;
    public bool IsBeingLaunched => Time.time < _motionUntil;
    protected override bool CanDealContactDamage => base.CanDealContactDamage && Time.time >= _collisionGraceUntil;

    protected override void Awake()
    {
        base.Awake();
        _initialScale = transform.localScale;
        if (health != null) _maxHealth = Mathf.Max(1, health.currentHealth);
    }

    public override void TakeDamage(int damage)
    {
        if (isDead || isInvulnerable || damage <= 0) return;

        base.TakeDamage(damage);

        if (!isDead)
        {
            ShrinkToCurrentHP();
        }
    }

    private void ShrinkToCurrentHP()
    {
        if (health == null || _maxHealth <= 0) return;

        float hpPercent = Mathf.Clamp01((float)health.currentHealth / _maxHealth);
        float scaleMultiplier = Mathf.Lerp(_minScaleRatio, 1f, hpPercent);
        transform.localScale = _initialScale * scaleMultiplier;
    }

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        base.OnCollisionEnter2D(collision);
        if (!CanSeparateFromSlimes || !CanMove || IsBeingLaunched || Time.time < _separationReadyAt) return;

        var other = collision.collider.GetComponent<SlimeController>();
        if (other == null || !other.CanSeparateFromSlimes || !other.CanMove || other.IsBeingLaunched || Time.time < other._separationReadyAt) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            var contact = collision.GetContact(i);
            if (Mathf.Abs(contact.normal.x) < 0.6f) continue;

            float difference = transform.position.x - other.transform.position.x;
            float direction = Mathf.Abs(difference) > 0.01f ? Mathf.Sign(difference) : Mathf.Sign(contact.normal.x);
            Separate(direction);
            other.Separate(-direction);
            return;
        }
    }

    private void Separate(float direction)
    {
        _separationReadyAt = Time.time + _separationCooldown;
        _motionX = direction * _separationSpeed;
        _motionUntil = Time.time + _separationDuration;
        isMovingRight = direction > 0f;
        if (rb != null) rb.linearVelocity = new Vector2(_motionX, rb.linearVelocity.y);
    }

    public void Launch(Vector2 velocity, float duration, Collider2D source = null, Collider2D player = null)
    {
        if (rb == null || isDead) return;
        ClearIgnoredCollisions();
        _motionX = velocity.x;
        _motionUntil = Time.time + Mathf.Max(duration, Time.fixedDeltaTime);
        _collisionGraceUntil = _motionUntil;
        rb.simulated = true;
        rb.linearVelocity = velocity;
        IgnoreTemporarily(source);
        IgnoreTemporarily(player);
    }

    private void IgnoreTemporarily(Collider2D other)
    {
        if (enemyCollider == null || other == null || other == enemyCollider || Physics2D.GetIgnoreCollision(enemyCollider, other)) return;
        Physics2D.IgnoreCollision(enemyCollider, other, true);
        _ignoredColliders.Add(other);
    }

    private void ClearIgnoredCollisions()
    {
        foreach (var other in _ignoredColliders)
            if (enemyCollider != null && other != null) Physics2D.IgnoreCollision(enemyCollider, other, false);
        _ignoredColliders.Clear();
    }

    protected void ResetSlimeMotion()
    {
        _motionUntil = _separationReadyAt = _collisionGraceUntil = 0f;
        _motionX = 0f;
        ClearIgnoredCollisions();
    }

    protected override void OnDisable()
    {
        ResetSlimeMotion();
        base.OnDisable();
    }

    protected override void Update()
    {
        if (!IsBeingLaunched && _ignoredColliders.Count > 0) ClearIgnoredCollisions();
        if (!CanMove || IsBeingLaunched) return;
        base.Update();
    }

    protected virtual void FixedUpdate()
    {
        if (!CanMove || rb == null) return;
        if (IsBeingLaunched)
        {
            rb.linearVelocity = new Vector2(_motionX, rb.linearVelocity.y);
        }
    }
}