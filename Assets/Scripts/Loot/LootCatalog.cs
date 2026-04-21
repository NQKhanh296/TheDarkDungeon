using UnityEngine;

public static class LootCatalog
{
    private const string ResourcePath = "Loot/LootCatalog";
    public const int DefaultHealthPotionHeal = 35;
    public const int DefaultManaPotionRestore = 40;
    public const float DefaultPowerPotionDamageBuff = 6f;
    public const float DefaultPowerPotionAttackSpeedBuff = 0.75f;

    private static LootCatalogAsset cachedAsset;

    private static LootCatalogAsset Catalog
    {
        get
        {
            if (cachedAsset == null)
                cachedAsset = Resources.Load<LootCatalogAsset>(ResourcePath);

            return cachedAsset;
        }
    }

    public static GameObject GetConsumablePrefab(ConsumableType type)
    {
        if (Catalog == null)
            return null;

        return type switch
        {
            ConsumableType.HealthPotion => Catalog.HealthPotionPrefab,
            ConsumableType.ManaPotion => Catalog.ManaPotionPrefab,
            ConsumableType.PowerPotion => Catalog.PowerPotionPrefab,
            _ => null,
        };
    }

    public static float GetConsumableWeight(ConsumableType type)
    {
        if (Catalog == null)
        {
            return type switch
            {
                ConsumableType.HealthPotion => 1f,
                ConsumableType.ManaPotion => 0.8f,
                ConsumableType.PowerPotion => 0.35f,
                _ => 0f,
            };
        }

        return type switch
        {
            ConsumableType.HealthPotion => Catalog.HealthPotionWeight,
            ConsumableType.ManaPotion => Catalog.ManaPotionWeight,
            ConsumableType.PowerPotion => Catalog.PowerPotionWeight,
            _ => 0f,
        };
    }

    public static float GetEnemyBaseDropChance()
    {
        return Catalog != null ? Catalog.EnemyBaseDropChance : 0.55f;
    }

    public static float GetEnemyLootWeight(ConsumableType type)
    {
        if (Catalog == null)
        {
            return type switch
            {
                ConsumableType.HealthPotion => 1f,
                ConsumableType.ManaPotion => 0.8f,
                ConsumableType.PowerPotion => 0.35f,
                _ => 0f,
            };
        }

        return type switch
        {
            ConsumableType.HealthPotion => Catalog.EnemyHealthPotionWeight,
            ConsumableType.ManaPotion => Catalog.EnemyManaPotionWeight,
            ConsumableType.PowerPotion => Catalog.EnemyPowerPotionWeight,
            _ => 0f,
        };
    }

    public static float GetEnemyWeaponDropWeight()
    {
        return Catalog != null ? Catalog.EnemyWeaponDropWeight : 1f;
    }

    public static int GetEnemyHealthPotionHeal()
    {
        return Catalog != null ? Catalog.EnemyHealthPotionHeal : DefaultHealthPotionHeal;
    }

    public static int GetEnemyManaPotionRestore()
    {
        return Catalog != null ? Catalog.EnemyManaPotionRestore : DefaultManaPotionRestore;
    }

    public static float GetEnemyPowerPotionDamageBuff()
    {
        return Catalog != null ? Catalog.EnemyPowerPotionDamageBuff : DefaultPowerPotionDamageBuff;
    }

    public static float GetEnemyPowerPotionAttackSpeedBuff()
    {
        return Catalog != null ? Catalog.EnemyPowerPotionAttackSpeedBuff : DefaultPowerPotionAttackSpeedBuff;
    }

    public static string GetConsumableDisplayName(ConsumableType type)
    {
        return type switch
        {
            ConsumableType.HealthPotion => "Health Potion",
            ConsumableType.ManaPotion => "Mana Potion",
            ConsumableType.PowerPotion => "Power Potion",
            _ => "Potion",
        };
    }

    public static string GetConsumablePrompt(ConsumableType type)
    {
        return $"[E] {GetConsumableDisplayName(type)}";
    }

}
