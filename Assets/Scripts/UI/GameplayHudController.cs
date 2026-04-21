using Assets.Scripts;
using UnityEngine;
using UnityEngine.UI;

public class GameplayHudController : MonoBehaviour
{
    [Header("Dash Cooldown UI")]
    [SerializeField] private GameObject dashCooldownRoot;
    [SerializeField] private Slider dashCooldownSlider;
    [SerializeField] private Image dashCooldownFill;

    [Header("Boss Health UI")]
    [SerializeField] private GameObject bossHealthRoot;
    [SerializeField] private Slider bossHealthSlider;
    [SerializeField] private Image bossHealthFill;

    private PlayerController player;
    private BossRoom activeBossRoom;
    private Health activeBossHealth;

    private void Awake()
    {
        AutoWireHud();
        SetRootActive(bossHealthRoot, false);
    }

    private void OnEnable()
    {
        BossRoom.PlayerPresenceChanged += HandleBossRoomPresenceChanged;
    }

    private void OnDisable()
    {
        BossRoom.PlayerPresenceChanged -= HandleBossRoomPresenceChanged;
    }

    private void Update()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerController>();

        UpdateDashCooldownBar();
        UpdateBossHealthBar();
    }

    private void HandleBossRoomPresenceChanged(BossRoom room, bool inside)
    {
        if (inside)
        {
            activeBossRoom = room;
            activeBossHealth = room != null ? room.GetBossHealth() : null;
            SetRootActive(bossHealthRoot, activeBossHealth != null);
            return;
        }

        if (room == activeBossRoom)
        {
            activeBossRoom = null;
            activeBossHealth = null;
            SetRootActive(bossHealthRoot, false);
        }
    }

    private void UpdateDashCooldownBar()
    {
        if (dashCooldownSlider == null && dashCooldownFill == null)
            return;

        float progress = player != null ? player.DashCooldownProgress01 : 1f;
        ApplyBarValue(dashCooldownSlider, dashCooldownFill, progress);
    }

    private void UpdateBossHealthBar()
    {
        if (bossHealthSlider == null && bossHealthFill == null)
            return;

        if (activeBossRoom == null || !activeBossRoom.PlayerInside)
        {
            SetRootActive(bossHealthRoot, false);
            activeBossHealth = null;
            return;
        }

        if (activeBossHealth == null || activeBossHealth.IsDead)
            activeBossHealth = activeBossRoom.GetBossHealth();

        if (activeBossHealth == null || activeBossHealth.MaxHP <= 0)
        {
            SetRootActive(bossHealthRoot, false);
            return;
        }

        SetRootActive(bossHealthRoot, true);
        float progress = Mathf.Clamp01(activeBossHealth.CurrentHP / (float)activeBossHealth.MaxHP);
        ApplyBarValue(bossHealthSlider, bossHealthFill, progress);
    }

    private void AutoWireHud()
    {
        dashCooldownRoot ??= FindRootByHints("dash", "cool");
        dashCooldownSlider ??= dashCooldownRoot != null ? dashCooldownRoot.GetComponentInChildren<Slider>(true) : null;
        dashCooldownFill ??= FindFillImage(dashCooldownRoot);

        bossHealthRoot ??= FindRootByHints("boss");
        bossHealthSlider ??= bossHealthRoot != null ? bossHealthRoot.GetComponentInChildren<Slider>(true) : null;
        bossHealthFill ??= FindFillImage(bossHealthRoot);
    }

    private GameObject FindRootByHints(params string[] hints)
    {
        RectTransform[] rectTransforms = GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < rectTransforms.Length; i++)
        {
            RectTransform rect = rectTransforms[i];
            if (rect == null || rect.gameObject == gameObject)
                continue;

            string name = rect.gameObject.name.ToLowerInvariant();
            bool matches = true;

            for (int hintIndex = 0; hintIndex < hints.Length; hintIndex++)
            {
                if (!name.Contains(hints[hintIndex]))
                {
                    matches = false;
                    break;
                }
            }

            if (!matches)
                continue;

            return rect.gameObject;
        }

        return null;
    }

    private static Image FindFillImage(GameObject root)
    {
        if (root == null)
            return null;

        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i] == null)
                continue;

            if (images[i].gameObject.name.ToLowerInvariant().Contains("fill"))
                return images[i];
        }

        return images.Length > 0 ? images[images.Length - 1] : null;
    }

    private static void ApplyBarValue(Slider slider, Image fillImage, float progress)
    {
        float clamped = Mathf.Clamp01(progress);

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = clamped;
        }

        if (fillImage != null)
            fillImage.fillAmount = clamped;
    }

    private static void SetRootActive(GameObject root, bool value)
    {
        if (root != null)
            root.SetActive(value);
    }
}
