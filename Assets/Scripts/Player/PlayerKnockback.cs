using UnityEngine;

public class PlayerKnockback : MonoBehaviour, IKnockbackable
{
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float knockbackDuration = 0.15f;
    [SerializeField] private float knockbackDamping = 12f;

    private WeaponHolder weaponHolder;

    private Vector2 currentKnockback;
    private float knockbackTimer;

    public bool IsKnockedBack => knockbackTimer > 0f;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        weaponHolder = GetComponent<WeaponHolder>();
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
        if (weaponHolder != null)
            weaponHolder.InterruptCurrentAttack();

        currentKnockback = force;
        knockbackTimer = knockbackDuration;
    }

    public void ClearKnockback()
    {
        currentKnockback = Vector2.zero;
        knockbackTimer = 0f;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }
}
