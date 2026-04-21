using Assets.Scripts;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;

public enum DamageAreaShape
{
    Circle,
    Box
}

public class DamageArea : MonoBehaviour
{
    [Header("Hit Settings")]
    [SerializeField] private int damage = 20;
    [SerializeField] private bool hitOnlyOncePerSwing = true;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private float knockbackForce = 0f;
    [SerializeField] private bool canDestroyProjectiles = false;
    [SerializeField] private LayerMask projectileLayerMask = ~0;

    [Header("Shape")]
    [SerializeField] private DamageAreaShape shape = DamageAreaShape.Circle;

    [Header("Circle Settings")]
    [SerializeField] private float radius = 0.5f;

    [Header("Box Settings")]
    [SerializeField] private Vector2 boxSize = new Vector2(1f, 1f);
    [SerializeField] private float boxRotation = 0f;

    private readonly HashSet<Component> hitThisSwing = new();

    public void SetDamage(int newDamage)
    {
        damage = newDamage;
    }

    public void SetKnockback(float newKnockback)
    {
        knockbackForce = newKnockback;
    }

    public void ClearHits()
    {
        hitThisSwing.Clear();
    }

    public void SetProjectileBlocking(bool value)
    {
        canDestroyProjectiles = value;
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy) return;
        PerformHitAll();
    }

    private void PerformHitAll()
    {
        Vector2 origin = transform.position;
        Collider2D[] hits = null;

        if (shape == DamageAreaShape.Circle)
        {
            hits = Physics2D.OverlapCircleAll(origin, radius, targetLayer);
        }
        else
        {
            float worldRotation = transform.eulerAngles.z + boxRotation;
            hits = Physics2D.OverlapBoxAll(origin, boxSize, worldRotation, targetLayer);
        }

        if (hits != null)
        {
            foreach (var col in hits)
            {
                if (col == null) continue;

                Projectile projectile = col.GetComponentInParent<Projectile>();
                if (projectile != null)
                {
                    if (canDestroyProjectiles && projectile.CanBeDestroyedByPlayerMelee)
                        projectile.DestroyByMelee();

                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null) continue;

                Component targetKey = damageable as Component;
                if (targetKey == null) continue;

                if (hitOnlyOncePerSwing && hitThisSwing.Contains(targetKey))
                    continue;

                damageable.TakeDamage(damage);

                if (knockbackForce > 0f)
                {
                    IKnockbackable knockbackable = col.GetComponentInParent<IKnockbackable>();
                    if (knockbackable != null)
                    {
                        Vector2 dir = ((Vector2)col.transform.position - origin).normalized;
                        knockbackable.ApplyKnockback(dir * knockbackForce);
                    }
                }

                if (hitOnlyOncePerSwing)
                    hitThisSwing.Add(targetKey);
            }
        }

        if (!canDestroyProjectiles)
            return;

        Collider2D[] projectileHits = null;

        if (shape == DamageAreaShape.Circle)
            projectileHits = Physics2D.OverlapCircleAll(origin, radius, projectileLayerMask);
        else
            projectileHits = Physics2D.OverlapBoxAll(origin, boxSize, transform.eulerAngles.z + boxRotation, projectileLayerMask);

        if (projectileHits == null)
            return;

        foreach (var projectileHit in projectileHits)
        {
            if (projectileHit == null)
                continue;

            Projectile projectile = projectileHit.GetComponentInParent<Projectile>();
            if (projectile != null && projectile.CanBeDestroyedByPlayerMelee)
                projectile.DestroyByMelee();
        }
    }
    public void SetTargetLayer(LayerMask layerMask)
    {
        targetLayer = layerMask;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 origin = transform.position;

        if (shape == DamageAreaShape.Circle)
        {
            Gizmos.DrawWireSphere(origin, radius);
        }
        else
        {
            Matrix4x4 oldMatrix = Gizmos.matrix;
            float worldRotation = transform.eulerAngles.z + boxRotation;
            Gizmos.matrix = Matrix4x4.TRS(origin, Quaternion.Euler(0f, 0f, worldRotation), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, boxSize);
            Gizmos.matrix = oldMatrix;
        }
    }
}
