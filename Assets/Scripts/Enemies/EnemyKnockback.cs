using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyKnockback : MonoBehaviour, IKnockbackable
{
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float knockbackDuration = 0.15f;
    [SerializeField] private float knockbackDamping = 12f;

    private Vector2 currentKnockback;
    private float knockbackTimer;

    public bool IsKnockedBack => knockbackTimer > 0f;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        if (knockbackTimer <= 0f)
            return;

        knockbackTimer -= Time.fixedDeltaTime;

        rb.linearVelocity = currentKnockback;

        currentKnockback = Vector2.Lerp(
            currentKnockback,
            Vector2.zero,
            knockbackDamping * Time.fixedDeltaTime
        );

        if (knockbackTimer <= 0f)
        {
            knockbackTimer = 0f;
            currentKnockback = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void ApplyKnockback(Vector2 force)
    {
        currentKnockback = force;
        knockbackTimer = knockbackDuration;
    }
}
