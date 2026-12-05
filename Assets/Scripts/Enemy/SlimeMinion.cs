using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SlimeController), typeof(Rigidbody2D))]
public class SlimeMinion : MonoBehaviour
{
    [Header("Minion Rejoin Settings")]
    [SerializeField] private float scatterDuration = 1.2f;
    [SerializeField] private float rejoinSpeed = 3.5f;
    [SerializeField] private float rejoinDistance = 0.9f;
    [SerializeField] private float healAmount = 0.5f;

    private BossSlimeController _boss;
    private SlimeController _slime;
    private Rigidbody2D _rb;
    private Collider2D _collider;
    private float _rejoinAtTime;
    private bool _hasRejoined;

    private void Awake()
    {
        _slime = GetComponent<SlimeController>();
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
    }

    public void Initialize(BossSlimeController boss, Vector2 launchVelocity, Collider2D bossCollider)
    {
        _boss = boss;
        _rejoinAtTime = Time.time + scatterDuration;

        // Launch outward directly via Rigidbody2D
        if (_rb != null)
        {
            _rb.simulated = true;
            _rb.linearVelocity = launchVelocity;
        }

        // Briefly ignore collisions with the boss and player while scattering
        StartCoroutine(TemporaryIgnoreCollisions(bossCollider));
    }

    private IEnumerator TemporaryIgnoreCollisions(Collider2D bossCollider)
    {
        if (_collider == null) yield break;

        Collider2D playerCollider = PlayerController.Instance != null
            ? PlayerController.Instance.GetComponent<Collider2D>()
            : null;

        if (bossCollider != null) Physics2D.IgnoreCollision(_collider, bossCollider, true);
        if (playerCollider != null) Physics2D.IgnoreCollision(_collider, playerCollider, true);

        yield return new WaitForSeconds(scatterDuration);

        if (_collider != null)
        {
            if (bossCollider != null) Physics2D.IgnoreCollision(_collider, bossCollider, false);
            if (playerCollider != null) Physics2D.IgnoreCollision(_collider, playerCollider, false);
        }
    }

    private void Update()
    {
        if (_hasRejoined) return;

        // Clean up if the boss is defeated or gone
        if (_boss == null || !_boss.gameObject.activeInHierarchy || _boss.State == BossBase.BossState.Defeated)
        {
            Destroy(gameObject);
            return;
        }

        // Wait until the outward scatter finishes before turning back toward the boss
        if (Time.time < _rejoinAtTime) return;

        Vector2 toBoss = (Vector2)_boss.transform.position - (Vector2)transform.position;

        if (Mathf.Abs(toBoss.x) <= rejoinDistance && Mathf.Abs(toBoss.y) <= rejoinDistance + 0.5f)
        {
            RejoinBoss();
            return;
        }

        float dirX = Mathf.Sign(toBoss.x);
        _slime.isMovingRight = dirX > 0f;
        if (_rb != null)
        {
            _rb.linearVelocity = new Vector2(dirX * rejoinSpeed, _rb.linearVelocity.y);
        }
    }

    private void RejoinBoss()
    {
        if (_hasRejoined) return;
        _hasRejoined = true;

        _boss.OnMinionRejoined(this, healAmount);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (!_hasRejoined && _boss != null)
        {
            _boss.UnregisterMinion(this);
        }
    }
}
