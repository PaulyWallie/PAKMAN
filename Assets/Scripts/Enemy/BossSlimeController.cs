using System.Collections.Generic;
using UnityEngine;

public class BossSlimeController : BossBase
{
    [Header("Testing")]
    [SerializeField] private bool startBattleOnStart = true;

    [Header("Size Scaling (Shrink on Hit / Grow on Heal)")]
    [Tooltip("Smallest scale ratio when down to 1 HP (e.g., 0.5 = half original size).")]
    [SerializeField] private float minScaleRatio = 0.5f;

    [Header("Rage Speed-Up (Low HP)")]
    [Tooltip("Speed multiplier when down to 1 HP (e.g., 1.75 = 75% faster).")]
    [SerializeField] private float maxSpeedMultiplier = 1.75f;

    [Header("Hit Turn Cooldown Scaling")]
    [SerializeField] private float maxTurnCooldown = 1.0f;

    [Header("Minion Slime Spawning")]
    [SerializeField] private SlimeMinion minionPrefab;
    [SerializeField] private int minionsPerHit = 2;
    [SerializeField] private int maxActiveMinions = 4;
    [SerializeField] private Vector2 launchSpeedXRange = new Vector2(3.5f, 6.5f);
    [SerializeField] private Vector2 launchSpeedYRange = new Vector2(5f, 8.5f);
    [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.5f);


    private int maxHealth;
    private float baseMoveSpeed;
    private float baseTurnCooldown;
    private Vector3 initialScale;
    private float _pendingHeal;
    private readonly List<SlimeMinion> _activeMinions = new List<SlimeMinion>();

    protected override void Awake()
    {
        base.Awake();
        initialScale = transform.localScale;
        baseMoveSpeed = moveSpeed;
        baseTurnCooldown = edgeDetectionSeings.turnCooldown;
    }

    private void Start()
    {
        if (health != null)
        {
            maxHealth = Mathf.Max(1, health.maxHealth);
        }

        if (startBattleOnStart)
        {
            BeginBattle();
        }
    }

    protected override void OnDamaged()
    {
        UpdateRageStats();
        SpawnMinions();
    }

    private void SpawnMinions()
    {
        if (minionPrefab == null || isDead) return;

        _activeMinions.RemoveAll(m => m == null);

        for (int i = 0; i < minionsPerHit; i++)
        {
            if (_activeMinions.Count >= maxActiveMinions) break;

            // Pick a random left (-1) or right (1) direction and random arc speeds
            float dirX = Random.value < 0.5f ? -1f : 1f;
            float speedX = Random.Range(launchSpeedXRange.x, launchSpeedXRange.y);
            float speedY = Random.Range(launchSpeedYRange.x, launchSpeedYRange.y);

            Vector3 spawnPos = transform.position + new Vector3(spawnOffset.x * dirX, spawnOffset.y, 0f);
            Vector2 velocity = new Vector2(speedX * dirX, speedY);

            SlimeMinion minion = Instantiate(minionPrefab, spawnPos, Quaternion.identity);
            minion.Initialize(this, velocity, enemyCollider);
            _activeMinions.Add(minion);
        }
    }
public void OnMinionRejoined(SlimeMinion minion, float healAmount)
    {
        UnregisterMinion(minion);

        if (isDead || health == null || healAmount <= 0f) return;

        if (health.currentHealth >= maxHealth)
        {
            _pendingHeal = 0f;
            UpdateRageStats();
            return;
        }

        _pendingHeal += healAmount;
        int wholeHeal = Mathf.FloorToInt(_pendingHeal);

        if (wholeHeal > 0)
        {
            _pendingHeal -= wholeHeal;
            health.Heal(wholeHeal);
        }

        // Immediately updates visual size, speed, and turn cooldown—even on a 0.5f half-heal
        UpdateRageStats();
    }

    public void UnregisterMinion(SlimeMinion minion)
    {
        _activeMinions.Remove(minion);
    }

    private void UpdateRageStats()
    {
        if (health == null || maxHealth <= 1) return;

        float effectiveHealth = Mathf.Clamp(health.currentHealth + _pendingHeal, 1f, maxHealth);
        float hpRatio = Mathf.Clamp01((effectiveHealth - 1f) / (maxHealth - 1f));
        float rageProgress = 1f - hpRatio;

        // Shrink when hurt, grow back up immediately on every minion rejoin
        float scaleMultiplier = Mathf.Lerp(minScaleRatio, 1f, hpRatio);
        transform.localScale = initialScale * scaleMultiplier;

        // Speed up when hurt, slow back down when healed
        moveSpeed = baseMoveSpeed * Mathf.Lerp(1f, maxSpeedMultiplier, rageProgress);
        edgeDetectionSeings.turnCooldown = Mathf.Lerp(baseTurnCooldown, maxTurnCooldown, rageProgress);
    }

    protected override void OnDeath()
    {
        for (int i = _activeMinions.Count - 1; i >= 0; i--)
        {
            if (_activeMinions[i] != null)
            {
                Destroy(_activeMinions[i].gameObject);
            }
        }
        _activeMinions.Clear();
    }
}
