using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBase : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("speed");

    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float waypointReachDistance = 0.2f;
    [SerializeField] protected float pathRefreshInterval = 0.25f;
    [SerializeField] protected float pathNodeSpacing = 0.75f;
    [SerializeField] protected float pathProbeRadius = 0.18f;
    [SerializeField] protected float pathBoundsPadding = 1.5f;
    [SerializeField] protected int maxPathNodes = 400;
    [SerializeField] protected float avoidanceProbeDistance = 1.4f;
    [SerializeField] protected float stuckCheckInterval = 0.35f;
    [SerializeField] protected float stuckDistanceThreshold = 0.08f;
    [SerializeField] protected float shotDecisionRefreshInterval = 0.12f;
    [SerializeField] protected float shotDecisionGraceDuration = 0.2f;
    [SerializeField] protected LayerMask pathBlockingMask;
    [SerializeField] protected LayerMask shotBlockingMask;

    [Header("Graphics")]
    [SerializeField] protected Transform graphicsRoot;
    [SerializeField] protected Animator graphicsAnimator;

    [Header("Combat")]
    [SerializeField] protected float attackInterval = 1f;
    [SerializeField] protected float attackCooldownRandomOffset = 0.2f;
    [SerializeField] protected float attackLockDuration = 0.25f;

    [Header("Aim Memory")]
    [SerializeField] protected float aimRefreshInterval = 0.3f;

    protected Rigidbody2D rb;
    protected Transform player;
    protected EnemyKnockback knockback;
    protected WeaponAimer weaponAimer;
    protected WeaponHolder weaponHolder;

    protected bool playerDetected;
    protected bool playerInStopRange;
    protected bool isAttacking;
    protected bool isFacingRight = true;

    protected float nextAttackTime;
    protected float nextAimRefreshTime;
    protected Vector3 rememberedAimPosition;

    protected Coroutine attackLockRoutine;
    private EnemyRangeTrigger[] rangeTriggers;
    private readonly List<Vector2> navigationPath = new();
    private Vector2 lastPathTarget;
    private float nextPathRefreshTime;
    private int currentWaypointIndex;
    private int preferredAvoidanceSign = 1;
    private Vector2 lastMoveDirection = Vector2.right;
    private Vector2 currentMoveTarget;
    private float nextShotDecisionTime;
    private float holdClearShotUntil;
    private bool cachedCanAttackTarget = true;
    private Vector3 initialGraphicsScale = Vector3.one;
    private Vector2 lastProgressSamplePosition;
    private float nextStuckCheckTime;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        knockback = GetComponent<EnemyKnockback>();
        weaponAimer = GetComponent<WeaponAimer>();
        weaponHolder = GetComponent<WeaponHolder>();

        if (graphicsRoot == null)
        {
            Transform graphicTransform = transform.Find("Graphic");
            if (graphicTransform != null)
                graphicsRoot = graphicTransform;
        }

        if (graphicsAnimator == null)
        {
            if (graphicsRoot != null)
                graphicsAnimator = graphicsRoot.GetComponent<Animator>();

            if (graphicsAnimator == null)
                graphicsAnimator = GetComponentInChildren<Animator>();
        }

        if (weaponAimer == null)
            weaponAimer = GetComponentInChildren<WeaponAimer>();

        if (weaponHolder == null)
            weaponHolder = GetComponentInChildren<WeaponHolder>();

        if (graphicsRoot != null)
        {
            initialGraphicsScale = graphicsRoot.localScale;
            isFacingRight = initialGraphicsScale.x >= 0f;
            ApplyFacingVisual();
        }

        rangeTriggers = GetComponentsInChildren<EnemyRangeTrigger>(true);
        nextShotDecisionTime = 0f;
        holdClearShotUntil = 0f;
        cachedCanAttackTarget = true;

        if (GetComponent<EnemyWeaponDrop>() == null)
            gameObject.AddComponent<EnemyWeaponDrop>();

        if (weaponAimer != null)
        {
            weaponAimer.SetAimMode(AimMode.Manual);
            weaponAimer.SetAimInputEnabled(true);
        }

        if (weaponHolder != null)
            weaponHolder.CurrentWeaponChanged += OnCurrentWeaponChanged;

        nextAttackTime = Time.time + Random.Range(0f, attackCooldownRandomOffset);
        nextAimRefreshTime = 0f;
        rememberedAimPosition = transform.position;
        nextPathRefreshTime = 0f;
        currentWaypointIndex = 0;
        preferredAvoidanceSign = Random.value < 0.5f ? -1 : 1;
        currentMoveTarget = transform.position;
        SanitizeNavigationSettings();
        lastProgressSamplePosition = rb != null ? rb.position : (Vector2)transform.position;
        nextStuckCheckTime = Time.time + stuckCheckInterval;

        if (pathBlockingMask.value == 0)
            pathBlockingMask = LayerMask.GetMask("Wall");

        if (shotBlockingMask.value == 0)
            shotBlockingMask = LayerMask.GetMask("Wall", "InvisibleProjectileWall");
    }

    protected virtual void Start()
    {
        RefreshCombatRanges();
    }

    protected virtual void Update()
    {
        UpdateAnimation();
        HandleAim();
        HandleFlip();
        HandleAttack();
    }

    protected virtual void FixedUpdate()
    {
        HandleMovement();
    }

    protected virtual void HandleMovement()
    {
        if (rb == null)
            return;

        if (knockback != null && knockback.IsKnockedBack)
            return;

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            currentMoveTarget = rb.position;
            return;
        }

        if (!playerDetected || player == null)
        {
            rb.linearVelocity = Vector2.zero;
            currentMoveTarget = rb.position;
            return;
        }

        if (ShouldHoldPosition())
        {
            rb.linearVelocity = Vector2.zero;
            currentMoveTarget = rb.position;
            return;
        }

        UpdateStuckRecovery();

        Vector2 destination = GetDesiredDestination();
        Vector2 moveTarget = GetCurrentMoveTarget(destination);
        currentMoveTarget = moveTarget;
        Vector2 offset = moveTarget - rb.position;
        if (offset.sqrMagnitude <= 0.0001f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = offset.normalized;
        lastMoveDirection = direction;
        rb.linearVelocity = direction * moveSpeed;
    }

    protected virtual void UpdateAnimation()
    {
        if (graphicsAnimator == null || rb == null)
            return;

        graphicsAnimator.SetFloat(SpeedHash, rb.linearVelocity.magnitude);
    }

    protected virtual void HandleAim()
    {
        if (!playerDetected || player == null || weaponAimer == null)
            return;

        rememberedAimPosition = player.position;
        weaponAimer.SetAimWorldPosition(rememberedAimPosition);
    }

    protected virtual void RefreshAimMemoryIfNeeded()
    {
        if (player == null)
            return;

        if (Time.time < nextAimRefreshTime)
            return;

        rememberedAimPosition = player.position;
        nextAimRefreshTime = Time.time + aimRefreshInterval;
    }

    protected virtual void HandleFlip()
    {
        if (graphicsRoot == null)
            return;

        float horizontal = 0f;

        if (weaponAimer != null && Mathf.Abs(weaponAimer.AimDir.x) > 0.01f)
        {
            horizontal = weaponAimer.IsFacingRight ? 1f : -1f;
        }
        else if (rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.01f)
            horizontal = rb.linearVelocity.x;
        else if (Mathf.Abs(lastMoveDirection.x) > 0.01f)
            horizontal = lastMoveDirection.x;
        else if (player != null)
            horizontal = player.position.x - transform.position.x;
        else
            return;

        if (horizontal > 0f && !isFacingRight)
            Flip();
        else if (horizontal < 0f && isFacingRight)
            Flip();
    }

    protected virtual void HandleAttack()
    {
        if (!playerDetected || !playerInStopRange || player == null)
            return;

        if (knockback != null && knockback.IsKnockedBack)
            return;

        if (isAttacking)
            return;

        if (weaponHolder == null)
            return;

        if (!CanAttackCurrentTarget())
            return;

        if (Time.time < nextAttackTime)
            return;

        Weapon currentWeapon = weaponHolder.CurrentWeapon;
        if (currentWeapon == null)
            return;

        bool attackStarted = weaponHolder.Attack();
        if (!attackStarted)
            return;

        if (attackLockRoutine != null)
            StopCoroutine(attackLockRoutine);

        attackLockRoutine = StartCoroutine(AttackLockRoutine());

        float weaponCooldown = 1f / Mathf.Max(0.01f, currentWeapon.GetFinalAttackSpeed());
        float baseCooldown = Mathf.Max(0f, attackInterval);
        float cooldown = Mathf.Max(baseCooldown, weaponCooldown);
        nextAttackTime = Time.time + cooldown + Random.Range(0f, attackCooldownRandomOffset);
    }

    protected virtual IEnumerator AttackLockRoutine()
    {
        isAttacking = true;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(attackLockDuration);

        isAttacking = false;
        attackLockRoutine = null;
    }

    protected virtual void Flip()
    {
        isFacingRight = !isFacingRight;
        ApplyFacingVisual();
    }

    protected virtual void ApplyFacingVisual()
    {
        if (graphicsRoot == null)
            return;

        Vector3 scale = initialGraphicsScale;
        float absX = Mathf.Abs(scale.x);
        if (absX <= 0.0001f)
            absX = 1f;

        scale.x = isFacingRight ? absX : -absX;
        graphicsRoot.localScale = scale;
    }

    public void SetDetectedPlayer(Transform detectedPlayer)
    {
        player = detectedPlayer;
        playerDetected = detectedPlayer != null;

        if (playerDetected && player != null)
        {
            rememberedAimPosition = player.position;
            nextAimRefreshTime = 0f;
            nextPathRefreshTime = 0f;
            lastProgressSamplePosition = rb != null ? rb.position : (Vector2)transform.position;
            nextStuckCheckTime = Time.time + stuckCheckInterval;
        }
    }

    public void ClearDetectedPlayer(Transform detectedPlayer)
    {
        if (player == detectedPlayer)
        {
            player = null;
            playerDetected = false;
            playerInStopRange = false;
            navigationPath.Clear();
            currentWaypointIndex = 0;
            lastProgressSamplePosition = rb != null ? rb.position : (Vector2)transform.position;
            nextStuckCheckTime = Time.time + stuckCheckInterval;

            if (rb != null)
                rb.linearVelocity = Vector2.zero;
        }
    }

    public void SetPlayerInStopRange(bool value)
    {
        playerInStopRange = value;

        if (value && rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    public void RefreshCombatRanges()
    {
        Weapon currentWeapon = weaponHolder != null ? weaponHolder.CurrentWeapon : null;
        if (currentWeapon == null || rangeTriggers == null)
            return;

        for (int i = 0; i < rangeTriggers.Length; i++)
        {
            EnemyRangeTrigger trigger = rangeTriggers[i];
            if (trigger == null)
                continue;

            if (trigger.Type == RangeType.Stop)
                trigger.SetRadius(currentWeapon.GetPreferredEnemyStopRange());
            else if (trigger.Type == RangeType.Detect)
                trigger.SetRadius(currentWeapon.GetPreferredEnemyDetectRange());
        }
    }

    protected virtual void OnDestroy()
    {
        if (weaponHolder != null)
            weaponHolder.CurrentWeaponChanged -= OnCurrentWeaponChanged;
    }

    private void OnCurrentWeaponChanged(Weapon weapon)
    {
        navigationPath.Clear();
        currentWaypointIndex = 0;
        nextPathRefreshTime = 0f;
        RefreshCombatRanges();
    }

    protected virtual bool ShouldHoldPosition()
    {
        if (!playerInStopRange)
            return false;

        Weapon currentWeapon = weaponHolder != null ? weaponHolder.CurrentWeapon : null;
        if (currentWeapon == null || !currentWeapon.IsRangedWeapon)
            return true;

        return HasClearShot(currentWeapon);
    }

    protected virtual bool CanAttackCurrentTarget()
    {
        Weapon currentWeapon = weaponHolder != null ? weaponHolder.CurrentWeapon : null;
        if (currentWeapon == null || !currentWeapon.IsRangedWeapon)
            return true;

        if (Time.time >= nextShotDecisionTime)
        {
            bool hasClearShot = HasClearShot(currentWeapon);
            if (hasClearShot)
                holdClearShotUntil = Time.time + shotDecisionGraceDuration;

            cachedCanAttackTarget = hasClearShot || Time.time < holdClearShotUntil;
            nextShotDecisionTime = Time.time + shotDecisionRefreshInterval;
        }

        return cachedCanAttackTarget;
    }

    protected virtual Vector2 GetDesiredDestination()
    {
        return player != null ? (Vector2)player.position : rb.position;
    }

    protected virtual Vector2 GetTravelAimDirection()
    {
        Vector2 towardsMoveTarget = currentMoveTarget - (Vector2)transform.position;
        if (towardsMoveTarget.sqrMagnitude > 0.0025f)
            return towardsMoveTarget.normalized;

        if (rb != null && rb.linearVelocity.sqrMagnitude > 0.0025f)
            return rb.linearVelocity.normalized;

        return lastMoveDirection.sqrMagnitude > 0.0001f ? lastMoveDirection.normalized : Vector2.right;
    }

    protected virtual Vector2 GetCurrentMoveTarget(Vector2 destination)
    {
        if (rb == null)
            return destination;

        Vector2 start = rb.position;
        if (HasDirectPath(start, destination))
        {
            navigationPath.Clear();
            currentWaypointIndex = 0;
            return destination;
        }

        if (TryGetAvoidanceMoveTarget(start, destination, out Vector2 avoidanceTarget))
            return avoidanceTarget;

        bool destinationChanged = (destination - lastPathTarget).sqrMagnitude >= pathNodeSpacing * pathNodeSpacing;
        if (Time.time >= nextPathRefreshTime || destinationChanged || currentWaypointIndex >= navigationPath.Count)
            RebuildPath(start, destination);

        AdvancePathWaypoint(start);
        if (currentWaypointIndex < navigationPath.Count)
            return navigationPath[currentWaypointIndex];

        return destination;
    }

    protected virtual void UpdateStuckRecovery()
    {
        if (rb == null || Time.time < nextStuckCheckTime)
            return;

        nextStuckCheckTime = Time.time + Mathf.Max(0.1f, stuckCheckInterval);

        Vector2 currentPosition = rb.position;
        bool hasMoveIntent = player != null && !ShouldHoldPosition();
        float movedDistance = Vector2.Distance(currentPosition, lastProgressSamplePosition);

        if (hasMoveIntent && movedDistance < Mathf.Max(0.01f, stuckDistanceThreshold))
        {
            preferredAvoidanceSign *= -1;
            navigationPath.Clear();
            currentWaypointIndex = 0;
            nextPathRefreshTime = 0f;
        }

        lastProgressSamplePosition = currentPosition;
    }

    protected virtual bool TryGetAvoidanceMoveTarget(Vector2 start, Vector2 destination, out Vector2 moveTarget)
    {
        moveTarget = destination;

        Vector2 toDestination = destination - start;
        if (toDestination.sqrMagnitude <= 0.0001f)
            return false;

        Vector2 desiredDirection = toDestination.normalized;
        float probeDistance = Mathf.Max(pathNodeSpacing, avoidanceProbeDistance);

        float[] candidateAngles = preferredAvoidanceSign > 0
            ? new[] { 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f, 135f, -135f }
            : new[] { -25f, 25f, -50f, 50f, -75f, 75f, -100f, 100f, -135f, 135f };

        Vector2 bestTarget = Vector2.zero;
        float bestScore = float.NegativeInfinity;
        bool found = false;

        for (int i = 0; i < candidateAngles.Length; i++)
        {
            Vector2 candidateDirection = RotateDirection(desiredDirection, candidateAngles[i]);
            Vector2 candidateTarget = start + (candidateDirection * probeDistance);

            if (!HasDirectPath(start, candidateTarget))
                continue;

            float alignmentScore = Vector2.Dot(candidateDirection, desiredDirection) * 3f;
            float distanceScore = -Vector2.Distance(candidateTarget, destination);
            float score = alignmentScore + distanceScore;

            if (score <= bestScore)
                continue;

            bestScore = score;
            bestTarget = candidateTarget;
            preferredAvoidanceSign = candidateAngles[i] >= 0f ? 1 : -1;
            found = true;
        }

        if (!found)
            return false;

        moveTarget = bestTarget;
        return true;
    }

    protected virtual void RebuildPath(Vector2 start, Vector2 destination)
    {
        navigationPath.Clear();
        currentWaypointIndex = 0;
        lastPathTarget = destination;
        nextPathRefreshTime = Time.time + pathRefreshInterval;

        if (HasDirectPath(start, destination))
            return;

        List<Vector2> rebuiltPath = FindPath(start, destination);
        if (rebuiltPath == null || rebuiltPath.Count == 0)
            return;

        navigationPath.AddRange(rebuiltPath);
    }

    protected virtual void AdvancePathWaypoint(Vector2 currentPosition)
    {
        while (currentWaypointIndex < navigationPath.Count)
        {
            if ((navigationPath[currentWaypointIndex] - currentPosition).sqrMagnitude > waypointReachDistance * waypointReachDistance)
                break;

            currentWaypointIndex++;
        }
    }

    protected virtual bool HasDirectPath(Vector2 start, Vector2 end)
    {
        Vector2 direction = end - start;
        float distance = direction.magnitude;
        if (distance <= 0.01f)
            return true;

        RaycastHit2D hit = Physics2D.CircleCast(start, pathProbeRadius, direction.normalized, distance, pathBlockingMask);
        return hit.collider == null;
    }

    protected virtual bool HasClearShot(Weapon weapon)
    {
        if (player == null)
            return false;

        Vector2 origin = weapon != null ? weapon.GetAimOrigin() : rb.position;
        Vector2 target = player.position;
        Vector2 direction = target - origin;
        float distance = direction.magnitude;
        if (distance <= 0.01f)
            return true;

        if (weapon != null && weapon.IsRangedWeapon && distance > weapon.GetEstimatedProjectileRange())
            return false;

        RaycastHit2D hit = Physics2D.CircleCast(origin, pathProbeRadius, direction.normalized, distance, shotBlockingMask);
        return hit.collider == null;
    }

    protected virtual List<Vector2> FindPath(Vector2 start, Vector2 goal)
    {
        float minX = Mathf.Min(start.x, goal.x) - pathBoundsPadding;
        float maxX = Mathf.Max(start.x, goal.x) + pathBoundsPadding;
        float minY = Mathf.Min(start.y, goal.y) - pathBoundsPadding;
        float maxY = Mathf.Max(start.y, goal.y) + pathBoundsPadding;

        float cellSize = Mathf.Max(0.35f, pathNodeSpacing);
        int width = Mathf.CeilToInt((maxX - minX) / cellSize) + 1;
        int height = Mathf.CeilToInt((maxY - minY) / cellSize) + 1;

        while (width * height > maxPathNodes)
        {
            cellSize += 0.15f;
            width = Mathf.CeilToInt((maxX - minX) / cellSize) + 1;
            height = Mathf.CeilToInt((maxY - minY) / cellSize) + 1;
        }

        bool[,] walkable = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector2 worldPoint = new(minX + (x * cellSize), minY + (y * cellSize));
                walkable[x, y] = IsWalkableNode(worldPoint, start, goal, cellSize);
            }
        }

        Vector2Int? startCell = FindClosestWalkableCell(start, walkable, minX, minY, cellSize);
        Vector2Int? goalCell = FindClosestWalkableCell(goal, walkable, minX, minY, cellSize);
        if (!startCell.HasValue || !goalCell.HasValue)
            return null;

        return BuildAStarPath(startCell.Value, goalCell.Value, walkable, minX, minY, cellSize, goal);
    }

    protected virtual bool IsWalkableNode(Vector2 point, Vector2 start, Vector2 goal, float cellSize)
    {
        float tolerance = cellSize * cellSizeTolerance;
        if ((point - start).sqrMagnitude <= tolerance * tolerance)
            return true;

        if ((point - goal).sqrMagnitude <= tolerance * tolerance)
            return true;

        return Physics2D.OverlapCircle(point, pathProbeRadius, pathBlockingMask) == null;
    }

    private const float cellSizeTolerance = 0.75f;

    protected virtual void SanitizeNavigationSettings()
    {
        pathNodeSpacing = Mathf.Max(0.3f, pathNodeSpacing);
        pathProbeRadius = Mathf.Max(0.08f, pathProbeRadius);
        pathBoundsPadding = Mathf.Max(pathBoundsPadding, pathNodeSpacing * 2f);
        avoidanceProbeDistance = Mathf.Max(pathNodeSpacing * 1.5f, avoidanceProbeDistance);
        waypointReachDistance = Mathf.Clamp(
            waypointReachDistance,
            0.08f,
            Mathf.Max(0.25f, pathNodeSpacing * 0.85f));
        maxPathNodes = Mathf.Max(100, maxPathNodes);
        stuckCheckInterval = Mathf.Max(0.1f, stuckCheckInterval);
        stuckDistanceThreshold = Mathf.Max(0.01f, stuckDistanceThreshold);
    }

    protected virtual Vector2Int? FindClosestWalkableCell(Vector2 target, bool[,] walkable, float minX, float minY, float cellSize)
    {
        int width = walkable.GetLength(0);
        int height = walkable.GetLength(1);
        Vector2Int bestCell = new(-1, -1);
        float bestDistance = float.MaxValue;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!walkable[x, y])
                    continue;

                Vector2 worldPoint = new(minX + (x * cellSize), minY + (y * cellSize));
                float distance = (worldPoint - target).sqrMagnitude;
                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                bestCell = new Vector2Int(x, y);
            }
        }

        return bestCell.x >= 0 ? bestCell : null;
    }

    protected virtual List<Vector2> BuildAStarPath(
        Vector2Int startCell,
        Vector2Int goalCell,
        bool[,] walkable,
        float minX,
        float minY,
        float cellSize,
        Vector2 exactGoal)
    {
        int width = walkable.GetLength(0);
        int height = walkable.GetLength(1);
        float[,] gScore = new float[width, height];
        float[,] fScore = new float[width, height];
        bool[,] closed = new bool[width, height];
        Vector2Int?[,] cameFrom = new Vector2Int?[width, height];
        List<Vector2Int> open = new() { startCell };

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                gScore[x, y] = float.PositiveInfinity;
                fScore[x, y] = float.PositiveInfinity;
            }
        }

        gScore[startCell.x, startCell.y] = 0f;
        fScore[startCell.x, startCell.y] = Heuristic(startCell, goalCell);

        Vector2Int[] cardinalDirections =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(-1, 1),
            new Vector2Int(-1, -1),
        };

        while (open.Count > 0)
        {
            int currentIndex = 0;
            for (int i = 1; i < open.Count; i++)
            {
                Vector2Int candidate = open[i];
                Vector2Int currentBest = open[currentIndex];
                if (fScore[candidate.x, candidate.y] < fScore[currentBest.x, currentBest.y])
                    currentIndex = i;
            }

            Vector2Int current = open[currentIndex];
            if (current == goalCell)
                return ReconstructPath(cameFrom, current, minX, minY, cellSize, exactGoal);

            open.RemoveAt(currentIndex);
            closed[current.x, current.y] = true;

            for (int i = 0; i < cardinalDirections.Length; i++)
            {
                Vector2Int neighbor = current + cardinalDirections[i];
                if (neighbor.x < 0 || neighbor.x >= width || neighbor.y < 0 || neighbor.y >= height)
                    continue;

                if (!walkable[neighbor.x, neighbor.y] || closed[neighbor.x, neighbor.y])
                    continue;

                bool diagonal = cardinalDirections[i].x != 0 && cardinalDirections[i].y != 0;
                if (diagonal)
                {
                    Vector2Int horizontal = new(current.x + cardinalDirections[i].x, current.y);
                    Vector2Int vertical = new(current.x, current.y + cardinalDirections[i].y);
                    if (!walkable[horizontal.x, horizontal.y] || !walkable[vertical.x, vertical.y])
                        continue;
                }

                float moveCost = diagonal ? 1.4142135f : 1f;
                float tentativeG = gScore[current.x, current.y] + moveCost;
                if (tentativeG >= gScore[neighbor.x, neighbor.y])
                    continue;

                cameFrom[neighbor.x, neighbor.y] = current;
                gScore[neighbor.x, neighbor.y] = tentativeG;
                fScore[neighbor.x, neighbor.y] = tentativeG + Heuristic(neighbor, goalCell);

                if (!open.Contains(neighbor))
                    open.Add(neighbor);
            }
        }

        return null;
    }

    protected virtual List<Vector2> ReconstructPath(
        Vector2Int?[,] cameFrom,
        Vector2Int current,
        float minX,
        float minY,
        float cellSize,
        Vector2 exactGoal)
    {
        List<Vector2> path = new();
        path.Add(exactGoal);

        while (cameFrom[current.x, current.y].HasValue)
        {
            Vector2 worldPoint = new(minX + (current.x * cellSize), minY + (current.y * cellSize));
            path.Add(worldPoint);
            current = cameFrom[current.x, current.y].Value;
        }

        path.Reverse();
        return path;
    }

    protected virtual float Heuristic(Vector2Int from, Vector2Int to)
    {
        return Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y);
    }

    protected virtual Vector2 RotateDirection(Vector2 direction, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);

        Vector2 rotated = new(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos);

        return rotated.sqrMagnitude > 0.0001f ? rotated.normalized : direction;
    }
}
