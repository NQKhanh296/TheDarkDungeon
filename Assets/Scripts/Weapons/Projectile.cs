using Assets.Scripts;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private float knockbackForce = 0f;

    [Header("Collision")]
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private LayerMask impactLayer;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Vector2 direction;
    private bool initialized = false;
    private bool ownedByPlayer = false;

    public LayerMask ImpactLayer => impactLayer;
    public bool CanBeDestroyedByPlayerMelee => initialized && !ownedByPlayer;
    public float Lifetime => lifetime;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(Vector2 dir, int newDamage, float newSpeed, float newKnockback)
    {
        direction = dir.normalized;
        damage = newDamage;
        speed = newSpeed;
        knockbackForce = newKnockback;
        initialized = true;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifetime);
    }

    public void SetOwner(bool isPlayerOwned)
    {
        ownedByPlayer = isPlayerOwned;
    }

    private void Update()
    {
        if (!initialized) return;
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        int otherLayerMask = 1 << other.gameObject.layer;

        if ((impactLayer.value & otherLayerMask) != 0)
        {
            Explode();
            return;
        }

        if ((targetLayer.value & otherLayerMask) == 0)
            return;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(damage);

            if (knockbackForce > 0f)
            {
                IKnockbackable knockbackable = other.GetComponentInParent<IKnockbackable>();
                if (knockbackable != null)
                    knockbackable.ApplyKnockback(direction * knockbackForce);
            }
        }

        Explode();
    }

    protected virtual void Explode()
    {
        Destroy(gameObject);
    }

    public void DestroyByMelee()
    {
        if (!CanBeDestroyedByPlayerMelee)
            return;

        Explode();
    }

    public void SetTargetLayer(LayerMask layerMask)
    {
        targetLayer = layerMask;
    }

    public void SetVisualColor(Color color)
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
            spriteRenderer.color = color;
    }
}
