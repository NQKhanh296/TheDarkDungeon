using Assets.Scripts;
using UnityEngine;

public class WeaponPickup : MonoBehaviour, IInteractable
{
    [Header("Weapon This Pickup Holds")]
    public Weapon weaponPrefab;

    [SerializeField] private string prompt = "Pick up weapon (E)";
    public string PromptText => weaponPrefab != null
        ? $"[E] <size=85%><color=#{GetRarityColorHex(weaponPrefab.rarity)}>{weaponPrefab.DisplayName}</color></size>"
        : prompt;

    [SerializeField] private SpriteRenderer iconRenderer;

    private WeaponHolder holder;

    private void Awake()
    {
        if (iconRenderer == null)
            iconRenderer = GetComponent<SpriteRenderer>();

        RefreshIcon();
    }

    // Called by PlayerInteractor when player enters trigger
    public void SetHolder(WeaponHolder h)
    {
        holder = h;
    }

    public void Interact()
    {
        Debug.Log($"Interact: holder={(holder == null ? "NULL" : holder.name)} weaponPrefab={(weaponPrefab == null ? "NULL" : weaponPrefab.name)}");
        if (holder == null || weaponPrefab == null)
            return;

        holder.PickupOrSwap(this);
    }

    public void SetWeapon(Weapon newPrefab)
    {
        weaponPrefab = newPrefab;
        RefreshIcon();
    }

    private void RefreshIcon()
    {
        if (weaponPrefab == null || iconRenderer == null) return;

        gameObject.name = $"Pickup {weaponPrefab.DisplayName}";

        Sprite pickupSprite = weaponPrefab.GetPickupSprite();
        if (pickupSprite != null)
            iconRenderer.sprite = pickupSprite;
    }

    private static string GetRarityColorHex(WeaponRarity rarity)
    {
        return rarity switch
        {
            WeaponRarity.Common => "FFFFFF",
            WeaponRarity.Uncommon => "67D26F",
            WeaponRarity.Rare => "59A9FF",
            WeaponRarity.Epic => "B56CFF",
            WeaponRarity.Legendary => "FFB347",
            _ => "FFFFFF",
        };
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (iconRenderer == null)
            iconRenderer = GetComponent<SpriteRenderer>();
        RefreshIcon();
    }
#endif
}
