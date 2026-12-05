using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Bridge component for player health, including post-hit invulnerability frames.
/// </summary>
public class PlayerHealthController : MonoBehaviour
{
    public static PlayerHealthController instance;
    public static event Action<int, int> OnHealthChanged;

    [Header("Player Invulnerability (I-Frames)")]
    [SerializeField] private float invincibilityLength = 1.0f;
    [SerializeField] private float flashInterval = 0.1f;

    public int currentHealth => health != null ? health.currentHealth : 0;
    public int maxHealth => health != null ? health.maxHealth : 0;
    public bool IsInvincible { get; private set; }

    private Health health;
    private SpriteRenderer sr;
    private Coroutine _invincibilityRoutine;

    void Awake()
    {
        instance = this;
        health = GetComponent<Health>();
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
    }

    void OnEnable()
    {
        IsInvincible = false;
        if (sr != null) sr.enabled = true;

        if (health != null)
        {
            health.OnHealthChanged += HandleHealthChanged;
            health.OnDeath += HandleDeath;
        }
    }

    void OnDisable()
    {
        if (_invincibilityRoutine != null)
        {
            StopCoroutine(_invincibilityRoutine);
            _invincibilityRoutine = null;
        }
        IsInvincible = false;
        if (sr != null) sr.enabled = true;

        if (health != null)
        {
            health.OnHealthChanged -= HandleHealthChanged;
            health.OnDeath -= HandleDeath;
        }
    }

    private void HandleHealthChanged(int current, int max)
    {
        OnHealthChanged?.Invoke(current, max);
    }

    private void HandleDeath()
    {
        if (_invincibilityRoutine != null)
        {
            StopCoroutine(_invincibilityRoutine);
            _invincibilityRoutine = null;
        }
        IsInvincible = false;
        if (sr != null) sr.enabled = true;

        LevelManager.Instance.RespawnPlayer();
        health.Heal(health.maxHealth);

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.ResetKnockback();
        }
    }

    public void TakeDamage(int halfHearts = 1)
    {
        if (IsInvincible || halfHearts <= 0) return;
        if (PlayerController.Instance != null && PlayerController.Instance.EncounterLocked) return;

        health.TakeDamage(halfHearts);

        // Start i-frames if the player survived the hit
        if (currentHealth > 0 && invincibilityLength > 0f)
        {
            if (_invincibilityRoutine != null) StopCoroutine(_invincibilityRoutine);
            _invincibilityRoutine = StartCoroutine(InvincibilityRoutine());
        }
    }

    private IEnumerator InvincibilityRoutine()
    {
        IsInvincible = true;
        float endTime = Time.time + invincibilityLength;

        while (Time.time < endTime)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(Mathf.Max(0.02f, flashInterval));
        }

        if (sr != null) sr.enabled = true;
        IsInvincible = false;
        _invincibilityRoutine = null;
    }

    public void Heal(int halfHearts = 2)
    {
        health.Heal(halfHearts);
    }

    public void AddMaxHeart()
    {
        health.AddMaxHealth(2, true);
    }
}