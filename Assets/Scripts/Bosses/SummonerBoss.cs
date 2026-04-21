using System.Collections;
using System.Collections.Generic;
using Assets.Scripts;
using UnityEngine;

public class SummonerBoss : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SummonerBossHealth health;
    [SerializeField] private SummonerBossVisuals visuals;
    [SerializeField] private Transform graphicsRoot;
    [SerializeField] private DamageArea meleeDamageArea;
    [SerializeField] private Projectile summonProjectilePrefab;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.4f;
    [SerializeField] private float playerSampleInterval = 0.55f;

    [Header("Ranges")]
    [SerializeField] private SummonerBossRangeTrigger detectRange;
    [SerializeField] private float detectRangeRadius = 12f;
    [SerializeField] private SummonerBossRangeTrigger summonRange;
    [SerializeField] private float summonRangeRadius = 8.5f;
    [SerializeField] private SummonerBossRangeTrigger meleeRange;
    [SerializeField] private float meleeRangeRadius = 2.25f;

    [Header("Melee")]
    [SerializeField] private int meleeDamage = 18;
    [SerializeField] private float meleeKnockback = 7f;
    [SerializeField] private float meleeCooldown = 1.5f;
    [SerializeField] private float meleeActiveDuration = 0.18f;

    [Header("Summon")]
    [SerializeField] private float summonCooldown = 8f;
    [SerializeField] private float enragedSummonCooldown = 5.75f;
    [SerializeField] private float summonProjectileDelay = 1.1f;
    [SerializeField] private float summonInvulnerabilityDuration = 1.1f;
    [SerializeField] private float postSummonFreezeDuration = 2.4f;
    [SerializeField] private int maxSkeletons = 6;
    [SerializeField] private int enragedMaxSkeletons = 7;
    [SerializeField] private int maxSkeletonsPerCast = 3;
    [SerializeField] private float summonSpawnRadius = 2.5f;
    [SerializeField] private float summonSpawnCollisionRadius = 0.75f;
    [SerializeField] private LayerMask summonSpawnBlockingMask;
    [SerializeField] private List<GameObject> summonableSkeletonPrefabs = new();
    [SerializeField] private List<WeightedWeaponEntry> summonWeaponPool = new();

    [Header("Summon Projectile Ring")]
    [SerializeField] private int summonProjectileCount = 10;
    [SerializeField] private int summonProjectileDamage = 10;
    [SerializeField] private float summonProjectileSpeed = 6.5f;
    [SerializeField] private float summonProjectileKnockback = 0f;
    [SerializeField] private float summonProjectileSpawnRadius = 1.15f;
    [SerializeField] private Color summonProjectileColor = new(0.55f, 0.95f, 1f, 1f);

    private readonly List<SummonerBossMinion> activeMinions = new();
    private Transform player;
    private Vector2 sampledPlayerPosition;
    private bool playerDetected;
    private bool playerInSummonRange;
    private bool playerInMeleeRange;
    private bool isFacingRight = true;
    private bool isPerformingAction;
    private bool isFrozen;
    private bool isDead;
    private bool isEnraged;
    private bool isSummonInvulnerable;
    private float nextPlayerSampleTime;
    private float nextMeleeTime;
    private float nextSummonTime;
    private Collider2D roomTrigger;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (health == null)
            health = GetComponent<SummonerBossHealth>();

        if (visuals == null)
            visuals = GetComponentInChildren<SummonerBossVisuals>();

        if (graphicsRoot == null)
        {
            Transform graphic = transform.Find("Graphic");
            if (graphic != null)
                graphicsRoot = graphic;
        }

        if (meleeDamageArea == null)
            meleeDamageArea = GetComponentInChildren<DamageArea>(true);

        if (roomTrigger == null)
        {
            Transform roomTriggerTransform = transform.parent != null ? transform.parent.Find("RoomTrigger") : null;
            if (roomTriggerTransform != null)
                roomTrigger = roomTriggerTransform.GetComponent<Collider2D>();
        }

        if (detectRange == null || summonRange == null || meleeRange == null)
        {
            SummonerBossRangeTrigger[] triggers = GetComponentsInChildren<SummonerBossRangeTrigger>(true);
            for (int i = 0; i < triggers.Length; i++)
            {
                switch (triggers[i].Type)
                {
                    case SummonerBossRangeType.Detect:
                        detectRange = triggers[i];
                        break;
                    case SummonerBossRangeType.Summon:
                        summonRange = triggers[i];
                        break;
                    case SummonerBossRangeType.Melee:
                        meleeRange = triggers[i];
                        break;
                }
            }
        }

        if (meleeDamageArea != null)
        {
            meleeDamageArea.SetTargetLayer(LayerMask.GetMask("Player"));
            meleeDamageArea.SetProjectileBlocking(false);
            meleeDamageArea.SetDamage(meleeDamage);
            meleeDamageArea.SetKnockback(meleeKnockback);
            meleeDamageArea.gameObject.SetActive(false);
        }

        if (summonSpawnBlockingMask.value == 0)
            summonSpawnBlockingMask = LayerMask.GetMask("Wall", "InvisibleProjectileWall");
    }

    private void Start()
    {
        if (detectRange != null)
            detectRange.SetRadius(detectRangeRadius);

        if (summonRange != null)
            summonRange.SetRadius(summonRangeRadius);

        if (meleeRange != null)
            meleeRange.SetRadius(meleeRangeRadius);

        nextPlayerSampleTime = 0f;
        nextMeleeTime = 0f;
        nextSummonTime = summonCooldown;
        RefreshInvulnerability();
        visuals?.PlayIdle(true);
    }

    private void Update()
    {
        if (isDead)
            return;

        UpdateEnrage();
        CleanupMissingMinions();
        RefreshInvulnerability();
        UpdateFacing();
        UpdateVisualState();

        if (isFrozen || isPerformingAction)
            return;

        if (!playerDetected || player == null)
            return;

        UpdateSampledPlayerPosition();

        if (playerInSummonRange && Time.time >= nextSummonTime && activeMinions.Count < GetCurrentMaxSkeletons())
        {
            StartCoroutine(SummonRoutine());
            return;
        }

        if (playerInMeleeRange)
        {
            if (Time.time >= nextMeleeTime)
                StartCoroutine(MeleeRoutine());

            return;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        if (isDead || isFrozen || isPerformingAction || !playerDetected || player == null || playerInMeleeRange)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 offset = sampledPlayerPosition - rb.position;
        if (offset.sqrMagnitude <= 0.04f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = offset.normalized * moveSpeed;
    }

    public void SetRangeState(SummonerBossRangeType type, Transform playerTransform, bool inside)
    {
        if (type == SummonerBossRangeType.Detect)
        {
            playerDetected = inside;

            if (inside)
            {
                player = playerTransform;
                sampledPlayerPosition = player.position;
                nextPlayerSampleTime = 0f;
            }
            else if (player == playerTransform)
            {
                player = null;
                playerInSummonRange = false;
                playerInMeleeRange = false;

                if (rb != null)
                    rb.linearVelocity = Vector2.zero;
            }

            return;
        }

        if (player == null || playerTransform != player)
            player = playerTransform;

        if (type == SummonerBossRangeType.Summon)
            playerInSummonRange = inside;
        else if (type == SummonerBossRangeType.Melee)
            playerInMeleeRange = inside;
    }

    public void EnableMeleeDamageOnce()
    {
        if (meleeDamageArea == null)
            return;

        meleeDamageArea.SetDamage(meleeDamage);
        meleeDamageArea.SetKnockback(meleeKnockback);
        meleeDamageArea.ClearHits();
        meleeDamageArea.gameObject.SetActive(true);
    }

    public void DisableMeleeDamage()
    {
        if (meleeDamageArea != null)
            meleeDamageArea.gameObject.SetActive(false);
    }

    public void NotifyMinionDestroyed(SummonerBossMinion minion)
    {
        activeMinions.Remove(minion);

        if (isDead)
            return;

        RefreshInvulnerability();

        if (activeMinions.Count == 0)
            StartCoroutine(FreezeWindowRoutine());
    }

    public void HandleDeath()
    {
        if (isDead)
            return;

        isDead = true;
        isPerformingAction = false;
        isFrozen = true;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        DisableMeleeDamage();
        health.SetInvulnerable(true);
        visuals?.PlayDeath(true);
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator MeleeRoutine()
    {
        isPerformingAction = true;
        nextMeleeTime = Time.time + meleeCooldown;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        visuals?.PlayAttack(true);
        yield return new WaitForSeconds(Mathf.Max(0.05f, visuals != null ? visuals.AttackDuration * 0.35f : 0.25f));
        EnableMeleeDamageOnce();
        yield return new WaitForSeconds(meleeActiveDuration);
        DisableMeleeDamage();

        float remaining = Mathf.Max(0f, (visuals != null ? visuals.AttackDuration : 0.5f) - meleeActiveDuration);
        if (remaining > 0f)
            yield return new WaitForSeconds(remaining);

        isPerformingAction = false;
    }

    private IEnumerator SummonRoutine()
    {
        isPerformingAction = true;
        nextSummonTime = Time.time + GetCurrentSummonCooldown();

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        StartCoroutine(SummonInvulnerabilityRoutine());

        visuals?.PlaySummon(true);
        FireSummonProjectileRing();

        float delay = Mathf.Max(0.05f, summonProjectileDelay);
        yield return new WaitForSeconds(delay);

        SpawnSummonedSkeletons();

        float animationTail = Mathf.Max(0f, (visuals != null ? visuals.SummonDuration : delay) - delay);
        if (animationTail > 0f)
            yield return new WaitForSeconds(animationTail);

        isPerformingAction = false;
        RefreshInvulnerability();
    }

    private IEnumerator SummonInvulnerabilityRoutine()
    {
        isSummonInvulnerable = true;
        RefreshInvulnerability();

        float duration = Mathf.Max(0f, summonInvulnerabilityDuration);
        if (duration > 0f)
            yield return new WaitForSeconds(duration);

        isSummonInvulnerable = false;
        RefreshInvulnerability();
    }

    private IEnumerator FreezeWindowRoutine()
    {
        if (isDead || isFrozen)
            yield break;

        isFrozen = true;
        health.SetInvulnerable(false);

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(postSummonFreezeDuration);

        isFrozen = false;
        RefreshInvulnerability();
    }

    private IEnumerator DeathRoutine()
    {
        float duration = visuals != null ? visuals.DeathDuration : 0.6f;
        yield return new WaitForSeconds(Mathf.Max(0.25f, duration));
        Destroy(gameObject);
    }

    private void FireSummonProjectileRing()
    {
        if (summonProjectilePrefab == null || summonProjectileCount <= 0)
            return;

        float step = 360f / summonProjectileCount;
        for (int i = 0; i < summonProjectileCount; i++)
        {
            float angle = step * i;
            Vector2 direction = Rotate(Vector2.right, angle);
            Vector3 spawnPosition = transform.position + (Vector3)(direction * summonProjectileSpawnRadius);

            Projectile projectile = Instantiate(summonProjectilePrefab, spawnPosition, Quaternion.identity);
            projectile.SetTargetLayer(LayerMask.GetMask("Player"));
            projectile.SetVisualColor(summonProjectileColor);
            projectile.SetOwner(false);
            projectile.Initialize(direction, summonProjectileDamage, summonProjectileSpeed, summonProjectileKnockback);
        }
    }

    private void SpawnSummonedSkeletons()
    {
        if (summonableSkeletonPrefabs == null || summonableSkeletonPrefabs.Count == 0)
            return;

        int remainingCapacity = Mathf.Max(0, GetCurrentMaxSkeletons() - activeMinions.Count);
        int spawnCount = Mathf.Min(Mathf.Max(1, maxSkeletonsPerCast), remainingCapacity);

        for (int i = 0; i < spawnCount; i++)
        {
            GameObject skeletonPrefab = GetRandomSkeletonPrefab();
            if (skeletonPrefab == null)
                continue;

            Vector2 direction = Rotate(Vector2.right, (360f / Mathf.Max(1, spawnCount)) * i + Random.Range(-20f, 20f));
            if (!TryFindSummonSpawnPosition(direction, out Vector3 spawnPosition))
                continue;

            GameObject minionObject = Instantiate(skeletonPrefab, spawnPosition, Quaternion.identity);

            Weapon weapon = GetRandomWeaponPrefab();
            if (weapon != null)
            {
                WeaponHolder holder = minionObject.GetComponentInChildren<WeaponHolder>();
                if (holder != null)
                    holder.SetSingleWeapon(weapon);
            }

            EnemyBase enemyBase = minionObject.GetComponent<EnemyBase>();
            if (enemyBase != null)
                enemyBase.RefreshCombatRanges();

            SummonerBossMinion minion = minionObject.GetComponent<SummonerBossMinion>();
            if (minion == null)
                minion = minionObject.AddComponent<SummonerBossMinion>();

            minion.Initialize(this);
            activeMinions.Add(minion);
        }
    }

    private bool TryFindSummonSpawnPosition(Vector2 preferredDirection, out Vector3 spawnPosition)
    {
        Vector2 origin = rb != null ? rb.position : (Vector2)transform.position;
        float[] radiusScales = { 1f, 0.82f, 0.66f, 0.5f, 0.35f };

        for (int radiusIndex = 0; radiusIndex < radiusScales.Length; radiusIndex++)
        {
            float radius = summonSpawnRadius * radiusScales[radiusIndex];
            for (int attempt = 0; attempt < 16; attempt++)
            {
                float jitter = attempt == 0 ? 0f : Random.Range(-90f, 90f);
                Vector2 direction = Rotate(preferredDirection, jitter);
                Vector2 candidate = origin + direction * radius;

                if (!IsValidSummonSpawnPosition(candidate))
                    continue;

                spawnPosition = candidate;
                return true;
            }
        }

        if (IsValidSummonSpawnPosition(origin))
        {
            spawnPosition = origin;
            return true;
        }

        spawnPosition = transform.position;
        return false;
    }

    private bool IsValidSummonSpawnPosition(Vector2 candidate)
    {
        if (roomTrigger != null && !roomTrigger.OverlapPoint(candidate))
            return false;

        if (summonSpawnBlockingMask.value != 0
            && Physics2D.OverlapCircle(candidate, summonSpawnCollisionRadius, summonSpawnBlockingMask) != null)
            return false;

        Collider2D occupant = Physics2D.OverlapCircle(candidate, summonSpawnCollisionRadius, LayerMask.GetMask("Player", "Enemy", "Boss"));
        if (occupant != null && occupant.transform.root != transform.root)
            return false;

        return true;
    }

    private void RefreshInvulnerability()
    {
        if (health == null || isDead)
            return;

        // The boss should only be protected while summoned skeletons are alive.
        // Freeze is a punish window, not the only time the boss can take damage.
        // Summon cast also gets a configurable protected window so the player
        // cannot instantly burst the boss during the animation startup.
        bool vulnerable = !isSummonInvulnerable && activeMinions.Count == 0;
        health.SetInvulnerable(!vulnerable);
    }

    private void UpdateEnrage()
    {
        if (isEnraged || health == null || health.MaxHP <= 0)
            return;

        if (health.CurrentHP <= Mathf.CeilToInt(health.MaxHP * 0.5f))
            isEnraged = true;
    }

    private void UpdateSampledPlayerPosition()
    {
        if (player == null || Time.time < nextPlayerSampleTime)
            return;

        sampledPlayerPosition = player.position;
        nextPlayerSampleTime = Time.time + playerSampleInterval;
    }

    private void UpdateFacing()
    {
        if (player == null)
            return;

        float horizontal = player.position.x - transform.position.x;
        if (Mathf.Abs(horizontal) <= 0.01f)
            return;

        bool shouldFaceRight = horizontal > 0f;
        if (shouldFaceRight == isFacingRight)
            return;

        isFacingRight = shouldFaceRight;
        visuals?.SetFacing(isFacingRight);
    }

    private void UpdateVisualState()
    {
        if (visuals == null)
            return;

        if (isDead)
        {
            visuals.PlayDeath();
            return;
        }

        if (isPerformingAction || isFrozen)
            return;

        if (rb != null && rb.linearVelocity.sqrMagnitude > 0.04f)
            visuals.PlayWalk();
        else
            visuals.PlayIdle();
    }

    private void CleanupMissingMinions()
    {
        for (int i = activeMinions.Count - 1; i >= 0; i--)
        {
            if (activeMinions[i] == null)
                activeMinions.RemoveAt(i);
        }
    }

    private int GetCurrentMaxSkeletons()
    {
        return isEnraged ? enragedMaxSkeletons : maxSkeletons;
    }

    private float GetCurrentSummonCooldown()
    {
        return isEnraged ? enragedSummonCooldown : summonCooldown;
    }

    private GameObject GetRandomSkeletonPrefab()
    {
        List<GameObject> validPrefabs = new();
        for (int i = 0; i < summonableSkeletonPrefabs.Count; i++)
        {
            if (summonableSkeletonPrefabs[i] != null)
                validPrefabs.Add(summonableSkeletonPrefabs[i]);
        }

        if (validPrefabs.Count == 0)
            return null;

        return validPrefabs[Random.Range(0, validPrefabs.Count)];
    }

    private Weapon GetRandomWeaponPrefab()
    {
        float totalWeight = 0f;
        for (int i = 0; i < summonWeaponPool.Count; i++)
        {
            WeightedWeaponEntry entry = summonWeaponPool[i];
            if (entry != null && entry.weaponPrefab != null)
                totalWeight += Mathf.Max(0f, entry.weight);
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;
        for (int i = 0; i < summonWeaponPool.Count; i++)
        {
            WeightedWeaponEntry entry = summonWeaponPool[i];
            if (entry == null || entry.weaponPrefab == null)
                continue;

            roll -= Mathf.Max(0f, entry.weight);
            if (roll <= 0f)
                return entry.weaponPrefab;
        }

        return null;
    }

    private static Vector2 Rotate(Vector2 direction, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        ).normalized;
    }
}
