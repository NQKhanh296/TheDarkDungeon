using Assets.Scripts;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class EnemyWeaponDrop : MonoBehaviour
{
    [SerializeField] private bool enableLootDrops = true;

    private Health health;
    private WeaponHolder weaponHolder;

    private void Awake()
    {
        health = GetComponent<Health>();
        weaponHolder = GetComponentInChildren<WeaponHolder>();
    }

    private void OnDestroy()
    {
        if (!Application.isPlaying || !enableLootDrops || health == null || !health.IsDead)
            return;

        Weapon weapon = weaponHolder != null && weaponHolder.CurrentWeapon != null
            ? weaponHolder.CurrentWeapon.PrefabSource
            : null;

        float effectiveDropChance = LootCatalog.GetEnemyBaseDropChance();
        if (Random.value > effectiveDropChance)
            return;

        SpawnRandomLoot(weapon);
    }

    private void SpawnRandomLoot(Weapon weapon)
    {
        float totalWeight = 0f;
        float weaponDropWeight = weapon != null ? LootCatalog.GetEnemyWeaponDropWeight() : 0f;
        float healthPotionWeight = LootCatalog.GetEnemyLootWeight(ConsumableType.HealthPotion);
        float manaPotionWeight = LootCatalog.GetEnemyLootWeight(ConsumableType.ManaPotion);
        float powerPotionWeight = LootCatalog.GetEnemyLootWeight(ConsumableType.PowerPotion);

        totalWeight += weapon != null ? weaponDropWeight : 0f;
        totalWeight += healthPotionWeight;
        totalWeight += manaPotionWeight;
        totalWeight += powerPotionWeight;

        if (totalWeight <= 0f)
            return;

        float roll = Random.value * totalWeight;

        if (weapon != null)
        {
            roll -= Mathf.Max(0f, weaponDropWeight);
            if (roll <= 0f)
            {
                WeaponPickupFactory.CreatePickup(weapon, transform.position);
                return;
            }
        }

        roll -= Mathf.Max(0f, healthPotionWeight);
        if (roll <= 0f)
        {
            ConsumablePickupFactory.CreatePickup(
                ConsumableType.HealthPotion,
                transform.position,
                LootCatalog.GetEnemyHealthPotionHeal());
            return;
        }

        roll -= Mathf.Max(0f, manaPotionWeight);
        if (roll <= 0f)
        {
            ConsumablePickupFactory.CreatePickup(
                ConsumableType.ManaPotion,
                transform.position,
                manaAmount: LootCatalog.GetEnemyManaPotionRestore());
            return;
        }

        ConsumablePickupFactory.CreatePickup(
            ConsumableType.PowerPotion,
            transform.position,
            damageBuff: LootCatalog.GetEnemyPowerPotionDamageBuff(),
            attackSpeedBuff: LootCatalog.GetEnemyPowerPotionAttackSpeedBuff());
    }
}
