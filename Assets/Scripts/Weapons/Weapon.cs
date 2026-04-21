using System.Collections;
using Assets.Scripts;
using Assets.Scripts.Buffs;
using System.Text.RegularExpressions;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    [System.Serializable]
    public class OwnerStatOverrides
    {
        public bool overrideStats = false;
        public int damage = 1;
        public float attackSpeed = 4f;
        public int manaCost = 0;
        public float knockbackForce = 0f;
        public float bulletSpeed = 14f;
        public int bulletsPerShot = 1;
        public float spreadDegrees = 0f;
        public float preferredStopRange = -1f;
        public float preferredDetectRange = -1f;
    }

    [Header("Identity")]
    [SerializeField] private string displayNameOverride = "";

    [Header("Base Stats")]
    public WeaponRarity rarity = WeaponRarity.Common;
    public int damage = 1;

    [Tooltip("Attacks per second")]
    public float attackSpeed = 4f;

    [Tooltip("Mana consumed per attack when used by the player")]
    public int manaCost = 0;

    [Header("Type")]
    public WeaponType type;

    [Header("Visual")]
    [SerializeField] protected Transform graphicRoot;
    [SerializeField] protected bool mirrorGraphicRotationOnFlip = false;

    [SerializeField] private Weapon prefabSource;

    [Header("Owner Overrides")]
    [SerializeField] private OwnerStatOverrides enemyOverrides = new();

    [Header("Universal Combat")]
    [SerializeField] private float playerSwingRangeMultiplier = 1.2f;
    [SerializeField] private bool playerMeleeCanDestroyProjectiles = true;

    [Header("Ranged Stats")]
    public GameObject projectilePrefab;
    public float bulletSpeed = 18f;
    public float knockbackForce = 0f;

    [Tooltip("Optional: how many bullets per shot (shotgun)")]
    public int bulletsPerShot = 1;

    [Tooltip("Optional: random spread in degrees (0 = perfect accuracy)")]
    public float spreadDegrees = 0f;

    [Header("Setup")]
    [SerializeField] protected Transform firePoint;
    [SerializeField] protected float projectileSpawnForwardOffset = 0f;
    [SerializeField] protected float projectileSpawnClearanceRadius = 0.12f;
    [SerializeField] protected float projectileSpawnMaxForwardSearch = 1f;

    [Header("Projectile Visuals")]
    [SerializeField] protected Color playerProjectileTint = Color.white;
    [SerializeField] protected Color enemyProjectileTint = new Color(1f, 0.3f, 0.3f, 1f);

    [Header("Melee Stats")]
    [Tooltip("Optional: use your DamageArea on this weapon prefab")]
    [SerializeField] protected DamageArea damageArea;

    [Tooltip("How long the swing hitbox is active")]
    public float swingActiveTime = 0.12f;

    [Tooltip("How wide the swing arc is")]
    public float swingAngle = 90f;

    [Header("Spear Motion")]
    [SerializeField] protected float retractDistance = 0.2f;
    [SerializeField] protected float retractTime = 0.05f;
    [SerializeField] protected float thrustDistance = 0.85f;
    [SerializeField] protected float thrustTime = 0.08f;
    [SerializeField] protected float recoverTime = 0.06f;

    protected float nextAttackTime;
    protected WeaponAimer aimer;
    protected Quaternion defaultGraphicLocalRotation;
    protected Quaternion defaultLocalRotation;
    protected Coroutine swingRoutine;
    protected bool isSwinging;

    private Vector3 defaultLocalPosition;
    private Vector3 defaultFirePointLocalPosition;
    private Vector3 defaultFirePointLocalEulerAngles;

    protected bool visualFacingRight = true;
    protected Vector3 defaultGraphicLocalScale;

    public Weapon PrefabSource => prefabSource != null ? prefabSource : this;
    public string DisplayName => string.IsNullOrWhiteSpace(displayNameOverride)
        ? GetDefaultDisplayName()
        : displayNameOverride;
    public bool IsRangedWeapon => type == WeaponType.Ranged || type == WeaponType.MagicStaff;
    public bool IsMeleeWeapon => type == WeaponType.Melee || type == WeaponType.Spear;

    public Sprite GetPickupSprite()
    {
        EnsureReferences();

        SpriteRenderer graphicRenderer = graphicRoot != null ? graphicRoot.GetComponent<SpriteRenderer>() : null;
        if (graphicRenderer != null && graphicRenderer.sprite != null)
            return graphicRenderer.sprite;

        SpriteRenderer ownRenderer = GetComponent<SpriteRenderer>();
        if (ownRenderer != null && ownRenderer.sprite != null)
            return ownRenderer.sprite;

        SpriteRenderer[] childRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < childRenderers.Length; i++)
        {
            if (childRenderers[i] != null && childRenderers[i].sprite != null)
                return childRenderers[i].sprite;
        }

        return null;
    }

    public Vector2 GetAimOrigin()
    {
        EnsureReferences();
        return firePoint != null ? firePoint.position : transform.position;
    }

    public float GetEstimatedProjectileRange()
    {
        if (!IsRangedWeapon)
            return float.PositiveInfinity;

        Projectile projectile = projectilePrefab != null ? projectilePrefab.GetComponent<Projectile>() : null;
        if (projectile == null)
            return Mathf.Max(GetPreferredEnemyDetectRange(), 1f);

        return Mathf.Max(0.01f, projectile.Lifetime * GetFinalBulletSpeed());
    }

    protected virtual void Reset()
    {
        if (graphicRoot == null)
        {
            Transform found = transform.Find("Graphic");
            if (found == null)
                found = transform.Find("Graphics");

            graphicRoot = found != null ? found : transform;
        }
    }

    protected virtual void Awake()
    {
        EnsureReferences();
        defaultLocalRotation = transform.localRotation;
        defaultLocalPosition = transform.localPosition;
    }

    public virtual void Initialize(Weapon prefabSource = null)
    {
        this.prefabSource = prefabSource;
        nextAttackTime = 0f;
        isSwinging = false;

        EnsureReferences();
        defaultLocalRotation = transform.localRotation;
        defaultLocalPosition = transform.localPosition;

        ConfigureForOwner();
    }

    protected virtual void LateUpdate()
    {
        ApplyVisualFacing();

        if (IsRangedLike())
            UpdateFirePointFacing();
    }

    public virtual void Attack()
    {
        switch (type)
        {
            case WeaponType.Melee:
                AttackMelee();
                break;
            case WeaponType.Spear:
                AttackSpear();
                break;
            case WeaponType.Ranged:
            case WeaponType.MagicStaff:
                AttackRanged();
                break;
        }
    }

    public virtual bool IsReadyToAttack()
    {
        if (type == WeaponType.Melee || type == WeaponType.Spear)
            return !isSwinging && CanAttack() && damageArea != null;

        if (IsRangedLike())
            return CanAttack() && projectilePrefab != null && firePoint != null && aimer != null;

        return CanAttack();
    }

    public virtual int InterruptAttack()
    {
        if (swingRoutine != null)
            StopCoroutine(swingRoutine);

        EndMeleeRoutine();
        return 0;
    }

    protected virtual void OnDisable()
    {
        EndMeleeRoutine();
        transform.localRotation = defaultLocalRotation;
        transform.localPosition = defaultLocalPosition;
    }

    protected virtual void EnsureReferences()
    {
        if (graphicRoot == null)
        {
            Transform found = transform.Find("Graphic");
            if (found == null)
                found = transform.Find("Graphics");

            graphicRoot = found != null ? found : transform;
        }

        if (damageArea == null)
            damageArea = GetComponentInChildren<DamageArea>(true);

        if (firePoint == null)
        {
            Transform found = transform.Find("FirePoint");
            firePoint = found != null ? found : transform;
        }

        if (aimer == null)
            aimer = GetComponentInParent<WeaponAimer>();

        CacheGraphicDefaults();

        if (firePoint != null)
        {
            defaultFirePointLocalPosition = firePoint.localPosition;
            defaultFirePointLocalEulerAngles = firePoint.localEulerAngles;
        }
    }

    protected virtual void ConfigureForOwner()
    {
        if (damageArea == null)
            return;

        damageArea.SetTargetLayer(GetProjectileTargetLayer());
        damageArea.SetProjectileBlocking(IsPlayerOwned() && IsMeleeLike() && playerMeleeCanDestroyProjectiles);
    }

    protected virtual void AttackMelee()
    {
        if (!IsReadyToAttack())
            return;

        isSwinging = true;
        ConsumeCooldown();

        PrepareDamageArea(enableImmediately: true);

        if (swingRoutine != null)
            StopCoroutine(swingRoutine);

        swingRoutine = StartCoroutine(SwingRoutine());
    }

    protected virtual void AttackSpear()
    {
        if (!IsReadyToAttack())
            return;

        isSwinging = true;
        ConsumeCooldown();

        PrepareDamageArea(enableImmediately: false);

        if (swingRoutine != null)
            StopCoroutine(swingRoutine);

        swingRoutine = StartCoroutine(SpearRoutine());
    }

    protected virtual void AttackRanged()
    {
        if (!IsReadyToAttack())
            return;

        ConsumeCooldown();
        FireShotBurst();
    }

    protected virtual void PrepareDamageArea(bool enableImmediately)
    {
        if (damageArea == null)
            return;

        damageArea.SetDamage(GetFinalDamage());
        damageArea.SetKnockback(GetFinalKnockbackForce());
        damageArea.ClearHits();
        damageArea.SetProjectileBlocking(IsPlayerOwned() && IsMeleeLike() && playerMeleeCanDestroyProjectiles);
        damageArea.gameObject.SetActive(enableImmediately);
    }

    protected virtual IEnumerator SwingRoutine()
    {
        bool facingRight = aimer == null || aimer.IsFacingRight;
        float effectiveSwingAngle = swingAngle * (IsPlayerOwned() ? playerSwingRangeMultiplier : 1f);

        float startAngle;
        float endAngle;

        if (facingRight)
        {
            startAngle = -effectiveSwingAngle * 0.5f;
            endAngle = effectiveSwingAngle * 0.5f;
        }
        else
        {
            startAngle = effectiveSwingAngle * 0.5f;
            endAngle = -effectiveSwingAngle * 0.5f;
        }

        float elapsed = 0f;
        float safeActiveTime = Mathf.Max(0.01f, swingActiveTime);

        while (elapsed < safeActiveTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeActiveTime);
            float currentAngle = Mathf.Lerp(startAngle, endAngle, t);
            transform.localRotation = defaultLocalRotation * Quaternion.Euler(0f, 0f, currentAngle);
            yield return null;
        }

        EndMeleeRoutine();
    }

    protected virtual IEnumerator SpearRoutine()
    {
        yield return MoveWeapon(defaultLocalPosition, defaultLocalPosition + Vector3.left * retractDistance, retractTime, false);
        yield return MoveWeapon(defaultLocalPosition + Vector3.left * retractDistance, defaultLocalPosition + Vector3.right * thrustDistance, thrustTime, true);
        yield return MoveWeapon(defaultLocalPosition + Vector3.right * thrustDistance, defaultLocalPosition, recoverTime, false);

        EndMeleeRoutine();
    }

    protected virtual IEnumerator MoveWeapon(Vector3 from, Vector3 to, float duration, bool enableHitbox)
    {
        if (damageArea != null)
            damageArea.gameObject.SetActive(enableHitbox);

        float safeDuration = Mathf.Max(0.0001f, duration);
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            transform.localPosition = Vector3.Lerp(from, to, t);
            yield return null;
        }
    }

    protected virtual void EndMeleeRoutine()
    {
        if (damageArea != null)
            damageArea.gameObject.SetActive(false);

        transform.localRotation = defaultLocalRotation;
        transform.localPosition = defaultLocalPosition;
        swingRoutine = null;
        isSwinging = false;
    }

    protected virtual void FireShotBurst()
    {
        Vector2 baseDir = aimer != null ? aimer.AimDir : Vector2.right;
        if (baseDir.sqrMagnitude <= 0.0001f)
            baseDir = Vector2.right;

        int shotCount = Mathf.Max(1, GetFinalBulletsPerShot());

        for (int i = 0; i < shotCount; i++)
        {
            float angleOffset = 0f;
            float spread = GetFinalSpreadDegrees();

            if (spread > 0f)
                angleOffset = Random.Range(-spread * 0.5f, spread * 0.5f);

            Vector2 shotDir = RotateVector(baseDir, angleOffset);
            FireProjectile(shotDir);
        }
    }

    protected virtual void FireProjectile(Vector2 shotDir)
    {
        if (!TryGetProjectileSpawnPosition(shotDir, out Vector3 spawnPosition))
            return;

        GameObject bulletObj = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        float angle = Mathf.Atan2(shotDir.y, shotDir.x) * Mathf.Rad2Deg;
        bulletObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Projectile projectile = bulletObj.GetComponent<Projectile>();
        if (projectile != null)
        {
            projectile.SetTargetLayer(GetProjectileTargetLayer());
            projectile.SetVisualColor(GetProjectileTint());
            projectile.SetOwner(IsPlayerOwned());
            projectile.Initialize(shotDir, GetFinalDamage(), GetFinalBulletSpeed(), GetFinalKnockbackForce());
        }
    }

    protected virtual bool TryGetProjectileSpawnPosition(Vector2 shotDir, out Vector3 spawnPosition)
    {
        Vector2 normalizedShotDir = shotDir.sqrMagnitude > 0.0001f ? shotDir.normalized : Vector2.right;
        spawnPosition = firePoint.position + (Vector3)(normalizedShotDir * projectileSpawnForwardOffset);

        if (projectileSpawnClearanceRadius <= 0f)
            return true;

        Projectile projectile = projectilePrefab != null ? projectilePrefab.GetComponent<Projectile>() : null;
        if (projectile == null || projectile.ImpactLayer.value == 0)
            return true;

        Vector2 origin = transform.position;
        float desiredDistance = Mathf.Max(0f, Vector2.Dot((Vector2)spawnPosition - origin, normalizedShotDir));
        float maxDistance = desiredDistance + Mathf.Max(0f, projectileSpawnMaxForwardSearch);

        const int sampleCount = 12;
        Vector3 bestCandidate = origin;
        bool foundClearPoint = false;

        for (int i = 0; i <= sampleCount; i++)
        {
            float distance = maxDistance * (i / (float)sampleCount);
            Vector3 candidate = (Vector3)(origin + (normalizedShotDir * distance));

            if (IsProjectileSpawnBlocked(candidate, projectile.ImpactLayer))
                break;

            bestCandidate = candidate;
            foundClearPoint = true;
        }

        if (!foundClearPoint)
            return false;

        spawnPosition = bestCandidate;
        return true;
    }

    protected virtual bool IsProjectileSpawnBlocked(Vector3 candidate, LayerMask impactMask)
    {
        return Physics2D.OverlapCircle(candidate, projectileSpawnClearanceRadius, impactMask) != null;
    }

    protected virtual void UpdateFirePointFacing()
    {
        if (firePoint == null || aimer == null)
            return;

        bool facingRight = aimer.IsFacingRight;
        Vector3 pos = defaultFirePointLocalPosition;
        Vector3 rot = defaultFirePointLocalEulerAngles;

        if (!facingRight)
        {
            pos.y *= -1f;
            rot.z *= -1f;
        }

        firePoint.localPosition = pos;
        firePoint.localEulerAngles = rot;
    }

    protected virtual void ApplyVisualFacing()
    {
        if (graphicRoot == null || aimer == null)
            return;

        visualFacingRight = aimer.IsFacingRight;

        Vector3 scale = defaultGraphicLocalScale;
        scale.y = visualFacingRight
            ? Mathf.Abs(defaultGraphicLocalScale.y)
            : -Mathf.Abs(defaultGraphicLocalScale.y);
        graphicRoot.localScale = scale;

        Vector3 euler = defaultGraphicLocalRotation.eulerAngles;
        float zAngle = NormalizeSignedAngle(euler.z);

        if (mirrorGraphicRotationOnFlip)
            euler.z = visualFacingRight ? zAngle : -zAngle;
        else
            euler.z = zAngle;

        graphicRoot.localRotation = Quaternion.Euler(euler);
    }

    protected virtual LayerMask GetProjectileTargetLayer()
    {
        return IsPlayerOwned()
            ? LayerMask.GetMask("Enemy", "Boss")
            : LayerMask.GetMask("Player");
    }

    protected virtual Color GetProjectileTint()
    {
        return IsPlayerOwned() ? playerProjectileTint : enemyProjectileTint;
    }

    protected virtual bool IsPlayerOwned()
    {
        Transform root = transform.root;
        return root != null && root.CompareTag("Player");
    }

    protected bool IsMeleeLike() => type == WeaponType.Melee || type == WeaponType.Spear;
    protected bool IsRangedLike() => type == WeaponType.Ranged || type == WeaponType.MagicStaff;

    public virtual int GetFinalDamage()
    {
        int configuredDamage = IsPlayerOwned() || !enemyOverrides.overrideStats ? damage : enemyOverrides.damage;

        if (!IsPlayerOwned())
            return Mathf.Max(1, Mathf.RoundToInt(configuredDamage * GetDefaultEnemyDamageMultiplier()));

        if (RunManager.Instance == null)
            return configuredDamage;

        int bonusDamage = Mathf.RoundToInt(RunManager.Instance.GetTotalBuffValue(BuffType.Damage));
        return configuredDamage + bonusDamage;
    }

    public virtual float GetFinalAttackSpeed()
    {
        float configuredAttackSpeed = IsPlayerOwned() || !enemyOverrides.overrideStats ? attackSpeed : enemyOverrides.attackSpeed;

        if (!IsPlayerOwned())
            return Mathf.Max(0.35f, configuredAttackSpeed * GetDefaultEnemyAttackSpeedMultiplier());

        if (RunManager.Instance == null)
            return configuredAttackSpeed;

        float bonusAttackSpeed = RunManager.Instance.GetTotalBuffValue(BuffType.AttackSpeed);
        return configuredAttackSpeed + bonusAttackSpeed;
    }

    public virtual int GetFinalManaCost()
    {
        return IsPlayerOwned() || !enemyOverrides.overrideStats ? manaCost : enemyOverrides.manaCost;
    }

    public virtual float GetFinalBulletSpeed()
    {
        if (IsPlayerOwned())
            return bulletSpeed;

        if (enemyOverrides.overrideStats)
            return enemyOverrides.bulletSpeed;

        return bulletSpeed * 0.55f;
    }

    public virtual float GetFinalKnockbackForce()
    {
        if (IsPlayerOwned())
            return knockbackForce;

        if (enemyOverrides.overrideStats)
            return enemyOverrides.knockbackForce;

        return knockbackForce * 0.45f;
    }

    public virtual int GetFinalBulletsPerShot()
    {
        return IsPlayerOwned() || !enemyOverrides.overrideStats ? bulletsPerShot : enemyOverrides.bulletsPerShot;
    }

    public virtual float GetFinalSpreadDegrees()
    {
        if (IsPlayerOwned())
            return spreadDegrees;

        if (enemyOverrides.overrideStats)
            return enemyOverrides.spreadDegrees;

        if (!IsRangedWeapon)
            return spreadDegrees;

        return spreadDegrees + 2.25f;
    }

    public virtual float GetPreferredEnemyStopRange()
    {
        if (enemyOverrides.overrideStats && enemyOverrides.preferredStopRange > 0f)
            return enemyOverrides.preferredStopRange;

        return type switch
        {
            WeaponType.Spear => Mathf.Max(1.8f, thrustDistance + 0.2f),
            WeaponType.Ranged or WeaponType.MagicStaff => 7.5f,
            _ => 1.9f,
        };
    }

    public virtual float GetPreferredEnemyDetectRange()
    {
        if (enemyOverrides.overrideStats && enemyOverrides.preferredDetectRange > 0f)
            return enemyOverrides.preferredDetectRange;

        return type switch
        {
            WeaponType.Ranged or WeaponType.MagicStaff => 11f,
            WeaponType.Spear => 8f,
            _ => 7.5f,
        };
    }

    public bool CanAttack() => Time.time >= nextAttackTime;

    protected void ConsumeCooldown()
    {
        float cd = 1f / Mathf.Max(0.01f, GetFinalAttackSpeed());
        nextAttackTime = Time.time + cd;
    }

    protected virtual void CacheGraphicDefaults()
    {
        if (graphicRoot == null)
            return;

        defaultGraphicLocalRotation = graphicRoot.localRotation;
        defaultGraphicLocalScale = graphicRoot.localScale;
    }

    private string GetDefaultDisplayName()
    {
        return name switch
        {
            "EmberlMusket" => "Emberlock Musket",
            _ => HumanizeIdentifier(name),
        };
    }

    private static string HumanizeIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return Regex.Replace(value, "(?<=[a-z])(?=[A-Z])", " ").Trim();
    }

    protected static float NormalizeSignedAngle(float angle)
    {
        while (angle > 180f)
            angle -= 360f;

        while (angle < -180f)
            angle += 360f;

        return angle;
    }

    protected static Vector2 RotateVector(Vector2 dir, float angleDegrees)
    {
        float rad = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(
            dir.x * cos - dir.y * sin,
            dir.x * sin + dir.y * cos
        ).normalized;
    }

    private float GetDefaultEnemyDamageMultiplier()
    {
        return type switch
        {
            WeaponType.Ranged or WeaponType.MagicStaff => 0.3f,
            WeaponType.Spear => 0.42f,
            _ => 0.48f,
        };
    }

    private float GetDefaultEnemyAttackSpeedMultiplier()
    {
        return type switch
        {
            WeaponType.Ranged or WeaponType.MagicStaff => 0.58f,
            WeaponType.Spear => 0.68f,
            _ => 0.72f,
        };
    }
}
