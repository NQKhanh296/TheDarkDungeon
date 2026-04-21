using UnityEngine;
using UnityEngine.InputSystem;
public enum AimMode
{
    Mouse,
    Manual
}

public class WeaponAimer : MonoBehaviour
{
    private const float FacingDeadZone = 0.05f;

    [Header("Setup")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform weaponSocket;
    [SerializeField] private float radius = 0.6f;

    [Header("Mode")]
    [SerializeField] private AimMode aimMode = AimMode.Mouse;

    private Camera cam;
    private Vector3 manualWorldTarget;
    private bool aimInputEnabled = true;
    private bool isFacingRight = true;

    public Vector2 AimDir { get; private set; } = Vector2.right;
    public bool IsFacingRight => isFacingRight;

    private void Awake()
    {
        cam = Camera.main;
    }

    private void Update()
    {
        if (!aimInputEnabled)
            return;

        switch (aimMode)
        {
            case AimMode.Mouse:
                UpdateMouseAim();
                break;

            case AimMode.Manual:
                AimAtWorldPosition(manualWorldTarget);
                break;
        }
    }

    private void UpdateMouseAim()
    {
        if (Mouse.current == null || cam == null)
            return;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorld = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
        mouseWorld.z = 0f;

        AimAtWorldPosition(mouseWorld);
    }

    public void SetAimMode(AimMode newMode)
    {
        aimMode = newMode;
    }

    public void SetAimInputEnabled(bool enabled)
    {
        aimInputEnabled = enabled;
    }

    public void SetAimWorldPosition(Vector3 worldPosition)
    {
        manualWorldTarget = worldPosition;

        if (aimMode == AimMode.Manual && aimInputEnabled)
            AimAtWorldPosition(manualWorldTarget);
    }

    public void AimAtWorldPosition(Vector3 worldPosition)
    {
        if (weaponPivot == null)
            return;

        Vector2 direction = (Vector2)(worldPosition - weaponPivot.position);

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        SetAimDirection(direction.normalized);
    }

    public void SetAimDirection(Vector2 direction)
    {
        if (weaponPivot == null || direction.sqrMagnitude <= 0.0001f)
            return;

        AimDir = direction.normalized;

        if (AimDir.x > FacingDeadZone)
            isFacingRight = true;
        else if (AimDir.x < -FacingDeadZone)
            isFacingRight = false;

        float angle = Mathf.Atan2(AimDir.y, AimDir.x) * Mathf.Rad2Deg;
        weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);

        if (weaponSocket != null)
            weaponSocket.localPosition = Vector3.right * radius;
    }
}
