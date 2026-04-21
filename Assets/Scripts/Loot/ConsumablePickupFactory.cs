using UnityEngine;

public static class ConsumablePickupFactory
{
    public static ConsumablePickup CreatePickup(
        ConsumableType type,
        Vector3 position,
        int healthAmount = -1,
        int manaAmount = -1,
        float damageBuff = -1f,
        float attackSpeedBuff = -1f)
    {
        GameObject basePrefab = LootCatalog.GetConsumablePrefab(type);
        if (basePrefab == null)
            return null;

        GameObject instance = Object.Instantiate(basePrefab, position, Quaternion.identity);
        SpriteRenderer spriteRenderer = instance.GetComponent<SpriteRenderer>();
        BoxCollider2D trigger = instance.GetComponent<BoxCollider2D>();

        if (trigger == null)
            trigger = instance.AddComponent<BoxCollider2D>();

        trigger.isTrigger = true;
        trigger.size = new Vector2(0.35f, 0.35f);

        ConsumablePickup pickup = instance.GetComponent<ConsumablePickup>();
        if (pickup == null)
            pickup = instance.AddComponent<ConsumablePickup>();

        pickup.Configure(
            type,
            spriteRenderer != null ? spriteRenderer.sprite : null,
            LootCatalog.DefaultHealthPotionHeal,
            LootCatalog.DefaultManaPotionRestore,
            LootCatalog.DefaultPowerPotionDamageBuff,
            LootCatalog.DefaultPowerPotionAttackSpeedBuff);
        pickup.ApplyFactoryOverrides(healthAmount, manaAmount, damageBuff, attackSpeedBuff);

        return pickup;
    }
}
