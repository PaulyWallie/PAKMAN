using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator))]
public abstract class BossBase : EnemyController
{
    public enum BossState { Waiting, Fighting, Hurt, Defeated }

    [Header("Boss Base Settings")]
    [SerializeField] protected float hurtDuration = 0.6f;
    [SerializeField] protected Vector2 playerBounceVelocity = new Vector2(5f, 10f);
    [SerializeField] protected float bounceControlGrace = 0.35f;

    [Header("Audio")]
    [SerializeField] protected AudioSource bossAudioSource;
    [SerializeField] protected AudioClip hurtClip;

    protected Animator animator;
    public BossState State { get; private set; } = BossState.Waiting;
    public event Action Defeated;

    // Only deal contact damage while actively fighting
    protected override bool CanDealContactDamage => State == BossState.Fighting;

    protected override void Awake()
    {
        base.Awake();
        animator = GetComponent<Animator>();

        // Keep physics frozen until the Timeline cutscene finishes
        if (rb != null) rb.simulated = false;
    }

    public void Start()
    {
        BeginBattle();
    }

    /// <summary>
    /// Call this from your Timeline Signal Receiver at the end of the entrance cutscene.
    /// </summary>
    public virtual void BeginBattle()
    {
        if (State != BossState.Waiting) return;

        State = BossState.Fighting;
        if (rb != null) rb.simulated = true;
        OnBattleStarted();
    }

    protected override void Update()
    {
        if (isDead || State != BossState.Fighting) return;
        HandleBossMovement();
    }

    public override void ResolveStomp(PlayerController player)
    {
        if (State != BossState.Fighting) return;

        TakeDamage(1);

        if (player != null)
        {
            float diff = player.transform.position.x - transform.position.x;
            float dir = Mathf.Abs(diff) > 0.05f ? Mathf.Sign(diff) : -1f;
            player.Launch(new Vector2(dir * playerBounceVelocity.x, playerBounceVelocity.y), bounceControlGrace);
        }
    }

    public override void TakeDamage(int damage)
    {
        if (damage <= 0 || State != BossState.Fighting || isDead) return;

        State = BossState.Hurt;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        health.TakeDamage(damage); // Triggers Die() automatically if health reaches 0

        if (bossAudioSource != null && hurtClip != null)
            bossAudioSource.PlayOneShot(hurtClip);

        if (animator != null)
            animator.SetTrigger("Hurt");

        OnDamaged();
        StartCoroutine(HurtRecoveryRoutine());
    }

    protected override void Die()
    {
        isDead = true;
        // HurtRecoveryRoutine finishes the hurt animation before disabling the boss
    }

    private IEnumerator HurtRecoveryRoutine()
    {
        yield return new WaitForSeconds(hurtDuration);

        if (isDead)
        {
            State = BossState.Defeated;
            if (AudioManager.instance != null) AudioManager.instance.PlaySFX(SoundType.Explosion);
            Defeated?.Invoke();
            gameObject.SetActive(false);
        }
        else
        {
            State = BossState.Fighting;
            OnRecoveredFromHurt();
        }
    }

    // Override these in each specific boss script (Slime, Dungeon Boss, Snow Boss)
    protected virtual void OnBattleStarted() { }
    protected virtual void HandleBossMovement() => base.Update();
    protected virtual void OnDamaged() { }
    protected virtual void OnRecoveredFromHurt() { }
}
