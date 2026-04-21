using Assets.Scripts;
using Assets.Scripts.Buffs;
using Assets.Scripts.Player;
using UnityEngine;

public class ConsumablePickup : MonoBehaviour, IInteractable
{
    [SerializeField] private ConsumableType consumableType;
    [SerializeField] private string promptText = "[E] Potion";
    [SerializeField] private SpriteRenderer iconRenderer;
    [SerializeField] private int healthRestoreAmount = LootCatalog.DefaultHealthPotionHeal;
    [SerializeField] private int manaRestoreAmount = LootCatalog.DefaultManaPotionRestore;
    [SerializeField] private float damageBuffAmount = LootCatalog.DefaultPowerPotionDamageBuff;
    [SerializeField] private float attackSpeedBuffAmount = LootCatalog.DefaultPowerPotionAttackSpeedBuff;

    private PlayerHealth playerHealth;
    private PlayerMana playerMana;

    public string PromptText => promptText;

    private void Awake()
    {
        if (iconRenderer == null)
            iconRenderer = GetComponent<SpriteRenderer>();
    }

    public void Configure(
        ConsumableType type,
        Sprite sprite,
        int healthAmount,
        int manaAmount,
        float damageBuff,
        float attackSpeedBuff)
    {
        consumableType = type;
        healthRestoreAmount = healthAmount;
        manaRestoreAmount = manaAmount;
        damageBuffAmount = damageBuff;
        attackSpeedBuffAmount = attackSpeedBuff;
        promptText = LootCatalog.GetConsumablePrompt(type);
        gameObject.name = LootCatalog.GetConsumableDisplayName(type);

        if (iconRenderer == null)
            iconRenderer = GetComponent<SpriteRenderer>();

        if (iconRenderer != null && sprite != null)
            iconRenderer.sprite = sprite;
    }

    public void ApplyFactoryOverrides(
        int healthAmount,
        int manaAmount,
        float damageBuff,
        float attackSpeedBuff)
    {
        if (healthAmount >= 0)
            healthRestoreAmount = healthAmount;

        if (manaAmount >= 0)
            manaRestoreAmount = manaAmount;

        if (damageBuff >= 0f)
            damageBuffAmount = damageBuff;

        if (attackSpeedBuff >= 0f)
            attackSpeedBuffAmount = attackSpeedBuff;
    }

    public void SetCollector(PlayerHealth health, PlayerMana mana)
    {
        playerHealth = health;
        playerMana = mana;
    }

    public void Interact()
    {
        switch (consumableType)
        {
            case ConsumableType.HealthPotion:
                if (playerHealth != null)
                    playerHealth.Heal(healthRestoreAmount);
                break;
            case ConsumableType.ManaPotion:
                if (playerMana != null)
                {
                    playerMana.RestoreMana(manaRestoreAmount);
                    playerMana.ApplyManaPotionBonus();
                }
                break;
            case ConsumableType.PowerPotion:
                ApplyPowerBuff();
                break;
        }

        Destroy(gameObject);
    }

    private void ApplyPowerBuff()
    {
        if (RunManager.Instance == null)
            return;

        RunManager.Instance.AddBuff(new BuffDefinition
        {
            type = BuffType.Damage,
            displayName = "Power Potion",
            description = $"+{damageBuffAmount} damage",
            value = damageBuffAmount,
        });

        RunManager.Instance.AddBuff(new BuffDefinition
        {
            type = BuffType.AttackSpeed,
            displayName = "Power Potion",
            description = $"+{attackSpeedBuffAmount} attack speed",
            value = attackSpeedBuffAmount,
        });
    }
}
