using UnityEngine;

public class SlimeController : EnemyController
{
    [Header("Hit Shrink")]
    [SerializeField] private float _minScaleRatio = 0.4f;

    private int _maxHealth;
    private Vector3 _initialScale;

    protected override void Awake()
    {
        base.Awake();
        _initialScale = transform.localScale;
    }

    private void Start()
    {
        if (health != null)
        {
            _maxHealth = Mathf.Max(1, health.maxHealth);
        }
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
}
