using Assets.Scripts;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 13f;
    [SerializeField] private Transform graphicsRoot;

    [Header("Dash")]
    [SerializeField] private float dashDistance = 4f;
    [SerializeField] private float dashDuration = 0.12f;
    [SerializeField] private float dashCooldown = 1f;
    [SerializeField] private string dashInvisibleLayerName = "Invisible";
    [SerializeField] private TrailRenderer dashTrail;

    [Header("Debug")]
    [SerializeField] private bool allowSelfDamageTest = false;

    protected Rigidbody2D rb;
    protected PlayerHealth playerHealth;
    protected WeaponHolder weaponHolder;
    protected WeaponAimer weaponAimer;
    protected PlayerKnockback knockback;

    protected Vector2 moveInput;
    protected bool canMove = true;
    protected bool acceptInput = true;
    protected bool isFacingRight = true;
    protected bool isDashing;
    protected Animator animator;

    private readonly List<Transform> dashLayerTargets = new();
    private readonly List<int> originalLayers = new();
    private Camera cachedMainCamera;
    private int dashInvisibleLayer = -1;
    private float nextDashTime;

    public float DashCooldownDuration => Mathf.Max(0.01f, dashCooldown);
    public float DashCooldownRemaining => Mathf.Max(0f, nextDashTime - Time.time);
    public float DashCooldownProgress01
    {
        get
        {
            if (dashCooldown <= 0f)
                return 1f;

            return 1f - Mathf.Clamp01(DashCooldownRemaining / dashCooldown);
        }
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerHealth = GetComponent<PlayerHealth>();
        weaponHolder = GetComponent<WeaponHolder>();
        weaponAimer = GetComponentInChildren<WeaponAimer>();
        knockback = GetComponent<PlayerKnockback>();

        if (weaponAimer != null)
            weaponAimer.SetAimInputEnabled(true);
        animator = graphicsRoot.GetComponent<Animator>();
        cachedMainCamera = Camera.main;
        dashInvisibleLayer = LayerMask.NameToLayer(dashInvisibleLayerName);

        if (dashTrail == null && graphicsRoot != null)
            dashTrail = graphicsRoot.GetComponentInChildren<TrailRenderer>();

        if (dashTrail != null)
            dashTrail.emitting = false;
    }

    protected virtual void Update()
    {
        ReadInput();
        HandleAttackInput();
        HandleDashInput();
        HandleFlip();
        UpdateAnimator();
    }

    protected virtual void FixedUpdate()
    {
        Move();
    }

    protected virtual void ReadInput()
    {
        if (!acceptInput)
        {
            moveInput = Vector2.zero;
            return;
        }

        Vector2 raw = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                raw.x -= 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                raw.x += 1f;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                raw.y -= 1f;

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                raw.y += 1f;
        }

        moveInput = raw.normalized;
    }

    protected virtual void HandleAttackInput()
    {
        if (!acceptInput || isDashing || weaponHolder == null || Mouse.current == null)
            return;

        if (Mouse.current.leftButton.isPressed)
            weaponHolder.Attack();
    }

    protected virtual void HandleDashInput()
    {
        if (!acceptInput || !canMove || isDashing || Mouse.current == null)
            return;

        if (!Mouse.current.rightButton.wasPressedThisFrame)
            return;

        if (Time.time < nextDashTime)
            return;

        Vector2 dashDirection = GetDashDirection();
        if (dashDirection.sqrMagnitude < 0.0001f)
            return;

        StartCoroutine(DashRoutine(dashDirection));
    }

    protected virtual void Move()
    {
        if (isDashing)
            return;

        if (knockback != null && knockback.IsKnockedBack)
            return;

        if (!canMove)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveInput * moveSpeed;
    }

    protected virtual IEnumerator DashRoutine(Vector2 dashDirection)
    {
        if (rb == null)
            yield break;

        isDashing = true;
        nextDashTime = Time.time + dashCooldown;

        if (knockback != null)
            knockback.ClearKnockback();

        float dashSpeed = dashDuration > 0f ? dashDistance / dashDuration : 0f;

        if (playerHealth != null)
            playerHealth.SetInvulnerable(true);

        SetDashLayerRecursively(true);
        SetDashTrailState(true);
        rb.linearVelocity = dashDirection * dashSpeed;

        yield return new WaitForSeconds(dashDuration);

        rb.linearVelocity = Vector2.zero;
        SetDashTrailState(false);
        SetDashLayerRecursively(false);

        if (playerHealth != null)
            playerHealth.SetInvulnerable(false);

        isDashing = false;
    }

    protected virtual Vector2 GetDashDirection()
    {
        if (rb == null || Mouse.current == null)
            return Vector2.zero;

        if (cachedMainCamera == null)
            cachedMainCamera = Camera.main;

        if (cachedMainCamera == null)
            return isFacingRight ? Vector2.right : Vector2.left;

        Vector3 mouseScreenPosition = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPosition = cachedMainCamera.ScreenToWorldPoint(mouseScreenPosition);
        mouseWorldPosition.z = transform.position.z;

        Vector2 dashDirection = (mouseWorldPosition - transform.position);
        if (dashDirection.sqrMagnitude < 0.0001f)
            return isFacingRight ? Vector2.right : Vector2.left;

        return dashDirection.normalized;
    }

    protected virtual void SetDashLayerRecursively(bool enableInvisibleLayer)
    {
        if (dashInvisibleLayer == -1)
            return;

        if (enableInvisibleLayer)
        {
            dashLayerTargets.Clear();
            originalLayers.Clear();
            CacheHierarchyLayers(transform);

            for (int i = 0; i < dashLayerTargets.Count; i++)
                dashLayerTargets[i].gameObject.layer = dashInvisibleLayer;

            return;
        }

        int count = Mathf.Min(dashLayerTargets.Count, originalLayers.Count);
        for (int i = 0; i < count; i++)
        {
            if (dashLayerTargets[i] != null)
                dashLayerTargets[i].gameObject.layer = originalLayers[i];
        }

        dashLayerTargets.Clear();
        originalLayers.Clear();
    }

    protected virtual void CacheHierarchyLayers(Transform current)
    {
        if (ShouldSkipDashLayerChange(current))
            return;

        dashLayerTargets.Add(current);
        originalLayers.Add(current.gameObject.layer);

        for (int i = 0; i < current.childCount; i++)
            CacheHierarchyLayers(current.GetChild(i));
    }

    protected virtual bool ShouldSkipDashLayerChange(Transform current)
    {
        if (current == null)
            return true;

        if (weaponHolder != null && current == weaponHolder.transform)
            return true;

        if (weaponHolder != null && current.IsChildOf(weaponHolder.transform))
            return true;

        return false;
    }

    protected virtual void SetDashTrailState(bool isActive)
    {
        if (dashTrail == null)
            return;

        if (isActive)
            dashTrail.Clear();

        dashTrail.emitting = isActive;
    }

    protected virtual void HandleFlip()
    {
        if (graphicsRoot == null)
            return;

        float horizontal = 0f;

        if (weaponAimer != null && Mathf.Abs(weaponAimer.AimDir.x) > 0.01f)
            horizontal = weaponAimer.AimDir.x;
        else if (Mathf.Abs(moveInput.x) > 0.01f)
            horizontal = moveInput.x;
        else
            return;

        if (horizontal > 0f && !isFacingRight)
            Flip();
        else if (horizontal < 0f && isFacingRight)
            Flip();
    }

    protected virtual void Flip()
    {
        isFacingRight = !isFacingRight;

        Vector3 scale = graphicsRoot.localScale;
        scale.x *= -1f;
        graphicsRoot.localScale = scale;
    }

    public void DisableInput()
    {
        acceptInput = false;
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;

        if (weaponAimer != null)
            weaponAimer.SetAimInputEnabled(false);
    }

    public void EnableInput()
    {
        acceptInput = true;

        if (weaponAimer != null)
            weaponAimer.SetAimInputEnabled(true);
    }

    public void DisableMovement()
    {
        canMove = false;
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
    }

    public void EnableMovement()
    {
        canMove = true;
    }
    protected virtual void UpdateAnimator()
    {
        if (animator == null)
            return;

        float speed = rb.linearVelocity.magnitude;
        animator.SetFloat("speed", speed);
    }
}
