using System.Collections;
using System.Collections.Generic;
using Assets.Scripts;
using Assets.Scripts.Buffs;
using Assets.Scripts.Player;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerShadowAssassinationSkill : MonoBehaviour
{
    [Header("Activation")]
    [Tooltip("Keyboard key used to activate the shadow assassination skill.")]
    [SerializeField] private Key activationKey = Key.F;
    [Tooltip("Mana spent when the skill starts. Set to 0 if you do not want mana cost.")]
    [SerializeField] private int manaCost = 35;
    [Tooltip("Cooldown in seconds before the skill can be used again.")]
    [SerializeField] private float cooldown = 10f;
    [Tooltip("Maximum distance from the player to the chosen cast point.")]
    [SerializeField] private float maxCastDistance = 8f;
    [Tooltip("If there is no mouse target, the skill uses this distance in front of the player as the search center.")]
    [SerializeField] private float fallbackCastDistance = 4f;

    [Header("Target Search")]
    [Tooltip("Enemies inside this radius around the cast point or locked target can be selected.")]
    [SerializeField] private float searchRadius = 4.5f;
    [Tooltip("Layers that can be hit by the ultimate. Keep Enemy and Boss here.")]
    [SerializeField] private LayerMask targetLayers;
    [Tooltip("Optional target lock reference. If assigned and alive, the search will center on this target instead of the mouse point.")]
    [SerializeField] private Transform lockedTargetOverride;
    [Tooltip("Optional offset used when centering the search around a locked target.")]
    [SerializeField] private Vector2 lockedTargetPointOffset = Vector2.zero;

    [Header("Strike Sequence")]
    [Tooltip("How many rapid strikes are performed during one cast.")]
    [SerializeField] private int strikeCount = 8;
    [Tooltip("Delay in seconds between each strike. Lower values make the skill feel faster.")]
    [SerializeField] private float strikeInterval = 0.07f;
    [Tooltip("How long each teleport slash movement lasts. Keep this very low for a fast shadow feel.")]
    [SerializeField] private float strikeTravelTime = 0.028f;
    [Tooltip("Base damage dealt by each strike before buff bonuses are added.")]
    [SerializeField] private int baseDamagePerStrike = 18;
    [Tooltip("How much each Damage buff point increases strike damage. Power potion uses the same Damage buff.")]
    [SerializeField] private float damageBuffMultiplier = 1f;
    [Tooltip("Extra score given to the main target so the skill sticks to it more often when it makes sense.")]
    [SerializeField] private float mainTargetPriorityBonus = 1.5f;
    [Tooltip("Extra score given to low-health enemies so the skill prefers finishing weak targets first.")]
    [SerializeField] private float lowHealthPriorityBonus = 2.5f;
    [Tooltip("Penalty applied when choosing the same target repeatedly while multiple enemies are available.")]
    [SerializeField] private float sameTargetRepeatPenalty = 0.65f;
    [Tooltip("If enabled, the skill can keep bouncing between different enemies inside the search area.")]
    [SerializeField] private bool allowBounceBetweenTargets = true;

    [Header("Movement And Safety")]
    [Tooltip("Distance from the enemy where the player appears for each slash.")]
    [SerializeField] private float strikeOffsetDistance = 1.1f;
    [Tooltip("Distance from the last enemy where the player ends after the sequence finishes.")]
    [SerializeField] private float finalOffsetDistance = 1.4f;
    [Tooltip("Radius used when checking whether a teleport position is blocked by walls.")]
    [SerializeField] private float positionCheckRadius = 0.2f;
    [Tooltip("How many directions are tested when searching for a safe slash position around the target.")]
    [SerializeField] private int safePositionSearchSamples = 12;
    [Tooltip("Layers considered solid for slash teleport positions.")]
    [SerializeField] private LayerMask blockingLayers;
    [Tooltip("Makes the player invulnerable during the sequence so enemies cannot interrupt it.")]
    [SerializeField] private bool invulnerableDuringUltimate = true;
    [Tooltip("Temporarily lowers the player alpha while the skill is active to create a vanished shadow look.")]
    [Range(0f, 1f)]
    [SerializeField] private float activeSpriteAlpha = 0.2f;

    [Header("Visuals")]
    [Tooltip("Trail shown during each shadow dash. Leave empty to reuse the player's existing trail automatically.")]
    [SerializeField] private TrailRenderer strikeTrail;
    [Tooltip("Optional slash or shadow effect spawned at each hit position.")]
    [SerializeField] private GameObject slashEffectPrefab;
    [Tooltip("Lifetime in seconds for the spawned slash effect.")]
    [SerializeField] private float slashEffectLifetime = 0.5f;

    [Header("Debug")]
    [Tooltip("Draw the cast point and search radius while the game is running.")]
    [SerializeField] private bool drawDebugGizmos = false;

    private readonly List<Health> candidateBuffer = new();
    private readonly List<SpriteRenderer> spriteRenderers = new();
    private readonly List<Color> defaultSpriteColors = new();

    private Camera cachedMainCamera;
    private PlayerController playerController;
    private PlayerHealth playerHealth;
    private PlayerMana playerMana;
    private PlayerKnockback playerKnockback;
    private WeaponHolder weaponHolder;
    private WeaponAimer weaponAimer;
    private Rigidbody2D rb;

    private bool isActive;
    private float nextReadyTime;
    private Vector3 lastSearchCenter;

    public bool IsActive => isActive;
    public float Cooldown => Mathf.Max(0f, cooldown);
    public float CooldownRemaining => Mathf.Max(0f, nextReadyTime - Time.time);
    public float CooldownProgress01
    {
        get
        {
            if (cooldown <= 0f)
                return 1f;

            return 1f - Mathf.Clamp01(CooldownRemaining / cooldown);
        }
    }

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerHealth = GetComponent<PlayerHealth>();
        playerMana = GetComponent<PlayerMana>();
        playerKnockback = GetComponent<PlayerKnockback>();
        weaponHolder = GetComponent<WeaponHolder>();
        weaponAimer = GetComponent<WeaponAimer>();
        rb = GetComponent<Rigidbody2D>();
        cachedMainCamera = Camera.main;

        if (strikeTrail == null)
            strikeTrail = GetComponentInChildren<TrailRenderer>(true);

        if (targetLayers.value == 0)
            targetLayers = LayerMask.GetMask("Enemy", "Boss");

        if (blockingLayers.value == 0)
            blockingLayers = LayerMask.GetMask("Wall", "InvisibleProjectileWall");

        CacheSpriteRenderers();
        SetTrailState(false);
    }

    private void Update()
    {
        if (isActive)
            return;

        if (Keyboard.current == null)
            return;

        if (!Keyboard.current[activationKey].wasPressedThisFrame)
            return;

        TryActivate();
    }

    public bool TryActivate()
    {
        if (isActive || Time.time < nextReadyTime)
            return false;

        if (playerMana != null && !playerMana.TrySpendMana(manaCost))
            return false;

        Vector3 searchCenter = GetSearchCenter();
        if (!CollectCandidates(searchCenter, candidateBuffer, out Health mainTarget))
        {
            if (playerMana != null && manaCost > 0)
                playerMana.RestoreMana(manaCost);

            return false;
        }

        nextReadyTime = Time.time + Mathf.Max(0f, cooldown);
        StartCoroutine(ShadowAssassinationRoutine(searchCenter, mainTarget));
        return true;
    }

    public void SetLockedTarget(Transform target)
    {
        lockedTargetOverride = target;
    }

    public void ClearLockedTarget()
    {
        lockedTargetOverride = null;
    }

    private IEnumerator ShadowAssassinationRoutine(Vector3 searchCenter, Health mainTarget)
    {
        isActive = true;
        lastSearchCenter = searchCenter;

        if (playerKnockback != null)
            playerKnockback.ClearKnockback();

        if (weaponHolder != null)
        {
            weaponHolder.InterruptCurrentAttack();
            weaponHolder.enabled = false;
        }

        if (playerController != null)
        {
            playerController.DisableInput();
            playerController.DisableMovement();
        }

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (invulnerableDuringUltimate && playerHealth != null)
            playerHealth.SetInvulnerable(true);

        SetShadowVisualState(true);

        Health lastTarget = null;
        Vector3 lastTargetPosition = transform.position;

        for (int strikeIndex = 0; strikeIndex < Mathf.Max(1, strikeCount); strikeIndex++)
        {
            Health target = SelectStrikeTarget(candidateBuffer, mainTarget, lastTarget);
            if (target == null)
                break;

            Vector3 targetPosition = target.transform.position;
            Vector3 strikeOrigin = transform.position;
            Vector2 preferredDirection = GetPreferredStrikeDirection(targetPosition, strikeOrigin);
            Vector3 slashPosition = FindValidPositionAroundTarget(targetPosition, preferredDirection, strikeOffsetDistance);

            yield return MoveToPosition(slashPosition, strikeTravelTime);

            SpawnSlashEffect(targetPosition);
            DealStrikeDamage(target);

            lastTarget = target;
            lastTargetPosition = targetPosition;

            if (strikeInterval > 0f)
                yield return new WaitForSeconds(strikeInterval);
        }

        Vector3 finalPosition = FindValidPositionAroundTarget(
            lastTargetPosition,
            GetPreferredStrikeDirection(lastTargetPosition, (Vector2)transform.position),
            finalOffsetDistance);

        yield return MoveToPosition(finalPosition, strikeTravelTime);

        SetShadowVisualState(false);

        if (invulnerableDuringUltimate && playerHealth != null)
            playerHealth.SetInvulnerable(false);

        if (playerController != null)
        {
            playerController.EnableMovement();
            playerController.EnableInput();
        }

        if (weaponHolder != null)
            weaponHolder.enabled = true;

        isActive = false;
    }

    private Vector3 GetSearchCenter()
    {
        if (lockedTargetOverride != null)
        {
            Health lockedHealth = lockedTargetOverride.GetComponentInParent<Health>();
            if (lockedHealth != null && !lockedHealth.IsDead)
            {
                Vector3 lockedPoint = lockedTargetOverride.position + (Vector3)lockedTargetPointOffset;
                lastSearchCenter = lockedPoint;
                return lockedPoint;
            }
        }

        if (cachedMainCamera == null)
            cachedMainCamera = Camera.main;

        Vector3 fallbackCenter = transform.position + (Vector3)GetFacingDirection() * fallbackCastDistance;
        if (cachedMainCamera == null || Mouse.current == null)
        {
            lastSearchCenter = fallbackCenter;
            return fallbackCenter;
        }

        Vector3 pointerWorld = cachedMainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        pointerWorld.z = transform.position.z;

        Vector2 offset = pointerWorld - transform.position;
        if (offset.sqrMagnitude > maxCastDistance * maxCastDistance)
            pointerWorld = transform.position + (Vector3)(offset.normalized * maxCastDistance);

        lastSearchCenter = pointerWorld;
        return pointerWorld;
    }

    private bool CollectCandidates(Vector3 searchCenter, List<Health> results, out Health mainTarget)
    {
        results.Clear();
        mainTarget = null;

        Collider2D[] hits = Physics2D.OverlapCircleAll(searchCenter, Mathf.Max(0.1f, searchRadius), targetLayers);
        float bestMainDistance = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null)
                continue;

            Health targetHealth = hit.GetComponentInParent<Health>();
            if (targetHealth == null || targetHealth.IsDead)
                continue;

            if (results.Contains(targetHealth))
                continue;

            results.Add(targetHealth);

            float distanceToCenter = ((Vector2)targetHealth.transform.position - (Vector2)searchCenter).sqrMagnitude;
            if (mainTarget == null || distanceToCenter < bestMainDistance)
            {
                bestMainDistance = distanceToCenter;
                mainTarget = targetHealth;
            }
        }

        results.Sort((left, right) =>
        {
            if (left == null && right == null)
                return 0;
            if (left == null)
                return 1;
            if (right == null)
                return -1;

            int healthCompare = left.CurrentHP.CompareTo(right.CurrentHP);
            if (healthCompare != 0)
                return healthCompare;

            float leftDistance = Vector2.Distance(left.transform.position, searchCenter);
            float rightDistance = Vector2.Distance(right.transform.position, searchCenter);
            return leftDistance.CompareTo(rightDistance);
        });

        if (lockedTargetOverride != null)
        {
            Health lockedHealth = lockedTargetOverride.GetComponentInParent<Health>();
            if (lockedHealth != null && results.Contains(lockedHealth) && !lockedHealth.IsDead)
                mainTarget = lockedHealth;
        }

        return results.Count > 0;
    }

    private Health SelectStrikeTarget(List<Health> candidates, Health mainTarget, Health lastTarget)
    {
        candidates.RemoveAll(target => target == null || target.IsDead);
        if (candidates.Count == 0)
            return null;

        if (candidates.Count == 1)
            return candidates[0];

        Health bestTarget = null;
        float bestScore = float.NegativeInfinity;

        for (int i = 0; i < candidates.Count; i++)
        {
            Health candidate = candidates[i];
            if (candidate == null || candidate.IsDead)
                continue;

            float healthRatio = candidate.MaxHP > 0 ? candidate.CurrentHP / (float)candidate.MaxHP : 1f;
            float score = (1f - healthRatio) * lowHealthPriorityBonus;

            if (candidate == mainTarget)
                score += mainTargetPriorityBonus;

            if (candidate == lastTarget && allowBounceBetweenTargets)
                score -= sameTargetRepeatPenalty;

            float distanceBias = Vector2.Distance(candidate.transform.position, lastSearchCenter);
            score -= distanceBias * 0.05f;

            if (!allowBounceBetweenTargets && candidate != mainTarget)
                score -= 0.25f;

            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = candidate;
            }
        }

        return bestTarget != null ? bestTarget : candidates[0];
    }

    private IEnumerator MoveToPosition(Vector3 targetPosition, float duration)
    {
        Vector3 startPosition = transform.position;
        float safeDuration = Mathf.Max(0.0001f, duration);
        float elapsed = 0f;

        SetTrailState(true);

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            Vector3 nextPosition = Vector3.Lerp(startPosition, targetPosition, t);
            nextPosition.z = transform.position.z;

            if (rb != null)
                rb.MovePosition(nextPosition);
            else
                transform.position = nextPosition;

            yield return null;
        }

        if (rb != null)
            rb.MovePosition(targetPosition);
        else
            transform.position = targetPosition;
    }

    private void DealStrikeDamage(Health target)
    {
        if (target == null || target.IsDead)
            return;

        int damage = GetFinalStrikeDamage();
        target.TakeDamage(damage);
    }

    private int GetFinalStrikeDamage()
    {
        float bonusDamage = 0f;
        if (RunManager.Instance != null)
            bonusDamage = RunManager.Instance.GetTotalBuffValue(BuffType.Damage) * damageBuffMultiplier;

        return Mathf.Max(1, Mathf.RoundToInt(baseDamagePerStrike + bonusDamage));
    }

    private Vector2 GetPreferredStrikeDirection(Vector3 targetPosition, Vector3 fallbackSource)
    {
        Vector2 fromTarget = (fallbackSource - targetPosition);
        if (fromTarget.sqrMagnitude > 0.0001f)
            return fromTarget.normalized;

        Vector2 fromPlayer = (transform.position - targetPosition);
        if (fromPlayer.sqrMagnitude > 0.0001f)
            return fromPlayer.normalized;

        return GetFacingDirection();
    }

    private Vector3 FindValidPositionAroundTarget(Vector3 targetPosition, Vector2 preferredDirection, float desiredDistance)
    {
        Vector2 normalizedPreferred = preferredDirection.sqrMagnitude > 0.0001f
            ? preferredDirection.normalized
            : GetFacingDirection();

        Vector3 preferredPosition = targetPosition + (Vector3)(normalizedPreferred * desiredDistance);
        preferredPosition.z = transform.position.z;

        if (IsPositionValid(preferredPosition))
            return preferredPosition;

        int sampleCount = Mathf.Max(4, safePositionSearchSamples);
        float angleStep = 360f / sampleCount;

        for (int i = 1; i <= sampleCount; i++)
        {
            float angle = angleStep * i;
            Vector2 clockwise = RotateDirection(normalizedPreferred, angle);
            Vector3 clockwisePosition = targetPosition + (Vector3)(clockwise * desiredDistance);
            clockwisePosition.z = transform.position.z;
            if (IsPositionValid(clockwisePosition))
                return clockwisePosition;

            Vector2 counterClockwise = RotateDirection(normalizedPreferred, -angle);
            Vector3 counterClockwisePosition = targetPosition + (Vector3)(counterClockwise * desiredDistance);
            counterClockwisePosition.z = transform.position.z;
            if (IsPositionValid(counterClockwisePosition))
                return counterClockwisePosition;
        }

        Vector3 clampedTargetPosition = targetPosition;
        clampedTargetPosition.z = transform.position.z;
        return clampedTargetPosition;
    }

    private bool IsPositionValid(Vector3 worldPosition)
    {
        return Physics2D.OverlapCircle(worldPosition, Mathf.Max(0.05f, positionCheckRadius), blockingLayers) == null;
    }

    private void SpawnSlashEffect(Vector3 worldPosition)
    {
        if (slashEffectPrefab == null)
            return;

        GameObject effect = Instantiate(slashEffectPrefab, worldPosition, Quaternion.identity);
        if (slashEffectLifetime > 0f)
            Destroy(effect, slashEffectLifetime);
    }

    private void SetShadowVisualState(bool active)
    {
        SetTrailState(active);

        for (int i = 0; i < spriteRenderers.Count; i++)
        {
            if (spriteRenderers[i] == null)
                continue;

            Color color = defaultSpriteColors[i];
            color.a = active ? Mathf.Clamp01(activeSpriteAlpha) : defaultSpriteColors[i].a;
            spriteRenderers[i].color = color;
        }
    }

    private void SetTrailState(bool active)
    {
        if (strikeTrail == null)
            return;

        if (active)
            strikeTrail.Clear();

        strikeTrail.emitting = active;
    }

    private void CacheSpriteRenderers()
    {
        spriteRenderers.Clear();
        defaultSpriteColors.Clear();

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            spriteRenderers.Add(renderers[i]);
            defaultSpriteColors.Add(renderers[i].color);
        }
    }

    private Vector2 GetFacingDirection()
    {
        if (weaponAimer != null && weaponAimer.AimDir.sqrMagnitude > 0.0001f)
            return weaponAimer.AimDir.normalized;

        if (transform.localScale.x < 0f)
            return Vector2.left;

        return Vector2.right;
    }

    private static Vector2 RotateDirection(Vector2 direction, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);

        Vector2 rotated = new(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos);

        return rotated.sqrMagnitude > 0.0001f ? rotated.normalized : Vector2.right;
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawDebugGizmos)
            return;

        Gizmos.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        Gizmos.DrawWireSphere(Application.isPlaying ? lastSearchCenter : transform.position, Mathf.Max(0.1f, searchRadius));
    }
}
